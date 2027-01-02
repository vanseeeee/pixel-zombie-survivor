using PixelZombieSurvivor.UI;
using System.Collections;
using PixelZombieSurvivor.Building;
using PixelZombieSurvivor.Combat;
using PixelZombieSurvivor.Core;
using UnityEngine;

namespace PixelZombieSurvivor.Waves
{
    public sealed class Extraction : MonoBehaviour
    {
        private string summary;
        private bool victory, proceed, skip;
        private int previousKills;
        private float startTime;
        private float clock;
        private SpriteRenderer helicopter, shadow, rotor;
        private Vector3 origin;

#if UNITY_EDITOR
        public void AdvanceSmokeTest()
        {
            if (!Application.isBatchMode || !helicopter) return;
            skip=true;
            proceed=true;
        }
#endif

        private void Start()
        {
            startTime=Time.time;
            previousKills=GameManager.Instance.WaveManager.TotalKills;
        }

        public IEnumerator MoveToNext(WaveManager waves)
        {
            var game=GameManager.Instance;
            var scene=Sector.Instance.GetComponent<NightBase>();
            game.ShopManager.ForceClose();
            game.PlacementController.CancelPlacement();
            game.PlacementController.CloseSelection();
            game.SetTransit(true);
            foreach(var p in FindObjectsByType<Projectile>()) p.Recall();
            int refund=0;
            for(int i=BuildingBase.Active.Count-1;i>=0;i--)
            {
                var b=BuildingBase.Active[i];
                if (!b || !b.IsAlive || !b.HasCell) continue;
                refund+=b.InvestedCoins;
                b.Demolish(false);
            }
            CurrencyManager.Instance.Add(refund);
            var cameraRig=FindAnyObjectByType<CameraFollow2D>();
            var player=game.Player;
            var originalScale=player.transform.localScale;
            var body=player.GetComponent<Rigidbody2D>();
            body.linearVelocity=Vector2.zero;
            body.simulated=false;
            origin=player.transform.position;
            helicopter=scene.Put("Transport",Sector.Region(0,448,128,64),0,0,45);
            shadow=scene.Put("Transport shadow",helicopter.sprite,0,0,2);
            shadow.color=new Color(0,0,0,.57f);
            rotor=scene.Put("Rotor",RuntimeSprites.White,0,0,46);
            rotor.color=new Color(.64f,.7f,.76f,.7f);
            rotor.transform.localScale=new Vector3(6,.12f,1);
            skip=false;
            proceed=false;
            clock=0;
            while(clock<4 && !skip)
            {
                clock+=Time.unscaledDeltaTime;
                skip=Input.GetKeyDown(KeyCode.Space);
                float land=Mathf.SmoothStep(0,1,clock/1.6f);
                if(cameraRig) cameraRig.ExtractionView=land;
                float takeoff=Mathf.SmoothStep(0,1,(clock-2.6f)/1.4f);
                Vector3 pad=Vector3.Lerp(origin,Vector3.zero,land);
                Fly(pad+Vector3.right*((land-1)*25+takeoff*25),1-land+takeoff);
                player.transform.position=Vector3.Lerp(origin,Vector3.zero,Mathf.SmoothStep(0,1,(clock-1.6f)));
                if(clock>=2.6f) player.transform.localScale=Vector3.zero;
                yield return null;
            }
            player.transform.localScale=Vector3.zero;
            body.position=Vector2.zero;
            player.transform.position=Vector3.zero;
            var menu=game.GetComponent<StartMenu>();
            victory=waves.CurrentWave==30 && (!menu || !menu.Endless);
            summary=$"{Sector.Names[Sector.Instance.Index]}   •   волн пройдено {waves.CurrentWave}\nУбито {waves.TotalKills-previousKills}   •   время {Time.time-startTime:0} с   •   возврат {refund}";
            previousKills=waves.TotalKills;
            float until=Time.unscaledTime+3;
            while(!proceed && (victory || (!skip && Time.unscaledTime<until)))
            {
                if(!victory && Input.GetKeyDown(KeyCode.Space)) skip=true;
                yield return null;
            }
            if(victory && menu) menu.EnterEndless();
            summary=null;
            CombatEffects.Instance?.Clear();
            yield return Sector.Instance.Load(waves.CurrentWave/5%6);
            clock=0;
            while(!skip && clock<2)
            {
                clock+=Time.unscaledDeltaTime;
                skip=Input.GetKeyDown(KeyCode.Space);
                float f=Mathf.SmoothStep(0,1,clock/1.3f);
                if(cameraRig) cameraRig.ExtractionView=1-f;
                Fly(Vector3.left*24*(1-f),1-f);
                if(clock>1.3f)
                {
                    player.transform.localScale=originalScale;
                    player.transform.position=Vector3.down*((clock-1.3f)*2);
                }
                yield return null;
            }
            player.transform.localScale=originalScale;
            player.transform.position=Vector3.down*1.4f;
            if(cameraRig) cameraRig.ExtractionView=0;
            body.simulated=true;
            body.position=player.transform.position;
            Destroy(helicopter.gameObject);
            Destroy(shadow.gameObject);
            Destroy(rotor.gameObject);
            game.SetTransit(false);
            startTime=Time.time;
        }

        private void Fly(Vector3 point,float height)
        {
            helicopter.transform.position=point;
            helicopter.transform.localScale=Vector3.one*(1+height*.45f);
            shadow.transform.position=point+Vector3.down*(.2f+height*2);
            rotor.transform.SetPositionAndRotation(point+Vector3.right*.55f,Quaternion.Euler(0,0,Time.unscaledTime*1060));
        }

        private void OnGUI()
        {
            if(!helicopter || !GameManager.Instance || !GameManager.Instance.InTransit) return;
            if(summary==null)
            {
                FieldMenu.Label(new Rect(30,Screen.height-50,260,32),"Пробел — пропустить");
                return;
            }
            float x=Screen.width*.5f-225,y=Screen.height*.5f-74;
            FieldMenu.Box(new Rect(x,y,450,148),victory?"КАМПАНИЯ ПРОЙДЕНА":"ЭВАКУАЦИЯ");
            FieldMenu.Label(new Rect(x+20,y+36,414,60),summary);
            if(FieldMenu.Button(new Rect(x+20,y+96,205,36),victory?"Бесконечный режим":"Продолжить")) proceed=true;
            if(victory && FieldMenu.Button(new Rect(x+235,y+96,191,36),"Завершить игру"))
            {
                PlayerPrefs.SetInt("PZS.Record",Mathf.Max(30,PlayerPrefs.GetInt("PZS.Record",0)));
                PlayerPrefs.Save();
                if(!Application.isBatchMode) Checkpoint.Clear();
                GameManager.Instance.RestartGame();
            }
        }
    }
}
