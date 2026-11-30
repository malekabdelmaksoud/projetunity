using System.Collections;
using UnityEngine;

namespace ARAdventure
{
    /// <summary>
    /// Generates procedural character-specific audio and attaches it as a looping AudioSource.
    /// Attach to any character root with an ARCharacter component.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class CharacterProceduralAudio : MonoBehaviour
    {
        [Header("Character Identity")]
        public string characterId = "";

        [Header("Audio Settings")]
        [Range(0f, 1f)] public float volume = 0.75f;
        public float spatialBlend = 0.6f;   // 0 = 2D (always audible), 1 = fully 3D
        public float minDistance = 0.3f;
        public float maxDistance = 10f;
        public float autoPlayInterval = 3.5f;

        private AudioSource _src;
        private AudioClip _loopClip;
        private AudioClip _appearClip;
        private float _nextAutoPlay;
        private bool _appeared;

        private void Awake()
        {
            _src = GetComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.loop = false;
            _src.spatialBlend = spatialBlend;
            _src.minDistance = minDistance;
            _src.maxDistance = maxDistance;
            _src.volume = volume;
            _src.rolloffMode = AudioRolloffMode.Logarithmic;

            // Auto-detect characterId from ARCharacter if not set
            if (string.IsNullOrEmpty(characterId))
            {
                var ar = GetComponent<ARCharacter>();
                if (ar != null) characterId = ar.characterName;
            }

            BuildClips();
        }

        private void OnEnable()
        {
            if (!_appeared)
            {
                _appeared = true;
                if (_appearClip != null)
                    _src.PlayOneShot(_appearClip, volume);
                _nextAutoPlay = Time.time + autoPlayInterval;
            }
        }

        private void Update()
        {
            if (ARCharacter.IsSoundMuted) { if (_src.isPlaying) _src.Stop(); return; }
            if (!_src.isPlaying && Time.time >= _nextAutoPlay)
            {
                if (_loopClip != null) _src.PlayOneShot(_loopClip, volume);
                _nextAutoPlay = Time.time + autoPlayInterval;
            }
        }

        // ── Procedural sound generation ──────────────────────────────────────

        private void BuildClips()
        {
            switch (characterId)
            {
                case "BlueWhale":
                    _appearClip = WhaleAppear();
                    _loopClip   = WhaleSong();
                    break;
                case "Crocodile":
                    _appearClip = CrocodileHiss();
                    _loopClip   = CrocodileGrowl();
                    break;
                case "Crow":
                    _appearClip = CrowCaw();
                    _loopClip   = CrowCaw();
                    break;
                case "Dragon":
                    _appearClip = DragonRoar();
                    _loopClip   = DragonBreath();
                    break;
                case "PhoenixBird":
                    _appearClip = PhoenixCry();
                    _loopClip   = PhoenixWings();
                    break;
                case "ToonCat":
                    _appearClip = CatMeow();
                    _loopClip   = CatPurr();
                    break;
                case "Wolf":
                    _appearClip = WolfHowl();
                    _loopClip   = WolfGrowl();
                    break;
                case "Zombie":
                    _appearClip = ZombieGroan();
                    _loopClip   = ZombieGroan();
                    break;
                case "TRex":
                    _appearClip = TRexRoar();
                    _loopClip   = TRexRoar();
                    break;
                case "CartoonCar":
                    _appearClip = CarRevShort();
                    _loopClip   = CarIdleLoop();
                    break;
                case "SportCar":
                    _appearClip = SportCarRev();
                    _loopClip   = SportCarIdle();
                    break;
                case "HoverCar":
                    _appearClip = HoverCarStart();
                    _loopClip   = HoverCarLoop();
                    break;
                default:
                    _appearClip = GenericPop();
                    _loopClip   = null;
                    break;
            }
        }

        // ─── Utilities ────────────────────────────────────────────────────────

        private static int SR = 22050;

        private static AudioClip MakeClip(string name, float[] data, int sr = 0)
        {
            if (sr == 0) sr = SR;
            var c = AudioClip.Create(name, data.Length, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static float Env(float t, float atk, float dec, float sus, float rel, float total)
        {
            float norm = t / total;
            if (t < atk) return t / atk;
            if (t < atk + dec) return Mathf.Lerp(1f, sus, (t - atk) / dec);
            if (t < total - rel) return sus;
            return sus * (1f - (t - (total - rel)) / rel);
        }

        private static float Sine(float freq, float t) => Mathf.Sin(2f * Mathf.PI * freq * t);

        private static float Noise() => Random.value * 2f - 1f;

        // ─── BlueWhale ────────────────────────────────────────────────────────

        private static AudioClip WhaleAppear()
        {
            float dur = 2.0f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float freq = Mathf.Lerp(55f, 38f, t / dur);
                float env = Env(t, 0.3f, 0.5f, 0.6f, 0.8f, dur);
                d[i] = (Sine(freq, t) * 0.6f + Sine(freq * 1.5f, t) * 0.2f + Noise() * 0.03f) * env * 0.4f;
            }
            return MakeClip("Whale_Appear", d);
        }

        private static AudioClip WhaleSong()
        {
            float dur = 3.5f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float sweep = 48f + 20f * Mathf.Sin(2f * Mathf.PI * 0.28f * t);
                float env = Env(t, 0.4f, 0.5f, 0.7f, 1.0f, dur);
                d[i] = Sine(sweep, t) * env * 0.35f;
            }
            return MakeClip("Whale_Song", d);
        }

        // ─── Crocodile ────────────────────────────────────────────────────────

        private static AudioClip CrocodileHiss()
        {
            float dur = 1.2f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float env = Env(t, 0.05f, 0.1f, 0.5f, 0.3f, dur);
                d[i] = (Noise() * 0.5f + Sine(220f, t) * 0.1f) * env * 0.6f;
            }
            return MakeClip("Croc_Hiss", d);
        }

