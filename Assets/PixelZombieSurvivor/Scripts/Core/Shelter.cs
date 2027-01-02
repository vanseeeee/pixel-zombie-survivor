using PixelZombieSurvivor.UI;
using PixelZombieSurvivor.Data;
using PixelZombieSurvivor.Player;
using UnityEngine;

namespace PixelZombieSurvivor.Core
{
    public sealed partial class StartMenu
    {
        private const string Prefix="PZS.Base.";
        private static readonly string[] Names={"Стрелок","Разведчица","Сапёр"};
        private static readonly string[] Skills={"+12 HP","+14% скорости","+200 монет"};
        private static readonly string[] Rooms={"Лазарет   +5 HP","Склад   +40 монет","Оружейная   +12 патронов"};
        private static readonly string[] Tasks={"Убить 100 врагов","Подобрать 5 грузов","Победить 10 элитных","Пройти 3 волны без потери HP"};
        private static readonly string[] Meters={"Kills","Cargo","Elite","Clean"};
        private static readonly int[] Goals={100,5,10,3};
        private static readonly string[] Notes={
            "Заходи за спину во время замаха.",
            "Быстро сокращает дистанцию. Стреляй на отходе.",
            "Тяжёлые кулаки. Уводи от стен.",
            "Уйди с линии кислоты. Первый ряд стен не спасёт.",
            "Красное кольцо. Убей до взрыва или отступи.",
            "Защищает соседей. Бей первым.",
            "Трещины отмечают выход из земли.",
            "Зелёный круг. Прерви воскрешение убийством."};
        private Vector2 libraryScroll;
        private bool hurt;
        internal int Operative {get; private set;}

        private static int Stat(string key) => PlayerPrefs.GetInt(Prefix+key,0);
        private static void Put(string key,int value) => PlayerPrefs.SetInt(Prefix+key,value);
        private static void Add(string key,int amount=1) => Put(key,Stat(key)+amount);
        internal static void RecordEnemy(ZombieRole role,bool elite)
        {
            if(Application.isBatchMode) return;
            Add("Enemy"+(int)role);
            if(elite) Add("Elite");
        }
        internal static void RecordCargo()
        {
            if(!Application.isBatchMode) Add("Cargo");
        }

        private void BeginShelterRun(Checkpoint resume)
        {
            Operative=resume!=null ? resume.operative : Mathf.Clamp(Stat("Role"),0,2);
            var p=game.Player;
            if(Operative==1) p.GetComponent<PlayerController>().AddSpeedBonus(.14f);
            if(resume==null)
            {
                p.SetMaxHealth(p.MaxHealth+5*Stat("Room0")+(Operative==0?12:0));
                CurrencyManager.Instance.Add(40*Stat("Room1")+(Operative==2?200:0));
                p.GetComponent<PlayerWeaponController>().AddAmmoToAll(12*Stat("Room2"));
                Put("PaidWave",0);
                PlayerPrefs.Save();
            }
            p.Damaged+=MarkHurt;
            game.WaveManager.WaveStarted+=StartChallenge;
        }

        private void StartChallenge(int wave) => hurt=false;
        private void MarkHurt(DamageableBehaviour victim,DamageInfo damage) => hurt=true;
        private void Bank(int wave)
        {
            if(wave<=Stat("PaidWave")) return;
            Put("PaidWave",wave);
            Add("Scrap",wave%5==0 ? 6 : 2);
            if(!hurt) Add("Clean");
        }

        private void ShelterMenu()
        {
            FieldMenu.Label($"УБЕЖИЩЕ     •     Детали   {Stat("Scrap")}");
            FieldMenu.Label("За волну +2, за босса +6. Бонусы с новой игры.");
            for(int i=0;i<3;i++)
            {
                int level=Stat("Room"+i);
                int price=6+level*4;
                GUI.enabled=level<5 && Stat("Scrap")>=price;
                if(FieldMenu.Button(Rooms[i]+"    "+level+"/5   "+(level<5 ? "за "+price : "макс."),GUILayout.Height(32)))
                {
                    Add("Scrap",-price);
                    Add("Room"+i);
                    PlayerPrefs.Save();
                }
            }
            GUI.enabled=true;
            FieldMenu.Label("БОЕЦ   •   Выбор для нового забега");
            for(int i=0;i<3;i++)
            {
                int required=i*5;
                bool locked=PlayerPrefs.GetInt("PZS.Record",0)<required;
                GUI.enabled=!locked && Stat("Role")!=i;
                if(FieldMenu.Button((i==Stat("Role")?"[+] ":"")+Names[i]+"   "+Skills[i]+
                    (locked?"   •   волна "+required:""),GUILayout.Height(32)))
                {
                    Put("Role",i);
                    PlayerPrefs.Save();
                }
            }
            GUI.enabled=true;
            GUILayout.BeginHorizontal();
            if(FieldMenu.Button("Испытания",GUILayout.Height(34))) page=5;
            if(FieldMenu.Button("Энциклопедия",GUILayout.Height(34))) page=6;
            GUILayout.EndHorizontal();
        }

        private static int ChallengeScore(int i) =>
            i==0 ? PlayerPrefs.GetInt("PZS.Kills",0) : Stat(Meters[i]);

        private void Challenges()
        {
            FieldMenu.Label("ИСПЫТАНИЯ   •   +8 деталей за каждое");
            for(int i=0;i<Tasks.Length;i++)
            {
                int score=ChallengeScore(i);
                bool taken=Stat("Task"+i)>0;
                FieldMenu.Label(Tasks[i]);
                GUI.enabled=score>=Goals[i] && !taken;
                if(FieldMenu.Button(taken?"Получено":score>=Goals[i]?"Забрать награду":score+" / "+Goals[i],GUILayout.Height(32)))
                {
                    Put("Task"+i,1);
                    Add("Scrap",8);
                    PlayerPrefs.Save();
                }
                GUI.enabled=true;
            }
        }

        private void Encyclopedia()
        {
            libraryScroll=GUILayout.BeginScrollView(libraryScroll,GUILayout.Height(300));
            foreach(var enemy in game.ShopManager.Database.Zombies)
            {
                int id=(int)enemy.Role;
                if(id<1 || id>Notes.Length) continue;
                int kills=Stat("Enemy"+id);
                GUILayout.BeginVertical(GUI.skin.box);
                if(kills==0) FieldMenu.Label("Неизвестный противник");
                else
                {
                    GUILayout.BeginHorizontal();
                    var sprite=HordeArt.Get(enemy.Role,0).Walk[0];
                    var rect=sprite.rect;
                    var icon=GUILayoutUtility.GetRect(52,52,GUILayout.Width(52));
                    GUI.DrawTextureWithTexCoords(icon,sprite.texture,
                        new Rect(rect.x/1024,rect.y/1024,rect.width/1024,rect.height/1024));
                    FieldMenu.Label($"{enemy.DisplayName}   •   убито {kills}\nБаза   {enemy.MaxHealth:0} HP   {enemy.Damage:0} урона");
                    GUILayout.EndHorizontal();
                    FieldMenu.Label(Notes[id-1]);
                }
                GUILayout.EndVertical();
            }
            GUILayout.EndScrollView();
        }
    }
}
