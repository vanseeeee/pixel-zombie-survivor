using PixelZombieSurvivor.Data;
using UnityEngine;

namespace PixelZombieSurvivor.Player
{
    [System.Flags]
    public enum Kit { Standard=0, Magazine=1, Scope=2, Suppressor=4, Heavy=8, Cryo=16, Signature=32, Forge=64 }

    /// <summary>
    /// Runtime ammo state for one owned weapon. The data asset remains immutable,
    /// while this object holds the clip/reserve that changes during a run.
    /// </summary>
    public sealed class WeaponRuntime
    {
        public WeaponDataSO Data { get; }
        public int Clip { get; private set; }
        public int Reserve { get; private set; }
        public bool IsReloading { get; internal set; }

        public WeaponRuntime(WeaponDataSO data)
        {
            Data = data;
            Clip = data.ClipSize;
            Reserve = data.StartingReserveAmmo;
        }

        public Kit Mods {get; private set;}
        public Kit Ammo {get; private set;}
        public int Grade {get; private set;}
        public static readonly string[] Grades={"Обычное","Необычное","Редкое","Эпическое","Легендарное"};
        public static readonly Color[] Tints={Color.white,new Color(.51f,1,.59f),new Color(.44f,.81f,1),
            new Color(.86f,.58f,1),new Color(1,.79f,.26f)};
        public bool Has(Kit kit) => (Mods & kit)!=0;
        public bool Special(string id) => Has(Kit.Signature) && Data.name==id;
        public int Capacity => Has(Kit.Magazine) ? Mathf.CeilToInt(Data.ClipSize*1.5f) : Data.ClipSize;
        public float Power => Data.Damage*(1+.15f*Grade)*(Ammo==Kit.Heavy?1.32f:1f);
        public float Interval => Data.ShotInterval*(Ammo==Kit.Heavy?1.14f:1f)*(Special("Weapon_SMG") ? .78f:1f);
        public float Spread => Data.SpreadDegrees*(Has(Kit.Scope) ? .55f:1f)*(Special("Weapon_AK47") ? .55f:1f);
        public string Signature => Data.name switch
        {
            "Weapon_Pistol"=>"Казнь   •   последняя пуля в магазине всегда критическая",
            "Weapon_SMG"=>"Ускоренный затвор   •   интервал выстрела −22%",
            "Weapon_AK47"=>"Стабилизатор   •   разброс −45%",
            "Weapon_M4A1"=>"Матчевый ствол   •   шанс критического удара +18 п. п.",
            "Weapon_LMG"=>"Лента   •   перезарядка −35%",
            _=>"Картечь   •   ещё 3 дробины"
        };

        public int Cost(Kit kit)
        {
            if(kit==Kit.Forge) return Grade>=4 ? -1 : 160+Grade*160;
            if(kit==Kit.Standard) return Ammo==Kit.Standard ? -1 : 0;
            if(Has(kit)) return (kit==Kit.Heavy || kit==Kit.Cryo) && Ammo!=kit ? 0 : -1;
            return kit switch { Kit.Magazine=>160,Kit.Scope=>140,Kit.Suppressor=>110,Kit.Heavy=>240,
                Kit.Cryo=>280,Kit.Signature=>420,_=>-1 };
        }

        internal void Install(Kit kit)
        {
            if(kit==Kit.Forge) { Grade++; return; }
            Mods|=kit;
            if(kit==Kit.Standard || kit==Kit.Cryo || kit==Kit.Heavy) Ammo=kit;
        }

        internal void RestoreKit(int grade,Kit mods,Kit ammo)
        {
            Grade=grade;
            Mods=mods;
            Ammo=ammo;
        }

        public bool CanFire => Clip > 0;

        internal void Restore(int clip,int reserve)
        {
            Clip=clip;
            Reserve=reserve;
        }

        public bool ConsumeRound()
        {
            if (Clip <= 0)
            {
                return false;
            }

            Clip--;
            return true;
        }

        public int AddReserve(int amount)
        {
            if (amount <= 0)
            {
                return 0;
            }

            int previous = Reserve;
            Reserve = Mathf.Min(Data.MaxReserveAmmo, Reserve + amount);
            return Reserve - previous;
        }

        public int CompleteReload()
        {
            if (Clip >= Capacity || Reserve <= 0)
            {
                return 0;
            }

            int needed = Capacity - Clip;
            int loaded = Mathf.Min(needed, Reserve);
            Clip += loaded;
            Reserve -= loaded;
            return loaded;
        }

        public bool HasReserveCapacity => Reserve < Data.MaxReserveAmmo;
    }
}