        private static AudioClip CrocodileGrowl()
        {
            float dur = 1.8f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float freq = 90f + 15f * Mathf.Sin(2f * Mathf.PI * 8f * t);
                float env = Env(t, 0.1f, 0.2f, 0.6f, 0.5f, dur);
                float osc = Sine(freq, t) + Sine(freq * 2f, t) * 0.3f + Noise() * 0.15f;
                d[i] = Mathf.Clamp(osc * env * 0.5f, -1f, 1f);
            }
            return MakeClip("Croc_Growl", d);
        }

        // ─── Crow ─────────────────────────────────────────────────────────────

        private static AudioClip CrowCaw()
        {
            float dur = 0.8f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float freq = t < 0.1f ? Mathf.Lerp(600f, 950f, t / 0.1f)
                           : t < 0.5f ? 950f - (t - 0.1f) / 0.4f * 200f
                           : 750f;
                float env = Env(t, 0.05f, 0.1f, 0.55f, 0.2f, dur);
                float harsh = Mathf.Sign(Sine(freq, t)) * 0.4f + Sine(freq, t) * 0.6f;
                d[i] = (harsh + Noise() * 0.1f) * env * 0.55f;
            }
            return MakeClip("Crow_Caw", d);
        }

        // ─── Dragon ───────────────────────────────────────────────────────────

        private static AudioClip DragonRoar()
        {
            float dur = 2.5f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float freq = t < 0.5f ? Mathf.Lerp(80f, 150f, t / 0.5f)
                           : Mathf.Lerp(150f, 60f, (t - 0.5f) / 2.0f);
                float env = Env(t, 0.1f, 0.3f, 0.7f, 0.9f, dur);
                float wave = Sine(freq, t) + Sine(freq * 2.1f, t) * 0.4f +
                             Sine(freq * 3.2f, t) * 0.2f + Noise() * 0.3f;
                d[i] = Mathf.Clamp(wave * env * 0.6f, -1f, 1f);
            }
            return MakeClip("Dragon_Roar", d);
        }

        private static AudioClip DragonBreath()
        {
            float dur = 2.0f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float env = Env(t, 0.1f, 0.1f, 0.6f, 0.5f, dur);
                float crackle = Noise() * 0.5f + Sine(80f + Noise() * 40f, t) * 0.3f;
                d[i] = Mathf.Clamp(crackle * env * 0.5f, -1f, 1f);
            }
            return MakeClip("Dragon_Breath", d);
        }

        // ─── PhoenixBird ──────────────────────────────────────────────────────

        private static AudioClip PhoenixCry()
        {
            float dur = 1.5f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float freq = 600f + 400f * Mathf.Sin(2f * Mathf.PI * 2.5f * t);
                float env = Env(t, 0.05f, 0.15f, 0.6f, 0.4f, dur);
                d[i] = (Sine(freq, t) * 0.5f + Sine(freq * 1.5f, t) * 0.3f) * env * 0.6f;
            }
            return MakeClip("Phoenix_Cry", d);
        }

        private static AudioClip PhoenixWings()
        {
            float dur = 1.0f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float flap = Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 3f * t));
                float env = Env(t, 0.05f, 0.05f, 0.7f, 0.2f, dur);
                d[i] = (Noise() * flap * 0.4f + Sine(380f, t) * flap * 0.15f) * env * 0.5f;
            }
            return MakeClip("Phoenix_Wings", d);
        }

        // ─── ToonCat ──────────────────────────────────────────────────────────

        private static AudioClip CatMeow()
        {
            float dur = 0.9f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float freq = t < 0.3f ? Mathf.Lerp(500f, 800f, t / 0.3f)
                           : Mathf.Lerp(800f, 400f, (t - 0.3f) / 0.6f);
                float env = Env(t, 0.05f, 0.1f, 0.65f, 0.25f, dur);
                float vib = 1f + 0.08f * Mathf.Sin(2f * Mathf.PI * 7f * t);
                d[i] = Sine(freq * vib, t) * env * 0.55f;
            }
            return MakeClip("Cat_Meow", d);
        }

        private static AudioClip CatPurr()
        {
            float dur = 2.0f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float mod = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 25f * t);
                float env = Env(t, 0.3f, 0.1f, 0.8f, 0.4f, dur);
                d[i] = (Noise() * 0.3f + Sine(130f, t) * 0.3f) * mod * env * 0.3f;
            }
            return MakeClip("Cat_Purr", d);
        }

        // ─── Wolf ─────────────────────────────────────────────────────────────

        private static AudioClip WolfHowl()
        {
            float dur = 2.5f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float freq = t < 1.0f ? Mathf.Lerp(220f, 440f, t / 1.0f)
                           : t < 2.0f ? 440f
                           : Mathf.Lerp(440f, 320f, (t - 2.0f) / 0.5f);
                float env = Env(t, 0.2f, 0.1f, 0.75f, 0.5f, dur);
                float vib = 1f + 0.05f * Mathf.Sin(2f * Mathf.PI * 6f * t);
                d[i] = (Sine(freq * vib, t) * 0.6f + Sine(freq * 2f * vib, t) * 0.15f) * env * 0.6f;
            }
            return MakeClip("Wolf_Howl", d);
        }

        private static AudioClip WolfGrowl()
        {
            float dur = 1.5f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float freq = 110f + 20f * Mathf.Sin(2f * Mathf.PI * 10f * t);
                float env = Env(t, 0.05f, 0.15f, 0.6f, 0.4f, dur);
                d[i] = Mathf.Clamp((Sine(freq, t) + Noise() * 0.2f) * env * 0.55f, -1f, 1f);
            }
            return MakeClip("Wolf_Growl", d);
        }

        // ─── Zombie ───────────────────────────────────────────────────────────

        private static AudioClip ZombieGroan()
        {
            float dur = 2.0f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float freq = 100f + 30f * Mathf.Sin(2f * Mathf.PI * 1.5f * t);
                float env = Env(t, 0.2f, 0.2f, 0.6f, 0.5f, dur);
                float wave = Sine(freq, t) * 0.4f + Sine(freq * 1.8f, t) * 0.2f + Noise() * 0.2f;
                d[i] = Mathf.Clamp(wave * env * 0.5f, -1f, 1f);
            }
            return MakeClip("Zombie_Groan", d);
        }

        // ─── TRex ─────────────────────────────────────────────────────────────

        private static AudioClip TRexRoar()
        {
            float dur = 2.8f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float freq = t < 0.6f ? Mathf.Lerp(60f, 120f, t / 0.6f)
                           : Mathf.Lerp(120f, 45f, (t - 0.6f) / 2.2f);
                float env = Env(t, 0.08f, 0.3f, 0.7f, 0.9f, dur);
                float wave = Sine(freq, t) * 0.6f + Sine(freq * 1.5f, t) * 0.35f +
                             Sine(freq * 3f, t) * 0.15f + Noise() * 0.35f;
                d[i] = Mathf.Clamp(wave * env * 0.65f, -1f, 1f);
            }
            return MakeClip("TRex_Roar", d);
        }

        // ─── Vehicles ─────────────────────────────────────────────────────────

        private static AudioClip CarRevShort()
        {
            float dur = 1.2f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float rpm = t < 0.6f ? Mathf.Lerp(60f, 220f, t / 0.6f)
                          : Mathf.Lerp(220f, 100f, (t - 0.6f) / 0.6f);
                float env = Env(t, 0.05f, 0.1f, 0.7f, 0.3f, dur);
                float pulse = Sine(rpm, t) + Sine(rpm * 2f, t) * 0.4f + Noise() * 0.3f;
                d[i] = Mathf.Clamp(pulse * env * 0.55f, -1f, 1f);
            }
            return MakeClip("Car_Rev", d);
        }

        private static AudioClip CarIdleLoop()
        {
            float dur = 1.5f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float rpm = 70f + 5f * Mathf.Sin(2f * Mathf.PI * 2f * t);
                float cycle = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * rpm * t);
                d[i] = Mathf.Clamp((cycle * 0.5f + Noise() * 0.15f) * 0.4f, -1f, 1f);
            }
            return MakeClip("Car_Idle", d);
        }

        private static AudioClip SportCarRev()
        {
            float dur = 1.5f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float rpm = t < 0.7f ? Mathf.Lerp(100f, 380f, t / 0.7f)
                          : Mathf.Lerp(380f, 140f, (t - 0.7f) / 0.8f);
                float env = Env(t, 0.03f, 0.1f, 0.75f, 0.35f, dur);
                float wave = Sine(rpm, t) * 0.5f + Sine(rpm * 2f, t) * 0.3f +
                             Sine(rpm * 3f, t) * 0.1f + Noise() * 0.25f;
                d[i] = Mathf.Clamp(wave * env * 0.6f, -1f, 1f);
            }
            return MakeClip("SportCar_Rev", d);
        }

        private static AudioClip SportCarIdle()
        {
            float dur = 1.5f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float rpm = 95f + 8f * Mathf.Sin(2f * Mathf.PI * 3f * t);
                float wave = Sine(rpm, t) * 0.4f + Sine(rpm * 2f, t) * 0.25f + Noise() * 0.18f;
                d[i] = Mathf.Clamp(wave * 0.45f, -1f, 1f);
            }
            return MakeClip("SportCar_Idle", d);
        }

        private static AudioClip HoverCarStart()
        {
            float dur = 1.8f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float freq = Mathf.Lerp(180f, 420f, t / dur);
                float env = Env(t, 0.3f, 0.2f, 0.75f, 0.5f, dur);
                float whine = Sine(freq, t) * 0.6f + Sine(freq * 1.5f, t) * 0.2f + Noise() * 0.1f;
                d[i] = Mathf.Clamp(whine * env * 0.5f, -1f, 1f);
            }
            return MakeClip("HoverCar_Start", d);
        }

        private static AudioClip HoverCarLoop()
        {
            float dur = 2.0f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float freq = 390f + 20f * Mathf.Sin(2f * Mathf.PI * 1.3f * t);
                float throb = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 8f * t);
                d[i] = Mathf.Clamp((Sine(freq, t) * 0.5f + Noise() * 0.1f) * throb * 0.4f, -1f, 1f);
            }
            return MakeClip("HoverCar_Hum", d);
        }

        // ─── Generic ──────────────────────────────────────────────────────────

        private static AudioClip GenericPop()
        {
            float dur = 0.3f; int n = Mathf.RoundToInt(SR * dur);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float env = Mathf.Exp(-t * 15f);
                d[i] = (Sine(380f, t) + Noise() * 0.2f) * env * 0.5f;
            }
            return MakeClip("Generic_Pop", d);
        }
    }
}
