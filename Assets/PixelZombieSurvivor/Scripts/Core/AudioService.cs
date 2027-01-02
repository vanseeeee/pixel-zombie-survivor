using UnityEngine;

namespace PixelZombieSurvivor.Core
{
    /// <summary>
    /// Minimal procedural sound effects. Clips are synthesized at runtime so the demo
    /// stays asset-free: no audio files, no AudioMixer, just short PCM bursts.
    /// The service installs itself after the scene loads, so nothing has to be wired
    /// inside the arena scene.
    /// </summary>
    [DefaultExecutionOrder(-650)]
    public sealed class AudioService : SingletonBehaviour<AudioService>
    {
        private const int SampleRate = 44100;

        [Range(0f, 1f)] [SerializeField] private float masterVolume = 0.55f;

        private AudioSource source, environment;
        private int currentSector=-1;
        private AudioClip staticClip, clickClip;
        public void Radio(bool reply)
        {
            Play(staticClip,1,.28f);
            Play(clickClip,reply?.82f:1,.3f);
        }
        private readonly AudioClip[] beds=new AudioClip[6];

        public void SetMix(float effects,float ambience)
        {
            source.volume=Mathf.Clamp01(effects);
            environment.volume=.44f*Mathf.Clamp01(ambience);
        }

        public void EnterSector(int index)
        {
            if(index==currentSector) return;
            currentSector=index;
            if(!beds[index]) beds[index]=MakeAmbience(index);
            environment.clip=beds[index];
            environment.Play();
        }

