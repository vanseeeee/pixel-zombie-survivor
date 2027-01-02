using PixelZombieSurvivor.UI;
using System.Collections;
using UnityEngine;
using PixelZombieSurvivor.Waves;

namespace PixelZombieSurvivor.Core
{
    public sealed partial class StartMenu : MonoBehaviour
    {
        private GameManager game;
        private Canvas canvas;
        private int page;
        private bool open=true;
        private Checkpoint saved;
        private string previous;
        private float nextSave;
        private bool busy;
        private int fps;
        private float volume,shake,effects,ambience;
        private NightWeather weather;
        private SpriteRenderer[] walkers;
        public bool Endless {get; private set;}
        public void EnterEndless() => Endless=true;

        public void Setup(GameManager manager, Canvas hud)
        {
            game=manager;
            weather=Sector.Instance.GetComponent<NightWeather>();
            effects=PlayerPrefs.GetFloat("PZS.SFX",1);
            ambience=PlayerPrefs.GetFloat("PZS.Ambience",.65f);
            saved=Checkpoint.Read();
            canvas=hud;
            canvas.enabled=false;
            game.SetTransit(true);
            fps=PlayerPrefs.GetInt("PZS.FPS",120);
            volume=PlayerPrefs.GetFloat("PZS.Volume",1);
            shake=PlayerPrefs.GetFloat("PZS.Shake",1);
            QualitySettings.vSyncCount=PlayerPrefs.GetInt("PZS.Sync",0);
            AudioListener.volume=volume;
            Application.targetFrameRate=fps;
            walkers=new SpriteRenderer[4];
            var scene=Sector.Instance.GetComponent<NightBase>();
            for(int i=0;i<walkers.Length;i++)
                walkers[i]=scene.Put("Patrol",HordeArt.Get(Data.ZombieRole.Walker,0).Walk[0],0,0,8);
        }

        private void Update()
        {
            if(!open || busy) return;
            for(int i=0;i<walkers.Length;i++)
            {
                float t=Time.unscaledTime;
                walkers[i].transform.position=new Vector3(Mathf.Repeat(i*9+t*.82f,38)-19,6-i*4);
                walkers[i].sprite=HordeArt.Get((Data.ZombieRole)(i+1),i%2).Walk[(int)(t*7+i)%8];
            }
        }

        private static readonly string[] MenuTitles={"","ДОСТИЖЕНИЯ","СТАТИСТИКА","НАСТРОЙКИ","УБЕЖИЩЕ","ИСПЫТАНИЯ","ЭНЦИКЛОПЕДИЯ"};
        private static readonly string[] Options={"Новая игра","Продолжить","Бесконечный режим","Убежище","Достижения","Статистика","Настройки","Выход"};
        private Vector2 pageScroll;

        private void Front(float scale)
        {
            float width=Screen.width/scale,height=Screen.height/scale;
            float top=(height-570)*.5f;
            FieldMenu.Tile(new Rect(0,0,width,height),new Color(.01f,.04f,.09f,.19f));
            FieldMenu.Tile(new Rect(0,0,419,height),Color.white,0,256,256,256);
            FieldMenu.Tile(new Rect(35,top+24,56,8),UiTheme.Accent,256,320,128,16);
            FieldMenu.Print(new Rect(104,top+17,243,22),"ОПЕРАЦИЯ  /  РУБЕЖ",14,UiTheme.Muted,true);
            FieldMenu.Tile(new Rect(32,top+43,320,112),Color.white,0,0,320,112);
            for(int i=0;i<Options.Length;i++)
            {
                float y=top+171+i*43+(i>2?10:0);
                GUI.enabled=i!=1 || saved!=null;
                string label=i==1 && saved!=null ? "Продолжить  /  "+(saved.wave+1) : Options[i];
                if(FieldMenu.Option(new Rect(35,y,312,37),label,i,i==0))
                {
                    if(i==0) Launch(false);
                    else if(i==1 && saved!=null) Launch(saved.endless,saved);
                    else if(i==2) Launch(true);
                    else if(i==7) Application.Quit();
                    else { page=i==3 ? 4 : i-3; pageScroll=Vector2.zero; }
                }
            }
            GUI.enabled=true;
            FieldMenu.Tile(new Rect(35,top+539,312,1),new Color(.25f,.32f,.4f));
            FieldMenu.Print(new Rect(35,top+543,312,19),"РЕКОРД   /   ВОЛНА "+PlayerPrefs.GetInt("PZS.Record",0),13,UiTheme.Muted,true);

            float x=width-250;
            FieldMenu.Tile(new Rect(x,24,226,37),new Color(.03f,.06f,.105f,.9f));
            FieldMenu.Tile(new Rect(x+12,32,20,20),new Color(.32f,.95f,.77f,.8f+.2f*Mathf.Sin(Time.unscaledTime*3)),360,120,24,24);
            FieldMenu.Print(new Rect(x+42,24,177,37),"07  /  ВОЕННАЯ БАЗА",14,UiTheme.Text,true);
        }

