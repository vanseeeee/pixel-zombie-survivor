using System.Collections.Generic;
using UnityEngine;
using PixelZombieSurvivor.Core;
using PixelZombieSurvivor.Building;

namespace PixelZombieSurvivor.Player
{
    public sealed partial class PlayerBuffs
    {
        private static PlayerBuffs active;
        private readonly int[] ranks=new int[30];
        private readonly List<BuffType> choices=new List<BuffType>(3);
        public IReadOnlyList<BuffType> Choices => choices;
        public static int Rank(BuffType type) => active ? active.ranks[(int)type] : 0;
        private static readonly string[] Titles={
            "Вампиризм","Марш-бросок","Щит","Магнум","Автоматика",
            "Быстрые руки","Картечь","Оптика","Подкалиберные","Дальномер",
            "Кевлар","Выносливость","Адреналин","Прорыв","Аптечка",
            "Линия огня","Сервопривод","Радар","Механик","Бригада",
            "Дивиденды","Контракт","Трофеи","Снабжение","Арсенал",
            "Берсерк","Кровавая цена","Двойной заряд","Стимулятор","Перегрев"};
        private static readonly string[] Effects={
            "+3 HP за убийство","+12% к скорости движения","+30 щита в начале волны",
            "+20% к базовому урону","+18% к базовому темпу стрельбы","−15% времени перезарядки",
            "+1 пуля за выстрел","−25% разброса","+30% к базовой скорости пуль","+25% к базовой дальности",
            "−10% входящего урона","+25 максимального и текущего HP","−20% отката рывка","+20% к базовой длительности рывка",
            "+15 HP в начале волны","+25% базового урона пулевых турелей","+25% базового темпа пулевых турелей",
            "+15% базовой дальности пулевых турелей","+30% к ремонту станций","+30 HP постройкам в начале волны",
            "+4 монеты за цикл генератора","+100 монет в начале волны","+2 монеты за убийство",
            "+15 патронов каждому оружию в начале волны","+60 патронов каждому оружию сразу",
            "+55% базового урона, +20% входящего урона","+600 монет, −15 максимального HP",
            "+2 пули, +50% к разбросу","+30% скорости, +15% входящего урона",
            "+60% базового темпа стрельбы, +30% к времени перезарядки"};
        private static readonly int[] Rarity={3,1,2,1,1,1,4,0,0,0,2,2,1,0,2,2,2,1,0,2,0,3,3,1,0,5,5,5,5,5};
        private static readonly string[] Labels={"Обычная","Необычная","Редкая","Эпическая","Легендарная","Проклятая"};
        private static readonly Color[] Colors={Color.gray,new Color(.35f,.86f,.45f),new Color(.31f,.68f,1),
            new Color(.78f,.48f,1),new Color(1,.8f,.17f),new Color(1,.31f,.32f)};
        public static Color Accent(BuffType card) => Colors[Rarity[(int)card]];
        public string GetBuffTitle(BuffType card) => Titles[(int)card].ToUpperInvariant();
        public string GetBuffDescription(BuffType card) =>
            Labels[Rarity[(int)card]]+"\n\n"+Effects[(int)card]+"\n\nУровень "+Rank(card);

        internal int[] Ranks => ranks;
        internal void RestorePerks(int[] levels,BuffType[] pending,int wave,int kills)
        {
            System.Array.Copy(levels,ranks,ranks.Length);
            lastKills=kills;
            VampirismLevel=Rank(BuffType.Vampirism);
            SpeedLevel=Rank(BuffType.Speed);
            ShieldLevel=Rank(BuffType.Shield);
            controller.AddSpeedBonus(Mathf.Pow(1+speedBonusPerPick,SpeedLevel)*Mathf.Pow(1.3f,Rank(BuffType.Stim))-1);
            health.SetShield(ShieldCapacity);
            choices.Clear();
            choices.AddRange(pending);
            AwaitingChoice=choices.Count==3;
            BuffsChanged?.Invoke();
            if(AwaitingChoice) ChoiceRequested?.Invoke(wave);
        }

        private void Deal()
        {
            choices.Clear();
            var candidates=new List<BuffType>();
            for(int i=0;i<ranks.Length;i++)
                if(i!=(int)BuffType.Bargain || health.MaxHealth>15) candidates.Add((BuffType)i);
            for(int i=0;i<3;i++)
            {
                int n=UnityEngine.Random.Range(0,candidates.Count);
                choices.Add(candidates[n]);
                candidates.RemoveAt(n);
            }
        }

        private void Grant(BuffType type)
        {
            ranks[(int)type]++;
            switch(type)
            {
                case BuffType.Vampirism: VampirismLevel++; health.Heal(vampireHealPerKill); break;
                case BuffType.Speed: SpeedLevel++; controller.AddSpeedBonus(speedBonusPerPick); break;
                case BuffType.Shield: ShieldLevel++; health.SetShield(ShieldCapacity); break;
                case BuffType.Stamina: health.SetMaxHealth(health.MaxHealth+25,false); health.Heal(25); break;
                case BuffType.Bargain: health.SetMaxHealth(health.MaxHealth-15,false); CurrencyManager.Instance.Add(600); break;
                case BuffType.Cache: GetComponent<PlayerWeaponController>().AddAmmoToAll(60); break;
                case BuffType.Stim: controller.AddSpeedBonus(.3f); break;
            }
        }

        private void Restock()
        {
            health.Heal(15*Rank(BuffType.Medic));
            CurrencyManager.Instance.Add(100*Rank(BuffType.Contract));
            if(Rank(BuffType.Resupply)>0) GetComponent<PlayerWeaponController>().AddAmmoToAll(15*Rank(BuffType.Resupply));
            foreach(var building in BuildingBase.Active)
                if(building && building.IsAlive) building.Heal(30*Rank(BuffType.Crew));
        }
    }
}
