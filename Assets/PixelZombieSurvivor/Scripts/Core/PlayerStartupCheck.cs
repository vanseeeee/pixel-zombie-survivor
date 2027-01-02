using System.Collections;
using PixelZombieSurvivor.Player;
using UnityEngine;

namespace PixelZombieSurvivor.Core
{
    // Opt-in check for the packaged player. Never creates a run save or modifies the profile.
    internal static class PlayerStartupCheck
    {
        internal static IEnumerator Run(GameManager game)
        {
            bool failed=false;
            void Log(string message,string trace,LogType kind)
            {
                if(kind==LogType.Exception || kind==LogType.Error || kind==LogType.Assert) failed=true;
            }
            Application.logMessageReceived+=Log;
            var waves=game.WaveManager;
            int frames=0;
            while(!waves.AwaitingStart && frames++<300) yield return null;
            var db=game.ShopManager.Database;
            var inventory=game.Player.GetComponent<PlayerWeaponController>();
            bool ready=waves.AwaitingStart && db && db.Zombies.Count==8 && db.Buildings.Count==12 &&
                db.Weapons.Count==6 && db.WaveSettings.Roster.Count==8 && inventory && inventory.CurrentWeapon!=null &&
                Sector.Instance && Sector.Instance.Index==0 && FieldArt.Get(0);
            if(ready)
            {
                var sector=Sector.Instance;
                var weather=sector.GetComponent<NightWeather>();
                ready=weather && weather.CheckYard(true);
                // Exercise a full rotation before combat in this isolated startup check.
                for(int i=1;i<=Sector.Names.Length && ready;i++)
                {
                    int next=i%Sector.Names.Length;
                    yield return sector.Load(next);
                    yield return null;
                    ready=sector.Index==next && weather.CheckYard(next==0);
                }
                Debug.Log("[PLAYER-CHECK] sectors and lamp reflections="+ready);
            }
            Debug.Log("[PLAYER-CHECK] ready="+ready);
            if(ready) waves.StartNextWave();
            frames=0;
            while(ready && waves.AliveZombies==0 && frames++<300) yield return null;
            for(int i=0;i<5;i++) yield return null;
            Application.logMessageReceived-=Log;
            bool ok=ready && !failed && waves.IsWaveActive && waves.CurrentWave==1 && waves.AliveZombies>0;
            Debug.Log($"[PLAYER-CHECK] wave={waves.CurrentWave} enemies={waves.AliveZombies} result={(ok?"PASS":"FAIL")}");
            Application.Quit(ok ? 0 : 1);
        }
    }
}
