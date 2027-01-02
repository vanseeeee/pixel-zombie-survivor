using System;
using System.Collections.Generic;
using PixelZombieSurvivor.Core;
using PixelZombieSurvivor.Data;
using UnityEngine;

namespace PixelZombieSurvivor.Building
{
    /// <summary>
    /// Base for every deployable. Registers itself for zombie targeting and repair,
    /// owns HP, grid occupancy and the shared level/upgrade economy.
    /// </summary>
    public class BuildingBase : DamageableBehaviour
    {
        private static readonly List<BuildingBase> ActiveBuildings = new List<BuildingBase>();

        [SerializeField] private WorldHealthBar healthBar;
        [SerializeField] private BuildingDataSO data;

        public BuildingDataSO Data => data;
        public static IReadOnlyList<BuildingBase> Active => ActiveBuildings;

        public int Level { get; private set; } = 1;
        public int InvestedCoins { get; private set; }
        public Vector2Int Cell { get; private set; }
        public bool HasCell { get; private set; }

        public event Action<BuildingBase> Upgraded;
        public event Action<BuildingBase, int> Removed;

        public enum Path { None, Armor, Regeneration }
        public Path Branch {get; private set;}
        public bool Controlled {get; internal set;}
        private float nextRepair;
        public float PowerBonus {get; private set;}=1;
        public bool Powered => !Waves.FieldEvents.Dark || PowerBonus>1 || data.BuildingType==BuildingType.Station;
        private float nextSupply;
        private SpriteRenderer horizontal,vertical;

        public bool Specialize(Path choice)
        {
            if(!HasCell || !IsAlive || Level<2 || Branch!=Path.None ||
                (choice!=Path.Armor && choice!=Path.Regeneration) || !GameManager.Instance ||
                !GameManager.Instance.IsRunning || GameManager.Instance.IsPaused) return false;
            Branch=choice;
            Upgraded?.Invoke(this);
            return true;
        }

        private bool Linked(Vector2Int offset)
        {
            var adjacent=GridManager.Instance.GetBuilding(Cell+offset);
            return adjacent && adjacent.IsWall;
        }

        private void Join(ref SpriteRenderer join,bool connected,bool upright)
        {
            if(connected && !join)
            {
                join=new GameObject("Wall coupler").AddComponent<SpriteRenderer>();
                join.transform.SetParent(transform,false);
                join.sprite=FieldArt.Get(22);
                join.sortingOrder=6;
                join.transform.localScale=Vector3.one*.64f;
                join.transform.localPosition=(upright?Vector3.up:Vector3.right)*GridManager.Instance.CellSize*.5f;
                if(upright) join.transform.localRotation=Quaternion.Euler(0,0,90);
            }
            if(join) join.enabled=connected;
        }

        private void Update()
        {
            if(!HasCell || !IsAlive || Time.time<nextSupply) return;
            nextSupply=Time.time+.2f;
            if(Branch==Path.Regeneration && Time.time>=nextRepair && CurrentHealth<MaxHealth)
            {
                Heal(MaxHealth*.02f);
                nextRepair=Time.time+1;
            }
            if(IsWall)
            {
                Join(ref horizontal,Linked(Vector2Int.right),false);
                Join(ref vertical,Linked(Vector2Int.up),true);
                return;
            }
            PowerBonus=1;
            foreach(var station in ActiveBuildings)
            {
                if(!station || !station.HasCell || !station.IsAlive || station.Data.BuildingType!=BuildingType.Station) continue;
                float range=station.Data.GetTurretRange(station.Level);
                if((station.transform.position-transform.position).sqrMagnitude<=range*range)
                { PowerBonus=1.25f; break; }
            }
        }

