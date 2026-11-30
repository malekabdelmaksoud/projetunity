using System.Collections;
using UnityEngine;

namespace ARAdventure
{
    public class AudioManager : MonoBehaviour
    {
        private static AudioManager _instance;
        public static bool HasInstance => _instance != null;
        public static AudioManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<AudioManager>();
                    if (_instance == null)
                    {
                        var go = new GameObject("AudioManager");
                        _instance = go.AddComponent<AudioManager>();
                    }
                }
                return _instance;
            }
        }

        private AudioSource _musicSource;
        private AudioSource _sfxSource;
        private AudioSource _ambientSource;

        private AudioClip _uiClickClip;
        private AudioClip _uiHoverClip;
        private AudioClip _jumpClip;
        private AudioClip _pickupClip;
        private AudioClip _hazardClip;
        private AudioClip _checkpointClip;
        private AudioClip _victoryClip;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            _musicSource = CreateSource("MusicSource", true);
            _ambientSource = CreateSource("AmbientSource", true);
            _sfxSource = CreateSource("SfxSource", false);

            BuildProceduralClips();
            RefreshVolumes();
        }

        private AudioSource CreateSource(string sourceName, bool loop)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            var src = child.AddComponent<AudioSource>();
            src.loop = loop;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            return src;
        }

        private void BuildProceduralClips()
        {
            _uiClickClip = CreateToneClip("UI_Click", 680f, 880f, 0.07f, 0.35f);
            _uiHoverClip = CreateToneClip("UI_Hover", 520f, 560f, 0.04f, 0.16f);
            _jumpClip = CreateToneClip("SFX_Jump", 260f, 540f, 0.16f, 0.4f);
            _pickupClip = CreateChordClip("SFX_Pickup", new[] { 587.33f, 880f, 1174.66f }, 0.25f, 0.4f);
            _hazardClip = CreateToneClip("SFX_Hazard", 210f, 95f, 0.25f, 0.45f);
            _checkpointClip = CreateChordClip("SFX_Checkpoint", new[] { 523.25f, 659.25f, 783.99f }, 0.22f, 0.4f);
            _victoryClip = CreateChordClip("SFX_Victory", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.55f, 0.45f);
        }

        public void RefreshVolumes()
        {
            float musicVol = GameManager.Instance.MusicVolume;
            float sfxVol = GameManager.Instance.SfxVolume;
            if (_musicSource != null) _musicSource.volume = musicVol;
            if (_ambientSource != null) _ambientSource.volume = musicVol * 0.65f;
            if (_sfxSource != null) _sfxSource.volume = sfxVol;
        }

        public void PlayMenuMusic()
        {
            var clip = CreateAmbientLoop("MenuTheme", new[] { 220f, 277.18f, 329.63f, 440f }, 4.0f, 0.22f);
            PlayMusicClip(clip);
        }

        public void PlayWorldMusic(WorldType worldType)
        {
            float[] notes;
            switch (worldType)
            {
                case WorldType.Underwater:
                    notes = new[] { 196f, 246.94f, 293.66f, 392f };
                    break;
                case WorldType.Swamp:
                    notes = new[] { 164.81f, 196f, 246.94f, 329.63f };
                    break;
                case WorldType.Volcano:
                    notes = new[] { 146.83f, 174.61f, 220f, 293.66f };
                    break;
                case WorldType.Racing:
                    notes = new[] { 261.63f, 329.63f, 392f, 523.25f };
                    break;
                case WorldType.Cemetery:
                    notes = new[] { 130.81f, 155.56f, 196f, 233.08f };
                    break;
                default:
                    notes = new[] { 220f, 261.63f, 329.63f, 440f };
                    break;
            }
            var clip = CreateAmbientLoop($"WorldTheme_{worldType}", notes, 4.0f, 0.18f);
            PlayMusicClip(clip);
        }

        private void PlayMusicClip(AudioClip clip)
        {
            if (_musicSource == null || clip == null) return;
            if (_musicSource.clip != null && _musicSource.clip.name == clip.name && _musicSource.isPlaying)
                return;
            _musicSource.clip = clip;
            _musicSource.Play();
        }

        public void PlayUIClick() => PlaySfx(_uiClickClip);
        public void PlayUIHover() => PlaySfx(_uiHoverClip);
        public void PlayJump() => PlaySfx(_jumpClip);
        public void PlayPickup() => PlaySfx(_pickupClip);
        public void PlayHazard() => PlaySfx(_hazardClip);
        public void PlayCheckpoint() => PlaySfx(_checkpointClip);
        public void PlayVictory() => PlaySfx(_victoryClip);

        public void PlayClip(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null || _sfxSource == null) return;
            _sfxSource.PlayOneShot(clip, volumeScale);
        }

        private void PlaySfx(AudioClip clip)
        {
            if (clip == null || _sfxSource == null) return;
            _sfxSource.PlayOneShot(clip);
        }

        private static AudioClip CreateToneClip(string clipName, float startFreq, float endFreq, float duration, float amplitude)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                float env = Mathf.Sin(t * Mathf.PI);
                phase += (2f * Mathf.PI * freq) / sampleRate;
                data[i] = Mathf.Sin(phase) * env * amplitude;
            }
            var clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChordClip(string clipName, float[] freqs, float duration, float amplitude)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = Mathf.Pow(1f - t, 1.4f) * Mathf.Min(1f, t * 25f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    float noteOffset = (float)f / freqs.Length * 0.35f;
                    if (t >= noteOffset)
                    {
                        sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * (t - noteOffset));
                    }
                }
                data[i] = (sum / freqs.Length) * env * amplitude;
            }
            var clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateAmbientLoop(string clipName, float[] notes, float duration, float amplitude)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float norm = (float)i / samples;
                float pad = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float mod = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (0.25f + n * 0.125f) * t);
                    pad += Mathf.Sin(2f * Mathf.PI * notes[n] * t) * mod;
                }
                // Seamless loop cross-envelope
                float loopEnv = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * norm);
                data[i] = (pad / notes.Length) * amplitude * loopEnv;
            }
            var clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