        private void OnGUI()
        {
            if(!open || busy) return;
            float scale=Mathf.Min(Screen.width/960f,Screen.height/570f);
            var prior=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            if(page==0)
            {
                Front(scale);
                GUI.matrix=prior;
                return;
            }
            FieldMenu.Tile(new Rect(0,0,Screen.width/scale,Screen.height/scale),new Color(.01f,.03f,.07f,.69f));
            GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width*.5f-284*scale,Screen.height*.5f-263*scale),Quaternion.identity,Vector3.one*scale);
            FieldMenu.Tile(new Rect(0,0,568,526),UiTheme.Panel);
            FieldMenu.Tile(new Rect(0,0,568,4),UiTheme.Accent);
            FieldMenu.Print(new Rect(22,12,522,46),MenuTitles[page],26,UiTheme.Gold);
            GUILayout.BeginArea(new Rect(24,62,520,450));
            pageScroll=GUILayout.BeginScrollView(pageScroll,GUILayout.Height(387));
            {
                int record=PlayerPrefs.GetInt("PZS.Record",0);
                if(page==1)
                {
                    foreach(int n in new[]{1,5,10,15,20,25,30})
                        FieldMenu.Label((record>=n?"[+] ":"[  ] ")+"Пройти волну "+n);
                    for(int i=0;i<Tasks.Length;i++)
                        FieldMenu.Label((ChallengeScore(i)>=Goals[i]?"[+] ":"[  ] ")+Tasks[i]);
                }
                if(page==2)
                {
                    FieldMenu.Label("Лучшая волна   "+record);
                    FieldMenu.Label("Всего убийств   "+PlayerPrefs.GetInt("PZS.Kills",0));
                    FieldMenu.Label("Начато забегов   "+PlayerPrefs.GetInt("PZS.Runs",0));
                }
                if(page==4) ShelterMenu();
                if(page==5) Challenges();
                if(page==6) Encyclopedia();
                if(page==3)
                {

                    if(Button("Ограничение кадров   "+fps)) fps=fps==60?120:fps==120?144:60;
                    if(Button("Вертикальная синхронизация   "+(QualitySettings.vSyncCount==0?"выкл":"вкл")))
                        QualitySettings.vSyncCount=QualitySettings.vSyncCount==0?1:0;
                    if(Button("Экран   "+Screen.width+" × "+Screen.height))
                        Screen.SetResolution(Screen.width==1280?1920:1280,Screen.width==1280?1080:720,Screen.fullScreenMode);
                    if(Button("Полный экран   "+(Screen.fullScreen?"вкл":"выкл"))) Screen.fullScreen=!Screen.fullScreen;
                    FieldMenu.Label("Громкость");
                    volume=GUILayout.HorizontalSlider(volume,0,1);
                    AudioListener.volume=volume;
                    FieldMenu.Label("Эффекты");
                    effects=GUILayout.HorizontalSlider(effects,0,1);
                    FieldMenu.Label("Звуки окружения");
                    ambience=GUILayout.HorizontalSlider(ambience,0,1);
                    AudioService.Instance?.SetMix(effects,ambience);
                    FieldMenu.Label("Интенсивность дождя");
                    weather.RainDensity=GUILayout.HorizontalSlider(weather.RainDensity,0,1);
                    weather.FullLighting=FieldMenu.Toggle(weather.FullLighting,"Отражения и мерцание");
                    weather.FullParticles=FieldMenu.Toggle(weather.FullParticles,"Густые осадки и туман");
                    FieldMenu.Label("Тряска камеры");
                    shake=GUILayout.HorizontalSlider(shake,0,1);
                    Toggle("PZS.Digits","Цифры урона");
                    Toggle("PZS.Blood","Кровь");
                    FieldMenu.Label("F8  Погода      Esc  Назначение клавиш в игре");

                }
                GUILayout.EndScrollView();
                GUILayout.Space(10);
                if(Button("Назад"))
                {
                    PlayerPrefs.SetFloat("PZS.Volume",volume);
                    PlayerPrefs.SetFloat("PZS.SFX",effects);
                    PlayerPrefs.SetFloat("PZS.Ambience",ambience);
                    PlayerPrefs.SetFloat("PZS.Rain",weather.RainDensity);
                    PlayerPrefs.SetInt("PZS.Lighting",weather.FullLighting?1:0);
                    PlayerPrefs.SetInt("PZS.Particles",weather.FullParticles?1:0);
                    PlayerPrefs.SetFloat("PZS.Shake",shake);
                    PlayerPrefs.SetInt("PZS.Sync",QualitySettings.vSyncCount);
                    PlayerPrefs.SetInt("PZS.FPS",fps);
                    Application.targetFrameRate=fps;
                    PlayerPrefs.Save();
                    pageScroll=Vector2.zero;
                    page=page>=5 ? 4 : 0;
                }
            }
            GUILayout.EndArea();
            GUI.matrix=prior;
        }

        private static void Toggle(string key,string label)
        {
            bool old=PlayerPrefs.GetInt(key,1)!=0;
            bool next=FieldMenu.Toggle(old,label);
            if(old!=next) PlayerPrefs.SetInt(key,next?1:0);
        }

        private static bool Button(string text) => FieldMenu.Button(text,GUILayout.Height(39));


        private int lastKills;
        private void Record(int wave)
        {
            Bank(wave);
            PlayerPrefs.SetInt("PZS.Record",Mathf.Max(wave,PlayerPrefs.GetInt("PZS.Record",0)));
            PlayerPrefs.Save();
        }

        private void CountKills(int kills)
        {
            PlayerPrefs.SetInt("PZS.Kills",PlayerPrefs.GetInt("PZS.Kills",0)+Mathf.Max(0,kills-lastKills));
            lastKills=kills;
        }

        private void LateUpdate()
        {
            if(open || game.IsPaused || !game.WaveManager.AwaitingStart || Time.unscaledTime<nextSave) return;
            nextSave=Time.unscaledTime+.6f;
            SaveNow();
        }

        public void SaveNow()
        {
            if(open || game.InTransit || !game.IsRunning || !game.WaveManager.AwaitingStart) return;
            try { previous=Checkpoint.Write(game,Endless,previous); }
            catch(System.Exception e) { Debug.LogWarning("Не удалось сохранить забег. "+e.Message); }
        }

        private void OnApplicationQuit() => SaveNow();

        private void Launch(bool endless,Checkpoint resume=null)
        {
            if(busy) return;
            busy=true;
            Endless=endless;
            foreach(var walker in walkers) Destroy(walker.gameObject);
            StartCoroutine(Enter(resume));
        }

        private IEnumerator Enter(Checkpoint resume)
        {
            if(resume!=null)
            {
                yield return Sector.Instance.Load(resume.sector,resume.cover);
                resume.Apply(game);
                lastKills=resume.kills;
            }
            else
            {
                Checkpoint.Clear();
                PlayerPrefs.SetInt("PZS.Runs",PlayerPrefs.GetInt("PZS.Runs",0)+1);
            }
            BeginShelterRun(resume);
            game.StateChanged+=OnState;
            game.WaveManager.ReadyForNextWave+=OnReady;
            game.WaveManager.WaveCompleted+=Record;
            game.WaveManager.KillsChanged+=CountKills;
            game.WaveManager.BeginRun();
            canvas.enabled=true;
            game.SetTransit(false);
            open=false;
        }

        private void OnReady(int wave) => SaveNow();

        private void OnState(GameState state)
        {
            if(state!=GameState.GameOver) return;
            PlayerPrefs.Save();
            try { Checkpoint.Clear(); }
            catch(System.IO.IOException e) { Debug.LogWarning(e.Message); }
        }
    }
}
