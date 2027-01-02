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
        private Vector2 settingsScroll;
        private Font titleFace;
        private SpriteRenderer[] walkers;
        public bool Endless {get; private set;}
        public void EnterEndless() => Endless=true;

        public void Setup(GameManager manager, Canvas hud)
        {
            game=manager;
            titleFace=Resources.Load<Font>("OutpostGrid");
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

        private void OnGUI()
        {
            if(!open || busy) return;
            float scale=Mathf.Min(Screen.width/960f,Screen.height/600f);
            var prior=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width*.11f,Screen.height*.5f-238*scale),Quaternion.identity,Vector3.one*scale);
            var tint = GUI.color;
            GUI.color = new Color(.028f,.055f,.1f,.79f);
            GUI.DrawTexture(new Rect(0,0,354,476),Texture2D.whiteTexture);
            GUI.color = tint;
            GUILayout.BeginArea(new Rect(0,0,354,476),GUI.skin.box);
            GUILayout.Space(20);
            var title=new GUIStyle(GUI.skin.label){fontSize=24,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
            if(titleFace) { title.font=titleFace; title.fontStyle=FontStyle.Normal; }
            title.normal.textColor=new Color(1,.8f,.39f);
            GUILayout.Label("PIXEL ZOMBIE SURVIVOR",title);
            GUILayout.Space(14);
            if(page==0)
            {
                if(Button("Новая игра")) Launch(false);
                GUI.enabled=saved!=null;
                if(Button("Продолжить") && saved!=null) Launch(saved.endless,saved);
                GUI.enabled=true;
                if(Button("Бесконечный режим")) Launch(true);
                if(Button("Убежище")) page=4;
                if(Button("Достижения")) page=1;
                if(Button("Статистика")) page=2;
                if(Button("Настройки")) page=3;
                if(Button("Выход")) Application.Quit();
            }
            else
            {
                int record=PlayerPrefs.GetInt("PZS.Record",0);
                if(page==1)
                {
                    foreach(int n in new[]{1,5,10,15,20,25,30})
                        GUILayout.Label((record>=n?"[+] ":"[  ] ")+"Пройти волну "+n);
                    for(int i=0;i<Tasks.Length;i++)
                        GUILayout.Label((ChallengeScore(i)>=Goals[i]?"[+] ":"[  ] ")+Tasks[i]);
                }
                if(page==2)
                {
                    GUILayout.Label("Лучшая волна   "+record);
                    GUILayout.Label("Всего убийств   "+PlayerPrefs.GetInt("PZS.Kills",0));
                    GUILayout.Label("Начато забегов   "+PlayerPrefs.GetInt("PZS.Runs",0));
                }
                if(page==4) ShelterMenu();
                if(page==5) Challenges();
                if(page==6) Encyclopedia();
                if(page==3)
                {
                    settingsScroll=GUILayout.BeginScrollView(settingsScroll,GUILayout.Height(320));
                    if(Button("Ограничение кадров   "+fps)) fps=fps==60?120:fps==120?144:60;
                    if(Button("Вертикальная синхронизация   "+(QualitySettings.vSyncCount==0?"выкл":"вкл")))
                        QualitySettings.vSyncCount=QualitySettings.vSyncCount==0?1:0;
                    if(Button("Экран   "+Screen.width+" × "+Screen.height))
                        Screen.SetResolution(Screen.width==1280?1920:1280,Screen.width==1280?1080:720,Screen.fullScreenMode);
                    if(Button("Полный экран   "+(Screen.fullScreen?"вкл":"выкл"))) Screen.fullScreen=!Screen.fullScreen;
                    GUILayout.Label("Громкость");
                    volume=GUILayout.HorizontalSlider(volume,0,1);
                    AudioListener.volume=volume;
                    GUILayout.Label("Эффекты");
                    effects=GUILayout.HorizontalSlider(effects,0,1);
                    GUILayout.Label("Звуки окружения");
                    ambience=GUILayout.HorizontalSlider(ambience,0,1);
                    AudioService.Instance?.SetMix(effects,ambience);
                    GUILayout.Label("Интенсивность дождя");
                    weather.RainDensity=GUILayout.HorizontalSlider(weather.RainDensity,0,1);
                    weather.FullLighting=GUILayout.Toggle(weather.FullLighting,"Отражения и мерцание");
                    weather.FullParticles=GUILayout.Toggle(weather.FullParticles,"Густые осадки и туман");
                    GUILayout.Label("Тряска камеры");
                    shake=GUILayout.HorizontalSlider(shake,0,1);
                    Toggle("PZS.Digits","Цифры урона");
                    Toggle("PZS.Blood","Кровь");
                    GUILayout.Label("F8  Погода      Esc  Назначение клавиш в игре");
                    GUILayout.EndScrollView();
                }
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
                    page=page>=5 ? 4 : 0;
                }
            }
            GUILayout.EndArea();
            GUI.matrix=prior;
        }

        private static void Toggle(string key,string label)
        {
            bool old=PlayerPrefs.GetInt(key,1)!=0;
            bool next=GUILayout.Toggle(old,label);
            if(old!=next) PlayerPrefs.SetInt(key,next?1:0);
        }

        private static bool Button(string text) => GUILayout.Button(text,GUILayout.Height(39));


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
