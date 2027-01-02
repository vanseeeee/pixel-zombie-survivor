using PixelZombieSurvivor.Building;
using PixelZombieSurvivor.Combat;
using PixelZombieSurvivor.Core;
using PixelZombieSurvivor.Data;
using PixelZombieSurvivor.Economy;
using PixelZombieSurvivor.Player;
using PixelZombieSurvivor.Waves;
using UnityEngine;

namespace PixelZombieSurvivor.Enemies
{
    /// <summary>
    /// Simple chase/attack enemy. It targets the player and nearby buildings,
    /// moves with Rigidbody2D.MovePosition and drops wave-scaled coins on death.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public sealed partial class Zombie : DamageableBehaviour
    {
        private static readonly int[] costumes=new int[9];

        [Header("References")]
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private Collider2D bodyCollider;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private SpriteAnimator animator;

        [Header("Behaviour")]
        [SerializeField, Min(0.05f)] private float retargetInterval = 0.3f;
        [SerializeField] private float walkBobAmplitude = 0.035f;
        [SerializeField] private float walkBobSpeed = 8f;

        private ZombieDataSO data;
        private PlayerHealth player;
        private WaveManager waveManager;
        private GameDatabaseSO database;
        private IDamageable target;
        private Transform targetTransform;
        private float moveSpeed;
        private float attackDamage;
        private float coinMultiplier;
        private float nextAttackTime;
        private float nextRetargetTime;
        private Vector3 visualBasePosition;
        private HordeArt art;
        private ZombieRole role;
        public bool IsTargetable => isActiveAndEnabled && IsAlive && emergeAt<=0;
        private float bobSeed;
        private SpriteRenderer eyeLight,contactShadow;
        private float arrived;
        private const float RiseDuration=.18f;

        private SpriteRenderer DetailLayer(string label,int order)
        {
            var obj=new GameObject(label);
            obj.transform.SetParent(visual.transform,false);
            var view=obj.AddComponent<SpriteRenderer>();
            view.sortingOrder=visual.sortingOrder+order;
            return view;
        }

        private void Dress()
        {
            if(!eyeLight)
            {
                eyeLight=DetailLayer("Eye glow",2);
                eyeLight.sprite=NightBase.Cut(384,208,128,80);
                var shadow=transform.Find("Shadow");
                if(shadow) contactShadow=shadow.GetComponent<SpriteRenderer>();
                if(contactShadow)
                {
                    contactShadow.sprite=NightBase.Detail(368,264,96,48);
                    contactShadow.color=Color.white;
                    shadow.localPosition=Vector3.down*.68f;
                    shadow.localScale=new Vector3(.35f,.2f,1);
                }
            }
            arrived=Time.time;
            costumes[(int)role]^=1;
            int variant=costumes[(int)role];
            art=HordeArt.Get(role,variant);
            visual.flipX=player && player.transform.position.x<transform.position.x;
            visual.transform.localScale=Vector3.one;
            eyeLight.enabled=role!=ZombieRole.Digger;
            if(contactShadow) contactShadow.enabled=role!=ZombieRole.Digger;
            UpdateVisuals();
        }
        private bool moving;
        private SpriteRenderer crown;
        private float regenAt;
        private bool isElite;
        internal void MakeElite(int kind)
        {
            if(!crown) crown=DetailLayer("Elite",3);
            crown.sprite=FieldArt.Get(kind+1);
            crown.transform.localPosition=Vector3.up*.99f;
            crown.transform.localScale=Vector3.one*.49f;
            isElite=true;
            crown.enabled=emergeAt<=0;
            if(kind==1) moveSpeed*=1.32f;
            if(kind==2) attackDamage*=1.45f;
            if(kind==3) regenAt=Time.time+2;
        }

        public ZombieDataSO Data => data;

        protected override void Awake()
        {
            base.Awake();
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<SpriteAnimator>();

            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            if (visual != null)
            {
                visualBasePosition = visual.transform.localPosition;
            }

            bobSeed = Random.value * 10f;
            database = GameDatabaseSO.Load();
        }

        private void OnDisable()
        {
            ResetStrike();
            EnemyRegistry.Unregister(this);
        }

        public void Initialize(
            PlayerHealth playerTarget,
            WaveManager ownerWaveManager,
            ZombieDataSO zombieData,
            float healthMultiplier,
            float damageMultiplier,
            float speedMultiplier,
            float coinRewardMultiplier)
        {
            Revive();
            if(crown) crown.enabled=false;
            isElite=false;
            regenAt=0;
            nextAttackTime = 0;
            chilledUntil = 0;
            moving = false;
            bodyCollider.enabled = true;
            player = playerTarget;
            waveManager = ownerWaveManager;
            data = zombieData;
            if (data == null)
            {
                Debug.LogError("Zombie initialized without ZombieDataSO.", this);
                return;
            }

            role=data.Role;
            SetMaxHealth(data.MaxHealth * Mathf.Max(0.1f, healthMultiplier), true);
            moveSpeed = data.MoveSpeed * Mathf.Max(0.1f, speedMultiplier);
            attackDamage = data.Damage * Mathf.Max(0.1f, damageMultiplier);
            coinMultiplier = Mathf.Max(1f, coinRewardMultiplier);

            if (visual != null)
            {
                visual.sprite = data.Sprite;
                visual.color = data.Tint;
            }

            transform.localScale = Vector3.one * data.Scale;
            Dress();
            SpawnSpecialist();
            if(IsTargetable) EnemyRegistry.Register(this);
            ChooseTarget();

            PlayWalkAnimation();
            if(art!=null)
            {
                animator?.Pause();
                visual.sprite=art.Rise[0];
            }
        }

        private void Update()
        {
            if (!IsAlive)
            {
                return;
            }

            if (Underground()) return;
            if(regenAt>0 && Time.time>=regenAt) { Heal(MaxHealth*.045f); regenAt=Time.time+2; }
            if (art!=null && Time.time-arrived<RiseDuration)
            {
                visual.sprite=art.Rise[Time.time-arrived<RiseDuration*.5f ? 0 : 1];
                return;
            }
            if (UpdateStrike()) return;
            if (role==ZombieRole.Necro && UpdateRaise()) return;
            if (Time.time >= nextRetargetTime || target == null || !target.IsAlive)
            {
                ChooseTarget();
            }

            UpdateVisuals();

            if (target == null || targetTransform == null)
            {
                moving = false;
                return;
            }

            float distance = Vector2.Distance(transform.position, targetTransform.position);
            FaceDirection(targetTransform.position-transform.position);
            moving=distance>Reach(target);
            if(!moving && Time.time>=nextAttackTime)
            {
                BeginStrike();
                return;
            }
            UpdateAnimation();
        }

        private float chilledUntil;
        public void Chill() => chilledUntil = Time.time + 1.5f;

        private void FixedUpdate()
        {
            if (!IsAlive || !moving || target == null || targetTransform == null)
            {
                return;
            }

            Vector2 current = body.position;
            Vector2 destination = targetTransform.position;
            GridManager grid = GridManager.Instance;
            bool routed=grid && player && targetTransform==player.transform;
            if(routed && grid.TryPlayerApproach(current,destination,out Vector2 waypoint))
                destination=waypoint;
            else if(Sector.Instance && !(target is SectorCover))
            {
                var block=Sector.Instance.Obstruction(Vector2.MoveTowards(current,destination,.24f),.42f*data.Scale);
                if(block)
                {
                    target=block;
                    targetTransform=block.transform;
                    nextRetargetTime=Time.time+.75f;
                    return;
                }
            }
            float stride = moveSpeed * Time.fixedDeltaTime * (Time.time < chilledUntil ? .45f : 1f);
            Vector2 push = EnemyRegistry.Separation(this,current,.86f*data.Scale);
            Vector2 step = Vector2.ClampMagnitude(destination-current,stride);
            Vector2 next = current+Vector2.ClampMagnitude(step+push*step.magnitude,stride);
            if (grid != null)
            {
                next = grid.ClampToArena(next);
            }

            body.MovePosition(next);
        }

        private void ChooseTarget()
        {
            nextRetargetTime = Time.time + retargetInterval;

            IDamageable bestTarget = null;
            Transform bestTransform = null;
            float bestDistance = float.MaxValue;

            if (player != null && player.IsAlive)
            {
                bestTarget = player;
                bestTransform = player.transform;
                bestDistance = ((Vector2)player.transform.position - (Vector2)transform.position).sqrMagnitude;
            }

            // Spitters deliberately ignore walls: they keep aiming at the player and
            // their acid projectile pierces the first row of player-built walls.
            if (data != null && data.RangedAttack && bestTarget != null)
            {
                target = bestTarget;
                targetTransform = bestTransform;
                return;
            }

            BuildingBase nearestBuilding = BuildingBase.FindNearest(transform.position, 30f);
            if (nearestBuilding != null && nearestBuilding.IsAlive)
            {
                float buildingDistance = ((Vector2)nearestBuilding.transform.position - (Vector2)transform.position).sqrMagnitude;
                bool detour = nearestBuilding.IsWall && role!=ZombieRole.Brute && role!=ZombieRole.Bomb && bestTransform &&
                    GridManager.Instance && GridManager.Instance.TryPlayerApproach(transform.position,bestTransform.position,out _);
                if (!detour && buildingDistance < bestDistance)
                {
                    bestTarget = nearestBuilding;
                    bestTransform = nearestBuilding.transform;
                }
            }

            target = bestTarget;
            targetTransform = bestTransform;
        }

        private float Reach(IDamageable victim)
        {
            if(victim is SectorCover) return Mathf.Max(data.AttackRange,2.4f);
            if(victim is BuildingBase) return Mathf.Max(data.AttackRange,.55f+.4f*data.Scale);
            return data.AttackRange;
        }

        private void FireAcid(Vector2 direction)
        {
            if (database == null || database.BulletPrefab == null)
            {
                return;
            }

            Vector3 spawnPosition = transform.position + (Vector3)(direction * 0.55f);
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            GameObject projectileObject = PoolService.Instance != null
                ? PoolService.Instance.Spawn(database.BulletPrefab, spawnPosition, Quaternion.Euler(0f, 0f, angle))
                : Instantiate(database.BulletPrefab, spawnPosition, Quaternion.Euler(0f, 0f, angle));

            Projectile projectile = projectileObject != null ? projectileObject.GetComponent<Projectile>() : null;
            projectile?.Launch(
                direction,
                attackDamage,
                data.ProjectileSpeed,
                data.AttackRange + 4f,
                Faction.Enemy,
                gameObject,
                data.ProjectileColor,
                data.WallsToPierce);
        }

        private void UpdateAnimation()
        {
            if (animator == null || !animator.HasFrames)
            {
                return;
            }

            if (moving)
            {
                animator.Resume();
            }
            else
            {
                animator.Pause();
            }
        }

        private void PlayWalkAnimation()
        {
            if (animator == null || data == null)
            {
                return;
            }

            Sprite[] walkFrames = art==null ? data.WalkFrames : art.Walk;
            if (walkFrames == null || walkFrames.Length == 0)
            {
                return;
            }

            animator.Configure(walkFrames, data.WalkFramesPerSecond, true);
            animator.Play();
        }

        private void UpdateVisuals()
        {
            if (visual == null)
            {
                return;
            }

            float bob = moving ? Mathf.Sin(Time.time * walkBobSpeed + bobSeed) * walkBobAmplitude : 0f;
            bool bomb=role==ZombieRole.Bomb;
            float pulse=.5f+.5f*Mathf.Sin(Time.time*(bomb?10:4)+bobSeed);
            visual.transform.localPosition=visualBasePosition+Vector3.up*bob;
            float side=visual.flipX?-1:1;
            float offset=role==ZombieRole.Runner ? .23f : .04f;
            eyeLight.transform.localPosition=new Vector3(offset*side,role==ZombieRole.Runner ? .28f : .43f,0);
            eyeLight.transform.localScale=Vector3.one*(bomb ? .12f+pulse*.16f : .1f);
            eyeLight.color=role==ZombieRole.Spitter ? new Color(.57f,1,.05f,.52f) :
                bomb ? new Color(1,.08f,.01f,.43f+pulse*.41f) : new Color(1,.42f,.22f,.33f+pulse*.15f);
        }

        private void FaceDirection(Vector2 direction)
        {
            if (visual != null && Mathf.Abs(direction.x) > 0.01f)
            {
                visual.flipX = direction.x < 0f;
            }
        }

        public static Zombie FindNearest(Vector2 position, float maxRange)
            => EnemyRegistry.NearestZombie(position,maxRange);

        protected override void OnDeath()
        {
            StartMenu.RecordEnemy(role,isElite);
            EnemyRegistry.Unregister(this);
            if (bodyCollider != null) bodyCollider.enabled = false;
            if (body != null) body.simulated = false;
            if (animator != null) animator.Pause();

            ResetStrike();
            if(crown) crown.enabled=false;
            if(eyeLight) eyeLight.enabled=false;
            DropCoins();
            StartCoroutine(Collapse());
        }

        private System.Collections.IEnumerator Collapse()
        {
            for(float elapsed=0;elapsed<.24f;elapsed+=Time.deltaTime)
            {
                if(visual)
                {
                    if(art!=null) visual.sprite=art.Fall[Mathf.Min(3,(int)(elapsed/.06f))];
                    else visual.transform.localScale=new Vector3(1+elapsed,1-elapsed*4,1);
                }
                yield return null;
            }
            if(PoolService.Instance) PoolService.Instance.Despawn(gameObject);
            else Destroy(gameObject);
        }

        private void DropCoins()
        {
            if (data == null || database == null || database.CoinPrefab == null)
            {
                return;
            }

            int totalValue = Mathf.Max(1, Mathf.RoundToInt(data.CoinReward * coinMultiplier));
            CoinBurst.Drop(database.CoinPrefab, transform.position, totalValue, 8, 0.55f);
        }
    }
}