        private static AudioClip MakeAmbience(int index)
        {
            const int rate=16000;
            const int length=rate*6;
            var samples=new float[length];
            var random=new System.Random(100+index);
            float low=0, rumble=0, crackle=0;
            for(int i=0;i<length;i++)
            {
                float t=i/(float)rate;
                float white=(float)random.NextDouble()*2-1;
                low+=.12f*(white-low);
                rumble+=.011f*(white-rumble);
                crackle=random.NextDouble()<.0014 ? 1f : crackle*.955f;
                float arc=Mathf.PI*2*t;
                float sound;
                switch(index)
                {
                    case 0: sound=white*.095f+low*.18f+crackle*.26f*white; break; // rain
                    case 1: sound=rumble*1.1f+crackle*white*.68f; break; // fire
                    case 2: sound=rumble*.43f+.055f*Mathf.Sin(arc*50)+
                        (t%2<.14f ? .042f*Mathf.Sin(arc*720):0); break; // monitor
                    case 3: sound=(low*.39f+rumble*.71f)*(.66f+.33f*Mathf.Sin(arc/3)); break;
                    case 4: sound=.056f*Mathf.Sin(arc*60)+.035f*Mathf.Sin(arc*120)+
                        crackle*(white-low)*.34f; break;
                    default:
                        float beat=t%1.5f;
                        sound=(.38f*Mathf.Exp(-11*beat)+.2f*Mathf.Exp(-16*Mathf.Abs(beat-.29f)))*
                            Mathf.Sin(arc*48)+rumble*.46f;
                        break;
                }
                samples[i]=Mathf.Clamp(sound,-1,1)*Mathf.Clamp01(Mathf.Min(i,length-1-i)/160f);
            }
            var clip=AudioClip.Create("Ambience "+index,length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        protected override void OnDestroy()
        {
            if(source) source.Stop();
            if(environment) environment.Stop();
            foreach(var clip in beds) if(clip) Destroy(clip);
            foreach(var clip in calls) if(clip) Destroy(clip);
            foreach(var clip in new[]{shotClip,coinClip,hurtClip,dashClip,waveClip,staticClip,clickClip})
                if(clip) Destroy(clip);
            base.OnDestroy();
        }
        private AudioClip shotClip;
        private AudioClip coinClip;
        private AudioClip hurtClip;
        private AudioClip dashClip;
        private AudioClip waveClip;
        private readonly AudioClip[] calls=new AudioClip[9];

        internal static void Install()
        {
            if (Instance != null)
            {
                return;
            }

            GameObject host = new GameObject("Audio Service");
            host.AddComponent<AudioService>();
        }

        protected override void Awake()
        {
            base.Awake();

            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            environment=gameObject.AddComponent<AudioSource>();
            environment.loop=true;
            environment.playOnAwake=false;
            environment.spatialBlend=0;
            SetMix(PlayerPrefs.GetFloat("PZS.SFX",1),PlayerPrefs.GetFloat("PZS.Ambience",.65f));
            EnterSector(0);

            for(int i=0;i<calls.Length;i++)
                calls[i]=NoiseBurst("hostile_"+i,.16f+i*.02f,16-i,.4f,68+i*22);
            staticClip=NoiseBurst("radio_static",.19f,14,.62f,370);
            clickClip=Tone("radio_beep",.095f,1110,950,19,.32f);
            shotClip = NoiseBurst("sfx_shot", 0.085f, 42f, 0.85f, 130f);
            coinClip = Tone("sfx_coin", 0.10f, 1180f, 1560f, 26f, 0.5f);
            hurtClip = Tone("sfx_hurt", 0.16f, 180f, 90f, 16f, 0.8f);
            dashClip = NoiseBurst("sfx_dash", 0.16f, 18f, 0.45f, 60f);
            waveClip = Tone("sfx_wave", 0.32f, 520f, 780f, 5f, 0.4f);
        }

        public void PlayHostile(int row) => Play(calls[Mathf.Clamp(row,0,8)],1,.42f);

        public void PlayShot(float pitch = 1f,bool suppressed=false)
        {
            Play(shotClip, Mathf.Clamp(pitch, 0.6f, 1.6f), suppressed ? .32f:1f);
        }

        public void PlayCoin()
        {
            Play(coinClip, Random.Range(0.96f, 1.08f), 0.45f);
        }

        public void PlayHurt()
        {
            Play(hurtClip, Random.Range(0.94f, 1.06f), 0.8f);
        }

        public void PlayDash()
        {
            Play(dashClip, Random.Range(0.95f, 1.05f), 0.5f);
        }

        public void PlayWaveStart()
        {
            Play(waveClip, 1f, 0.5f);
        }

        private void Play(AudioClip clip, float pitch, float volume)
        {
            if (clip == null || source == null)
            {
                return;
            }

            source.pitch = pitch;
            source.PlayOneShot(clip, masterVolume * volume);
        }

        /// <summary>White noise with an exponential decay, used for shots and whooshes.</summary>
        private static AudioClip NoiseBurst(string name, float duration, float decay, float amplitude, float bodyHz)
        {
            return Build(name, duration, (time, _) =>
            {
                float envelope = Mathf.Exp(-time * decay);
                float noise = Random.Range(-1f, 1f);
                float body = Mathf.Sin(2f * Mathf.PI * bodyHz * time);
                return (noise * 0.7f + body * 0.3f) * envelope * amplitude;
            });
        }

        /// <summary>Short two-frequency tone with a linear pitch sweep.</summary>
        private static AudioClip Tone(
            string name,
            float duration,
            float startHz,
            float endHz,
            float decay,
            float amplitude)
        {
            return Build(name, duration, (time, progress) =>
            {
                float hz = Mathf.Lerp(startHz, endHz, progress);
                float envelope = Mathf.Exp(-time * decay);
                return Mathf.Sin(2f * Mathf.PI * hz * time) * envelope * amplitude;
            });
        }

        private static AudioClip Build(string name, float duration, System.Func<float, float, float> sample)
        {
            int sampleCount = Mathf.Max(16, Mathf.CeilToInt(duration * SampleRate));
            float[] data = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float time = i / (float)SampleRate;
                data[i] = Mathf.Clamp(sample(time, i / (float)sampleCount), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
