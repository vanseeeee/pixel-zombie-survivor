using System;
using System.Collections;
using System.Collections.Generic;
using PixelZombieSurvivor.Building;
using PixelZombieSurvivor.Combat;
using PixelZombieSurvivor.Core;
using PixelZombieSurvivor.Data;
using PixelZombieSurvivor.Economy;
using UnityEngine;

namespace PixelZombieSurvivor.Player
{
    /// <summary>
    /// Aiming, firing, reloading and the owned-weapon inventory.
    /// Projectiles are pooled and initialized from immutable WeaponDataSO assets.
    /// </summary>
    public sealed class PlayerWeaponController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Transform weaponPivot;
        [SerializeField] private Transform muzzle;
        [SerializeField] private SpriteRenderer weaponVisual;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Camera aimCamera;

        [Header("Feel")]
        [SerializeField, Min(0f)] private float fireShakeStrength = 0.035f;

        private readonly List<WeaponRuntime> ownedWeapons = new List<WeaponRuntime>();

        private GameDatabaseSO database;
        private CameraFollow2D cameraFollow;
        private int currentIndex = -1;
        private float nextShotTime;
        public float Recoil { get; private set; }
        private float drawTilt;
        private float reloadStart, reloadSeconds;
        public float ReloadProgress => IsReloading ? Mathf.Clamp01((Time.time-reloadStart)/reloadSeconds) : 0;
        private Coroutine reloadRoutine;
        private bool shopOpen;
        private bool placingBuilding;
        private bool buildModeActive;
        private bool inspecting;
        private bool gameOver;
        private Transform supportHand;
        private PlayerBuffs perks;
        private PlayerController movement;

        private Transform AddHand(int index)
        {
            var hand=new GameObject(index==0 ? "Grip" : "Support").AddComponent<SpriteRenderer>();
            hand.sprite=NightBase.Detail(480+index*14,368,14,12);
            hand.sortingOrder=weaponVisual.sortingOrder+1;
            hand.transform.SetParent(weaponVisual.transform,false);
            hand.transform.localScale=Vector3.one*.64f;
            hand.transform.localPosition=new Vector3(index==0 ? -.24f : .19f,-.1f,0);
            return hand.transform;
        }

        public event Action<WeaponRuntime> WeaponChanged;
        public event Action AmmoChanged;
        public event Action InventoryChanged;
        public event Action<bool> ReloadStateChanged;

        public IReadOnlyList<WeaponRuntime> OwnedWeapons => ownedWeapons;
        public int CurrentIndex => currentIndex;
        public WeaponRuntime CurrentWeapon =>
            currentIndex >= 0 && currentIndex < ownedWeapons.Count ? ownedWeapons[currentIndex] : null;
        public float CurrentMoveSpeedMultiplier => CurrentWeapon != null ? CurrentWeapon.Data.MoveSpeedMultiplier : 1f;
        public bool IsReloading => CurrentWeapon != null && CurrentWeapon.IsReloading;

        private bool CanUseWeapon =>
            !shopOpen &&
            !placingBuilding &&
            !buildModeActive &&
            !inspecting &&
            !gameOver &&
            GameManager.Instance != null &&
            GameManager.Instance.State != GameState.GameOver &&
            !GameManager.Instance.IsPaused;

        private void Awake()
        {
            if (weaponPivot == null) weaponPivot = transform.Find("WeaponPivot");
            if (input == null) input = GetComponent<PlayerInputReader>();
            if (weaponVisual == null && weaponPivot != null) weaponVisual = weaponPivot.GetComponentInChildren<SpriteRenderer>();
            if (muzzle == null && weaponPivot != null) muzzle = weaponPivot.Find("Muzzle");
            if (aimCamera == null) aimCamera = Camera.main;

            database = GameDatabaseSO.Load();
            cameraFollow = aimCamera != null ? aimCamera.GetComponent<CameraFollow2D>() : null;
            Cursor.visible = true;
        }

        private void Start()
        {
            perks=GetComponent<PlayerBuffs>();
            movement=GetComponent<PlayerController>();
            AddHand(0);
            supportHand=AddHand(1);
            if (ShopManager.Instance != null)
            {
                shopOpen = ShopManager.Instance.IsOpen;
                ShopManager.Instance.ShopToggled += HandleShopToggled;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.StateChanged += HandleGameStateChanged;
                gameOver = GameManager.Instance.State == GameState.GameOver;
            }

            if (BuildingPlacementController.Instance != null)
            {
                placingBuilding = BuildingPlacementController.Instance.IsPlacing;
                buildModeActive = BuildingPlacementController.Instance.Mode != BuildInteractionMode.None;
                inspecting = BuildingPlacementController.Instance.IsInspecting;
                BuildingPlacementController.Instance.PlacementStateChanged += HandlePlacementStateChanged;
                BuildingPlacementController.Instance.ModeChanged += HandleBuildModeChanged;
                BuildingPlacementController.Instance.InspectionChanged += HandleInspectionChanged;
            }

            if (database != null)
            {
                UnlockWeapon(database.StartingWeapon, true);
            }
            else
            {
                Debug.LogError("GameDatabase was not loaded. Place GameDatabase.asset in Resources/PixelZombieSurvivor/.", this);
            }
        }

