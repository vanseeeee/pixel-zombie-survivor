using System.Collections.Generic;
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
        private static readonly List<Zombie> ActiveZombies = new List<Zombie>();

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
        private int artRow;
        private float bobSeed;
        private SpriteRenderer headGear,eyeLight,contactShadow;
        private float arrived;
        private int variant;
        private const float BodyScale=1.38f;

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
            if(!headGear)
            {
                headGear=DetailLayer("Salvaged gear",1);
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
            arrived=Time.time+(artRow==7?1.4f:0);
            variant=(variant+1+Mathf.Abs(GetInstanceID()%2))%3;
            headGear.sprite=NightBase.Detail(48+((artRow+variant*3)%8)*24,320,24,16);
            headGear.enabled=variant!=0 && artRow!=8;
            eyeLight.enabled=artRow!=7;
            if(contactShadow) contactShadow.enabled=artRow!=7;
            visual.transform.localScale=Vector3.one*BodyScale;
            UpdateVisuals();
        }
        private bool moving;
        private bool attackPlaying;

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

        private void OnEnable()
        {
            if (!ActiveZombies.Contains(this))
            {
                ActiveZombies.Add(this);
            }

            EnemyRegistry.Register(this);
        }

        private void OnDisable()
        {
            ActiveZombies.Remove(this);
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
            nextAttackTime = 0;
            chilledUntil = 0;
            moving = attackPlaying = false;
            bodyCollider.enabled = true;
            if(visual) visual.transform.localScale=Vector3.one;
            player = playerTarget;
            waveManager = ownerWaveManager;
            data = zombieData;
            artRow = data == null ? 0 : data.name switch
            {
                "Zombie_Walker" => 1, "Zombie_Runner" => 2,
                "Zombie_Brute" => 3, "Zombie_Spitter" => 4,
                "Zombie_Bomb" => 5, "Zombie_Shield" => 6, "Zombie_Digger" => 7, "Zombie_Necro" => 8, _ => 0
            };

            if (data == null)
            {
                Debug.LogError("Zombie initialized without ZombieDataSO.", this);
                return;
            }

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
            ChooseTarget();

            if (animator != null)
            {
                animator.Completed -= HandleAttackAnimationCompleted;
                animator.Completed += HandleAttackAnimationCompleted;
                PlayWalkAnimation();
            }
        }

        private void Update()
        {
            if (!IsAlive)
            {
                return;
            }

            if (Underground()) return;
            if (artRow==8 && Time.time>=nextRaise)
            {
                nextRaise=Time.time+6;
                waveManager.RaiseFallen();
            }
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
            float range = target is SectorCover ? Mathf.Max(data.AttackRange,2.4f) : target is BuildingBase
                ? Mathf.Max(data.AttackRange,.55f+.4f*data.Scale) : data.AttackRange;
            if (distance <= range)
            {
                moving = false;
                if (TryAttack())
                {
                    PlayAttackAnimation();
                }
            }
            else
            {
                moving = true;
                FaceDirection((Vector2)(targetTransform.position - transform.position));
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
                bool detour = nearestBuilding.IsWall && artRow!=3 && artRow!=5 && bestTransform &&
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

        private bool TryAttack()
        {
            if (Time.time < nextAttackTime || target == null || !target.IsAlive)
            {
                return false;
            }

            AudioService.Instance?.PlayHostile(artRow);
            if(artRow==5) { Explode(); return false; }
            nextAttackTime = Time.time + data.AttackCooldown;
            Vector2 direction = targetTransform != null
                ? ((Vector2)targetTransform.position - (Vector2)transform.position).normalized
                : Vector2.right;

            if (data.RangedAttack)
            {
                FireAcid(direction);
                return true;
            }

            target.TakeDamage(new DamageInfo(
                attackDamage,
                transform.position,
                direction,
                Faction.Enemy,
                gameObject));

            return true;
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
            if (animator == null || !animator.HasFrames || attackPlaying)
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

            Sprite[] walkFrames = artRow == 0 ? data.WalkFrames : NightBase.Clip(artRow,2,8);
            if (walkFrames == null || walkFrames.Length == 0)
            {
                return;
            }

            attackPlaying = false;
            animator.Configure(walkFrames, data.WalkFramesPerSecond, true);
            animator.Play();
        }

        private void PlayAttackAnimation()
        {
            if (animator == null || data == null)
            {
                return;
            }

            Sprite[] attackFrames = artRow == 0 ? data.AttackFrames : NightBase.Clip(artRow,10,6);
            if (attackFrames == null || attackFrames.Length == 0)
            {
                return;
            }

            attackPlaying = true;
            animator.Configure(attackFrames, data.AttackFramesPerSecond, false);
        }

        private void HandleAttackAnimationCompleted()
        {
            PlayWalkAnimation();
        }

        private void UpdateVisuals()
        {
            if (visual == null)
            {
                return;
            }

            float bob = moving ? Mathf.Sin(Time.time * walkBobSpeed + bobSeed) * walkBobAmplitude : 0f;
            float rise=Mathf.SmoothStep(0,1,(Time.time-arrived)/.23f);
            float pulse=.5f+.5f*Mathf.Sin(Time.time*(artRow==5?10:4)+bobSeed);
            visual.transform.localScale=new Vector3(BodyScale,BodyScale*(.12f+.88f*rise),1);
            visual.transform.localPosition=visualBasePosition+Vector3.up*(bob-.66f*(1-rise));
            float side=visual.flipX?-1:1;
            float offset=artRow==2 ? .21f : 0;
            headGear.flipX=visual.flipX;
            headGear.transform.localScale=Vector3.one*.73f;
            headGear.transform.localPosition=new Vector3(offset*side,.49f,0);
            eyeLight.transform.localPosition=new Vector3((offset+.08f)*side,.24f,0);
            eyeLight.transform.localScale=Vector3.one*(artRow==5 ? .12f+pulse*.22f : .11f);
            eyeLight.color=artRow==4 ? new Color(.57f,1,.05f,.52f) :
                artRow==5 ? new Color(1,.08f,.01f,.43f+pulse*.41f) : new Color(1,.78f,.22f,.33f+pulse*.15f);
        }

        private void FaceDirection(Vector2 direction)
        {
            if (visual != null && Mathf.Abs(direction.x) > 0.01f)
            {
                visual.flipX = direction.x < 0f;
            }
        }

        public static Zombie FindNearest(Vector2 position, float maxRange)
        {
            Zombie nearest = null;
            float bestSqrDistance = maxRange * maxRange;

            for (int i = 0; i < ActiveZombies.Count; i++)
            {
                Zombie zombie = ActiveZombies[i];
                if (zombie == null || !zombie.IsAlive)
                {
                    continue;
                }

                float sqrDistance = ((Vector2)zombie.transform.position - position).sqrMagnitude;
                if (sqrDistance < bestSqrDistance)
                {
                    bestSqrDistance = sqrDistance;
                    nearest = zombie;
                }
            }

            return nearest;
        }

        protected override void OnDeath()
        {
            ActiveZombies.Remove(this);
            EnemyRegistry.Unregister(this);
            if (bodyCollider != null) bodyCollider.enabled = false;
            if (body != null) body.simulated = false;
            if (animator != null) animator.Pause();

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
                    visual.transform.localScale=new Vector3(BodyScale*(1+elapsed),BodyScale*(1-elapsed*4),1);
                    visual.transform.localPosition=visualBasePosition+Vector3.down*(elapsed*2.7f);
                }
                yield return null;
            }
            if(PoolService.Instance) PoolService.Instance.Despawn(gameObject);
            else Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (animator != null)
            {
                animator.Completed -= HandleAttackAnimationCompleted;
            }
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
