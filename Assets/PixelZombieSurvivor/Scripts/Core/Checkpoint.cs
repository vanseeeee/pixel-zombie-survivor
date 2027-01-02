using System;
using System.IO;
using System.Collections.Generic;
using PixelZombieSurvivor.Building;
using PixelZombieSurvivor.Data;
using PixelZombieSurvivor.Player;
using UnityEngine;

namespace PixelZombieSurvivor.Core
{
    [Serializable]
    public sealed class Checkpoint
    {
        [Serializable] public struct Gun { public string id; public int clip,reserve,grade; public Kit mods,ammo; }
        [Serializable] public struct Structure { public string id; public Vector2Int cell; public int level,invested; public BuildingBase.Path branch; public float hp; }
        public int operative,seed,version,wave,sector,kills,money,equipped;
        public bool endless,expanded;
        public float hp,maximum,shield;
        public Vector3 location;
        public int[] ranks;
        public float[] cover;
        public BuffType[] choices;
        public List<Gun> guns=new List<Gun>();
        public List<Structure> buildings=new List<Structure>();
        private static string PathName => Path.Combine(Application.persistentDataPath,"run-v2.json");

#if UNITY_EDITOR
        // All destructive recovery checks use a disposable directory outside the user's slot.
        public static bool CheckRecovery(GameManager game)
        {
            string dir=Path.Combine(Application.temporaryCachePath,"pzs-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string path=Path.Combine(dir,"probe.json");
                string initial=WriteTo(path,game,false,null);
                var first=ReadFrom(path);
                if(first==null || first.endless || first.money!=CurrencyManager.Instance.Balance ||
                    first.guns.Count!=game.Player.GetComponent<PlayerWeaponController>().OwnedWeapons.Count)
                    return false;
                var gun=first.guns[0];
                gun.grade=4;
                gun.mods=Kit.Magazine | Kit.Cryo;
                gun.ammo=Kit.Cryo;
                gun.clip=Mathf.CeilToInt(game.ShopManager.Database.StartingWeapon.ClipSize*1.5f);
                first.guns[0]=gun;
                if(!first.Valid()) return false;
                gun.ammo=Kit.Heavy;
                first.guns[0]=gun;
                if(first.Valid()) return false;
                string second=WriteTo(path,game,true,initial);
                if(second==initial || ReadFrom(path)?.endless!=true) return false;
                File.WriteAllText(path,"{}");
                if(ReadFrom(path)?.endless!=false) return false;
                WriteTo(path,game,true,null);
                File.WriteAllText(path,"{");
                if(ReadFrom(path)?.endless!=false) return false;
                File.Delete(path+".bak");
                File.WriteAllText(path+".tmp",initial);
                return ReadFrom(path)==null;
            }
            finally
            {
                Directory.Delete(dir,true);
            }
        }
#endif

        private static T Lookup<T>(IReadOnlyList<T> catalogue,string id) where T:ScriptableObject
        {
            foreach(var entry in catalogue) if(entry && entry.name==id) return entry;
            return null;
        }

        public static Checkpoint Read() => ReadFrom(PathName);

        private static Checkpoint ReadFrom(string primary)
        {
            foreach(var path in new[]{primary,primary+".bak"})
            {
                if(!File.Exists(path)) continue;
                try
                {
                    var value=JsonUtility.FromJson<Checkpoint>(File.ReadAllText(path));
                    if(value!=null && value.Valid()) return value;
                }
                catch(Exception e) when(e is IOException || e is ArgumentException || e is UnauthorizedAccessException)
                {
                    Debug.LogWarning(e.Message);
                }
            }
            return null;
        }

        private bool Valid()
        {
            var db=GameDatabaseSO.Load();
            if(seed<0 || seed>10000000 || operative<0 || operative>2 || version!=2 || wave<0 || sector!=wave/5%6 || money<0 || kills<0 ||
               !(hp>0 && hp<=maximum && maximum<1000000) || !(shield>=0) ||
               !(Mathf.Abs(location.x)<21 && Mathf.Abs(location.y)<13) ||
               ranks==null || ranks.Length!=30 || choices==null || (choices.Length!=0 && choices.Length!=3) ||
               guns==null || guns.Count==0 || guns[0].id!=db.StartingWeapon.name ||
               equipped<0 || equipped>=guns.Count || buildings==null) return false;
            if(cover!=null)
                foreach(float hpLeft in cover) if(!(hpLeft>=0 && hpLeft<=180)) return false;
            var picked=new HashSet<BuffType>();
            foreach(var c in choices) if((uint)c>=30 || !picked.Add(c)) return false;
            foreach(int rank in ranks) if(rank<0 || rank>wave/3) return false;
            var weapons=new HashSet<string>();
            foreach(var gun in guns)
            {
                var data=Lookup(db.Weapons,gun.id);
                if(!data || !weapons.Add(gun.id) || gun.clip<0 || gun.grade<0 || gun.grade>4 ||
                   ((int)gun.mods & ~63)!=0 || (gun.ammo!=Kit.Standard && gun.ammo!=Kit.Heavy && gun.ammo!=Kit.Cryo) ||
                   (gun.ammo & gun.mods)!=gun.ammo ||
                   gun.clip>((gun.mods & Kit.Magazine)!=0 ? Mathf.CeilToInt(data.ClipSize*1.5f) : data.ClipSize) ||
                   gun.reserve<0 || gun.reserve>data.MaxReserveAmmo) return false;
            }
            var cells=new HashSet<Vector2Int>();
            foreach(var b in buildings)
            {
                var data=Lookup(db.Buildings,b.id);
                if(!data || !cells.Add(b.cell) || !GridManager.Instance.IsInsideFullArena(b.cell) ||
                   b.level<1 || b.level>data.MaxLevel || b.invested<0 || (uint)b.branch>2 || (b.level<2 && b.branch!=BuildingBase.Path.None) || !(b.hp>0 && b.hp<=data.GetMaxHealth(b.level))) return false;
            }
            return true;
        }