        public override void TakeDamage(DamageInfo damage)
        {
            float factor=Branch==Path.Armor ? .75f : 1;
            if(IsWall && HasCell && (Linked(Vector2Int.left)||Linked(Vector2Int.right)||
                Linked(Vector2Int.up)||Linked(Vector2Int.down))) factor*=.8f;
            base.TakeDamage(new DamageInfo(damage.Amount*factor,damage.Point,damage.Direction,damage.SourceFaction,damage.Source));
        }
        public bool IsTurret => data != null && data.BuildingType == BuildingType.Turret;
        public bool IsWall => data != null && data.BuildingType == BuildingType.Wall;
        public bool IsMaxLevel => data == null || Level >= data.MaxLevel;
        public int NextUpgradeCost => data != null ? data.GetUpgradeCost(Level) : 0;
        public int SellValue => data != null ? data.GetSellValue(InvestedCoins) : 0;

        protected override void Awake()
        {
            base.Awake();
            if (healthBar == null)
            {
                healthBar = GetComponentInChildren<WorldHealthBar>(true);
            }
        }

        private void OnEnable()
        {
            if (!ActiveBuildings.Contains(this))
            {
                ActiveBuildings.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveBuildings.Remove(this);
        }

        public void Initialize(BuildingDataSO buildingData)
        {
            data = buildingData;
            Level = 1;
            InvestedCoins = data != null ? data.Price : 0;
            HasCell = false;
            SetMaxHealth(data != null ? data.GetMaxHealth(Level) : 100f, true);
            healthBar?.Bind(this);
            if (!GetComponent<DefenceModule>()) gameObject.AddComponent<DefenceModule>();
        }

        /// <summary>Called by <see cref="GridManager"/> when the building occupies a cell.</summary>
        public void AssignCell(Vector2Int cell)
        {
            Cell = cell;
            HasCell = true;
        }

        internal void RestoreLevel(int level,int invested,float hp,Path branch=Path.None)
        {
            Branch=branch;
            Level=level;
            InvestedCoins=invested;
            RestoreVitals(Data.GetMaxHealth(level),hp);
            Upgraded?.Invoke(this);
        }

        public bool TryUpgrade()
        {
            if (data == null || !IsAlive || IsMaxLevel)
            {
                return false;
            }

            int cost = NextUpgradeCost;
            CurrencyManager currency = CurrencyManager.Instance;
            if (currency == null || !currency.TrySpend(cost))
            {
                return false;
            }

            float previousMax = MaxHealth;
            Level++;
            InvestedCoins += cost;

            float nextMax = data.GetMaxHealth(Level);
            SetMaxHealth(nextMax, false);
            Heal(Mathf.Max(0f, nextMax - previousMax));

            Upgraded?.Invoke(this);
            return true;
        }

        /// <summary>Removes the building and optionally refunds part of the invested coins.</summary>
        private bool removed;

        public void Demolish(bool refund)
        {
            if (removed) return;
            removed = true;
            ActiveBuildings.Remove(this);
            if (!IsAlive)
            {
                return;
            }

            int refunded = refund ? SellValue : 0;
            if (refunded > 0)
            {
                CurrencyManager.Instance?.Add(refunded);
            }

            GridManager.Instance?.ReleaseBuilding(this);
            HasCell = false;
            Removed?.Invoke(this, refunded);
            Destroy(gameObject);
        }

        public static BuildingBase FindNearest(Vector2 position, float maxDistance = 100f)
        {
            BuildingBase nearest = null;
            float bestSqrDistance = maxDistance * maxDistance;

            for (int i = 0; i < ActiveBuildings.Count; i++)
            {
                BuildingBase building = ActiveBuildings[i];
                if (building == null || !building.IsAlive)
                {
                    continue;
                }

                float sqrDistance = ((Vector2)building.transform.position - position).sqrMagnitude;
                if (sqrDistance < bestSqrDistance)
                {
                    bestSqrDistance = sqrDistance;
                    nearest = building;
                }
            }

            return nearest;
        }

        protected override void OnDeath()
        {
            ActiveBuildings.Remove(this);
            GridManager.Instance?.ReleaseBuilding(this);
            HasCell = false;
            Removed?.Invoke(this, 0);
            Combat.CombatEffects.Instance?.Impact(transform.position,false);
            Destroy(gameObject, 0.05f);
        }
    }
}