        private void Update()
        {
            if(gameOver || (GameManager.Instance && GameManager.Instance.IsPaused)) return;
            Aim();

            if (!CanUseWeapon || (perks && perks.AwaitingChoice))
            {
                return;
            }

            HandleWeaponSwitching();

            WeaponRuntime weapon = CurrentWeapon;
            if (weapon == null)
            {
                return;
            }

            if (input.ReloadPressed)
            {
                BeginReload();
            }

            var events = UnityEngine.EventSystems.EventSystem.current;
            if (InputBindings.IsCapturing || (events != null && events.IsPointerOverGameObject())) return;
            bool wantsToFire = weapon.Data.Automatic ? input.ShootHeld : input.ShootPressed;
            if (!wantsToFire || weapon.IsReloading || Time.time < nextShotTime)
            {
                return;
            }

            if (!weapon.CanFire)
            {
                BeginReload();
                return;
            }

            Fire(weapon);
        }

        /// <summary>Adds a weapon to the inventory. Returns false when it is already owned.</summary>
        public bool UnlockWeapon(WeaponDataSO data, bool equip = true)
        {
            if (data == null || HasWeapon(data))
            {
                return false;
            }

            WeaponRuntime runtime = new WeaponRuntime(data);
            ownedWeapons.Add(runtime);
            InventoryChanged?.Invoke();

            if (equip || currentIndex < 0)
            {
                SelectWeapon(ownedWeapons.Count - 1);
            }

            return true;
        }

        public bool HasWeapon(WeaponDataSO data)
        {
            if (data == null)
            {
                return false;
            }

            for (int i = 0; i < ownedWeapons.Count; i++)
            {
                if (ownedWeapons[i].Data == data)
                {
                    return true;
                }
            }

            return false;
        }

        public void SelectWeapon(int index)
        {
            if (index < 0 || index >= ownedWeapons.Count || index == currentIndex)
            {
                return;
            }

            CancelReload();
            currentIndex = index;
            nextShotTime = 0f;
            UpdateWeaponVisual();
            WeaponChanged?.Invoke(CurrentWeapon);
            AmmoChanged?.Invoke();
        }

        internal void RefreshAmmo() => AmmoChanged?.Invoke();

        public bool AddAmmoToAll(int amount)
        {
            bool changed = false;
            for (int i = 0; i < ownedWeapons.Count; i++)
            {
                if (ownedWeapons[i].AddReserve(amount) > 0)
                {
                    changed = true;
                }
            }

            if (changed)
            {
                AmmoChanged?.Invoke();
            }

            return changed;
        }

        public bool HasAmmoCapacity()
        {
            for (int i = 0; i < ownedWeapons.Count; i++)
            {
                if (ownedWeapons[i].HasReserveCapacity)
                {
                    return true;
                }
            }

            return false;
        }