        public static void Clear()
        {
            foreach(string suffix in new[]{".bak",".tmp",""}) File.Delete(PathName+suffix);
        }

        public static string Write(GameManager game,bool endless,string previous)
            => WriteTo(PathName,game,endless,previous);

        private static string WriteTo(string path,GameManager game,bool endless,string previous)
        {
            var p=game.Player;
            var inventory=p.GetComponent<PlayerWeaponController>();
            var perks=p.GetComponent<PlayerBuffs>();
            var save=new Checkpoint
            {
                operative=game.GetComponent<StartMenu>()?.Operative ?? 0,
                seed=game.WaveManager.Seed,version=2,wave=game.WaveManager.CurrentWave,sector=Sector.Instance.Index,
                kills=game.WaveManager.TotalKills,money=CurrencyManager.Instance.Balance,
                equipped=inventory.CurrentIndex,endless=endless,expanded=GridManager.Instance.IsExpanded,
                hp=p.CurrentHealth,maximum=p.MaxHealth,shield=p.Shield,location=p.transform.position,
                cover=Sector.Instance.SaveCover(),ranks=perks.Ranks,choices=new List<BuffType>(perks.Choices).ToArray()
            };
            foreach(var gun in inventory.OwnedWeapons)
                save.guns.Add(new Gun{id=gun.Data.name,clip=gun.Clip,reserve=gun.Reserve,grade=gun.Grade,mods=gun.Mods,ammo=gun.Ammo});
            foreach(var b in BuildingBase.Active)
                if(b && b.HasCell && b.IsAlive)
                    save.buildings.Add(new Structure{id=b.Data.name,cell=b.Cell,level=b.Level,branch=b.Branch,invested=b.InvestedCoins,hp=b.CurrentHealth});
            string json=JsonUtility.ToJson(save);
            if(json==previous) return previous;
            using(var file=new FileStream(path+".tmp",FileMode.Create,FileAccess.Write,FileShare.None))
            {
                byte[] bytes=System.Text.Encoding.UTF8.GetBytes(json);
                file.Write(bytes,0,bytes.Length);
                file.Flush(true);
            }
            if(File.Exists(path))
            {
                // Preserve a known-good backup when recovery used it to enter the run.
                bool healthy=false;
                try
                {
                    var existing=JsonUtility.FromJson<Checkpoint>(File.ReadAllText(path));
                    healthy=existing!=null && existing.Valid();
                }
                catch(ArgumentException) { healthy=false; }
                File.Replace(path+".tmp",path,healthy ? path+".bak" : null);
            }
            else File.Move(path+".tmp",path);
            return json;
        }

        public void Apply(GameManager game)
        {
            var db=GameDatabaseSO.Load();
            var player=game.Player;
            if(seed>0 && seed<=10000000) game.WaveManager.Seed=seed;
            game.WaveManager.RestoreProgress(wave,kills);
            // Preserve older v2 saves that predate neutral obstacles.
            Sector.Instance.ClearFor(location,.45f);
            player.GetComponent<Rigidbody2D>().position=location;
            player.transform.position=location;
            player.RestoreVitals(maximum,hp);
            CurrencyManager.Instance.RestoreBalance(money);
            var inventory=player.GetComponent<PlayerWeaponController>();
            for(int i=0;i<guns.Count;i++)
            {
                var gun=guns[i];
                inventory.UnlockWeapon(Lookup(db.Weapons,gun.id),false);
                inventory.OwnedWeapons[i].RestoreKit(gun.grade,gun.mods,gun.ammo);
                inventory.OwnedWeapons[i].Restore(gun.clip,gun.reserve);
            }
            inventory.SelectWeapon(equipped);
            inventory.RefreshKit();
            var grid=GridManager.Instance;
            grid.SetExpanded(expanded);
            foreach(var b in buildings)
            {
                Sector.Instance.ClearFor(grid.CellToWorld(b.cell),.49f);
                var data=Lookup(db.Buildings,b.id);
                var instance=UnityEngine.Object.Instantiate(data.Prefab,grid.CellToWorld(b.cell),Quaternion.identity);
                var building=instance.GetComponent<BuildingBase>();
                building.Initialize(data);
                building.RestoreLevel(b.level,b.invested,b.hp,b.branch);
                if(!grid.TryOccupy(b.cell,building)) UnityEngine.Object.Destroy(instance);
            }
            player.GetComponent<PlayerBuffs>().RestorePerks(ranks,choices,wave,kills);
            player.RestoreShield(shield);
        }
    }
}