        private void Aim()
        {
            if (weaponPivot == null || aimCamera == null)
            {
                return;
            }

            Vector2 pointer = aimCamera.ScreenToWorldPoint(input.PointerScreenPosition);
            Vector2 direction = pointer - (Vector2)weaponPivot.position;
            if (direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            Recoil = Mathf.MoveTowards(Recoil, 0, Time.deltaTime*9);
            drawTilt = Mathf.MoveTowards(drawTilt, 0, Time.deltaTime*220);
            float tilt = (IsReloading ? -38 : Recoil * 7 - drawTilt) * (direction.x < 0 ? -1 : 1);
            weaponPivot.rotation = Quaternion.Euler(0f, 0f, angle);
            if (weaponVisual)
            {
                float dip=movement && movement.IsDashing ? .27f : 0;
                weaponVisual.transform.localPosition = new Vector3(.47f-Recoil*.12f,-.1f-dip,0);
                if(supportHand)
                {
                    float reach=CurrentWeapon!=null && CurrentWeapon.Data.name=="Weapon_Pistol" ? -.07f : .19f;
                    float pull=IsReloading ? Mathf.Sin(ReloadProgress*Mathf.PI) : 0;
                    supportHand.localPosition=new Vector3(reach-.24f*pull,-.1f-.23f*pull,0);
                }
                weaponVisual.transform.localRotation = Quaternion.Euler(0,0,tilt);
            }

            Vector3 scale = weaponPivot.localScale;
            scale.y = Mathf.Abs(scale.y) * (Mathf.Abs(angle) > 90f ? -1f : 1f);
            weaponPivot.localScale = scale;
        }

        private void HandleWeaponSwitching()
        {
            if (ownedWeapons.Count <= 1)
            {
                return;
            }

            int slot = input.GetWeaponSlotPressed();
            if (slot >= 0)
            {
                if (slot < ownedWeapons.Count)
                {
                    SelectWeapon(slot);
                }

                return;
            }

            float scroll = input.Scroll;
            if (Mathf.Abs(scroll) < 0.01f)
            {
                return;
            }

            int next = currentIndex + (scroll > 0f ? -1 : 1);
            if (next < 0) next = ownedWeapons.Count - 1;
            if (next >= ownedWeapons.Count) next = 0;
            SelectWeapon(next);
        }

        private void Fire(WeaponRuntime weapon)
        {
            if (muzzle == null || weapon == null || !weapon.ConsumeRound())
            {
                return;
            }

            Recoil = Mathf.Clamp(.35f + weapon.Interval*1.6f,.4f,1);
            if(weapon.Has(Kit.Suppressor)) Recoil*=.65f;
            CombatEffects.Instance?.Shot(muzzle.position, weaponPivot.right, Recoil);
            nextShotTime = Time.time + weapon.Interval / (1+.18f*PlayerBuffs.Rank(BuffType.Rate)+.6f*PlayerBuffs.Rank(BuffType.Heat));
            AmmoChanged?.Invoke();

            if (database == null || database.BulletPrefab == null)
            {
                Debug.LogWarning("Bullet prefab is missing in GameDatabase.", this);
                return;
            }

            float baseAngle = weaponPivot.eulerAngles.z;
            float spread = weapon.Spread * Mathf.Pow(.75f,PlayerBuffs.Rank(BuffType.Aim)) * (1+.5f*PlayerBuffs.Rank(BuffType.Double));
            int extra = (weapon.Special("Weapon_Shotgun")?3:0)+PlayerBuffs.Rank(BuffType.Pellet)+2*PlayerBuffs.Rank(BuffType.Double);
            for (int i = 0; i < weapon.Data.Pellets+extra; i++)
            {
                float angle = baseAngle + UnityEngine.Random.Range(-spread * 0.5f, spread * 0.5f);
                Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

                GameObject bulletObject = PoolService.Instance != null
                    ? PoolService.Instance.Spawn(database.BulletPrefab, muzzle.position, Quaternion.Euler(0f, 0f, angle))
                    : Instantiate(database.BulletPrefab, muzzle.position, Quaternion.Euler(0f, 0f, angle));

                if (bulletObject == null)
                {
                    continue;
                }

                Projectile projectile = bulletObject.GetComponent<Projectile>();
                projectile?.Launch(
                    direction,
                    weapon.Power*(1+.2f*PlayerBuffs.Rank(BuffType.Damage)+.55f*PlayerBuffs.Rank(BuffType.Berserk)),
                    weapon.Data.ProjectileSpeed*(1+.3f*PlayerBuffs.Rank(BuffType.Velocity)),
                    weapon.Data.Range*(1+.25f*PlayerBuffs.Rank(BuffType.Range)),
                    Faction.Player,
                    gameObject,
                    weapon.Ammo==Kit.Cryo ? Color.cyan : weapon.Ammo==Kit.Heavy ? Color.red : weapon.Data.ProjectileColor);
                if(projectile) projectile.Cryo=weapon.Ammo==Kit.Cryo;
                if (projectile && ((weapon.Special("Weapon_Pistol") && weapon.Clip==0) ||
                    UnityEngine.Random.value < weapon.Data.CriticalChance+(weapon.Special("Weapon_M4A1") ? .18f:0f)))
                    projectile.MakeCritical(weapon.Data.CriticalMultiplier);
            }

            cameraFollow?.Shake(fireShakeStrength, 0.055f);
            AudioService.Instance?.PlayShot(Mathf.Lerp(1.25f, 0.78f, Mathf.InverseLerp(5f, 30f, weapon.Data.Damage)),weapon.Has(Kit.Suppressor));

            if (!weapon.CanFire)
            {
                BeginReload();
            }
        }

        private void BeginReload()
        {
            WeaponRuntime weapon = CurrentWeapon;
            if (weapon == null || weapon.IsReloading || weapon.Clip >= weapon.Capacity || weapon.Reserve <= 0)
            {
                return;
            }

            if (reloadRoutine != null)
            {
                StopCoroutine(reloadRoutine);
            }

            reloadRoutine = StartCoroutine(ReloadRoutine(weapon));
        }

        private IEnumerator ReloadRoutine(WeaponRuntime weapon)
        {
            reloadStart = Time.time;
            weapon.IsReloading = true;
            ReloadStateChanged?.Invoke(true);
            reloadSeconds = weapon.Data.ReloadTime * (weapon.Special("Weapon_LMG") ? .65f:1f) * Mathf.Pow(.85f,PlayerBuffs.Rank(BuffType.Reload)) *
                (1+.3f*PlayerBuffs.Rank(BuffType.Heat));
            yield return new WaitForSeconds(reloadSeconds);

            if (CurrentWeapon == weapon)
            {
                weapon.CompleteReload();
                weapon.IsReloading = false;
                reloadRoutine = null;
                ReloadStateChanged?.Invoke(false);
                AmmoChanged?.Invoke();
            }
        }

        private void CancelReload()
        {
            if (reloadRoutine != null)
            {
                StopCoroutine(reloadRoutine);
                reloadRoutine = null;
                if (CurrentWeapon != null)
                {
                    CurrentWeapon.IsReloading = false;
                }

                ReloadStateChanged?.Invoke(false);
            }
        }

        private readonly SpriteRenderer[] attachments=new SpriteRenderer[3];
        internal void RefreshKit()
        {
            UpdateWeaponVisual();
            WeaponChanged?.Invoke(CurrentWeapon);
            AmmoChanged?.Invoke();
        }

        private void UpdateWeaponVisual()
        {
            WeaponRuntime weapon = CurrentWeapon;
            if (weaponVisual == null)
            {
                return;
            }

            weaponVisual.sprite = weapon != null ? NightBase.Gun(weapon.Data) : null;
            weaponVisual.enabled = weaponVisual.sprite != null;
            weaponVisual.transform.localScale=Vector3.one*1.35f;
            weaponVisual.color=weapon==null ? Color.white : WeaponRuntime.Tints[weapon.Grade];
            for(int i=0;i<attachments.Length;i++)
            {
                if(!attachments[i])
                {
                    var part=new GameObject("Attachment").AddComponent<SpriteRenderer>();
                    part.transform.SetParent(weaponVisual.transform,false);
                    part.sprite=FieldArt.Get(20+i);
                    part.sortingOrder=weaponVisual.sortingOrder+1;
                    part.transform.localScale=Vector3.one*.32f;
                    attachments[i]=part;
                }
                var item=attachments[i];
                item.enabled=weapon!=null && weapon.Has((Kit)(1<<i));
                item.transform.localPosition=i==0 ? new Vector3(-.06f,-.15f) :
                    i==1 ? new Vector3(0,.14f) : new Vector3(weapon!=null && weapon.Data.name=="Weapon_Pistol" ? .3f:.57f,0);
            }
            drawTilt = 32;
            if (muzzle && weapon != null)
                muzzle.localPosition = new Vector3((weapon.Has(Kit.Suppressor) ? .25f:0)+(weapon.Data.name == "Weapon_Pistol" ? .72f :
                    weapon.Data.name == "Weapon_SMG" ? .98f : 1.31f),0,0);
        }

        private void HandleShopToggled(bool isOpen)
        {
            shopOpen = isOpen;
        }

        private void HandlePlacementStateChanged(bool isPlacing)
        {
            placingBuilding = isPlacing;
        }

        private void HandleBuildModeChanged(BuildInteractionMode mode)
        {
            buildModeActive = mode != BuildInteractionMode.None;
        }

        private void HandleInspectionChanged(bool isInspecting)
        {
            inspecting = isInspecting;
        }

        private void HandleGameStateChanged(GameState state)
        {
            gameOver = state == GameState.GameOver;
            if(gameOver && weaponVisual) weaponVisual.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (ShopManager.Instance != null)
            {
                ShopManager.Instance.ShopToggled -= HandleShopToggled;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.StateChanged -= HandleGameStateChanged;
            }

            if (BuildingPlacementController.Instance != null)
            {
                BuildingPlacementController.Instance.PlacementStateChanged -= HandlePlacementStateChanged;
                BuildingPlacementController.Instance.ModeChanged -= HandleBuildModeChanged;
                BuildingPlacementController.Instance.InspectionChanged -= HandleInspectionChanged;
            }
        }
    }
}
