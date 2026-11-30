using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ARAdventure
{
    public enum GamePlayMode
    {
        ARMode,
        DesktopSimulation
    }

    public class GameManager : MonoBehaviour
    {
        private static GameManager _instance;
        public static GameManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<GameManager>();
                    if (_instance == null)
                    {
                        var go = new GameObject("GameManager");
                        _instance = go.AddComponent<GameManager>();
                    }
                }
                return _instance;
            }
        }

        private const string PrefSelectedWorld = "ARAdv_SelectedWorld";
        private const string PrefSelectedCharacter = "ARAdv_SelectedCharacter";
        private const string PrefPlayMode = "ARAdv_PlayMode";
        private const string PrefMasterVol = "ARAdv_MasterVol";
        private const string PrefMusicVol = "ARAdv_MusicVol";
        private const string PrefSfxVol = "ARAdv_SfxVol";
        private const string PrefMuted = "ARAdv_Muted";
        private const string PrefQuality = "ARAdv_Quality";
        private const string PrefAnyTarget = "ARAdv_AnyTarget";

        [Header("Database")]
        public GameDatabase database;

        public WorldData SelectedWorld { get; private set; }
        public CharacterData SelectedCharacter { get; private set; }
        public GamePlayMode CurrentPlayMode { get; private set; } = GamePlayMode.DesktopSimulation;
        public bool AllowAnyVuforiaTarget { get; private set; } = true;
        public bool IsPaused { get; private set; }

        public float MasterVolume { get; private set; } = 0.85f;
        public float MusicVolume { get; private set; } = 0.45f;
        public float SfxVolume { get; private set; } = 0.85f;
        public bool IsMuted { get; private set; }
        public int QualityLevel { get; private set; } = 2;

        public event Action<WorldData> OnWorldChanged;
        public event Action<CharacterData> OnCharacterChanged;
        public event Action<bool> OnPauseChanged;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            if (database == null)
            {
                database = Resources.Load<GameDatabase>("GameDatabase");
            }

            LoadPreferences();
        }

        private void LoadPreferences()
        {
            MasterVolume = PlayerPrefs.GetFloat(PrefMasterVol, 0.85f);
            MusicVolume = PlayerPrefs.GetFloat(PrefMusicVol, 0.45f);
            SfxVolume = PlayerPrefs.GetFloat(PrefSfxVol, 0.85f);
            IsMuted = PlayerPrefs.GetInt(PrefMuted, 0) == 1;
            QualityLevel = PlayerPrefs.GetInt(PrefQuality, QualitySettings.GetQualityLevel());
            AllowAnyVuforiaTarget = PlayerPrefs.GetInt(PrefAnyTarget, 1) == 1;

            int modeInt = PlayerPrefs.GetInt(PrefPlayMode, (int)GamePlayMode.DesktopSimulation);
            CurrentPlayMode = (GamePlayMode)Mathf.Clamp(modeInt, 0, 1);

            if (database != null)
            {
                string worldId = PlayerPrefs.GetString(PrefSelectedWorld, "");
                string charId = PlayerPrefs.GetString(PrefSelectedCharacter, "");
                SelectedWorld = database.GetWorld(worldId);
                SelectedCharacter = database.GetCharacter(charId);
            }

            ApplyAudioAndQuality();
        }

        public void SelectWorld(WorldData world)
        {
            if (world == null) return;
            SelectedWorld = world;
            PlayerPrefs.SetString(PrefSelectedWorld, world.worldId);
            PlayerPrefs.Save();
            OnWorldChanged?.Invoke(world);
        }

        public void SelectCharacter(CharacterData character)
        {
            if (character == null) return;
            SelectedCharacter = character;
            PlayerPrefs.SetString(PrefSelectedCharacter, character.characterId);
            PlayerPrefs.Save();
            OnCharacterChanged?.Invoke(character);
        }

        public void SetPlayMode(GamePlayMode mode)
        {
            CurrentPlayMode = mode;
            PlayerPrefs.SetInt(PrefPlayMode, (int)mode);
            PlayerPrefs.Save();
        }

        public void SetAllowAnyVuforiaTarget(bool allowAny)
        {
            AllowAnyVuforiaTarget = allowAny;
            PlayerPrefs.SetInt(PrefAnyTarget, allowAny ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void SetVolumes(float master, float music, float sfx)
        {
            MasterVolume = Mathf.Clamp01(master);
            MusicVolume = Mathf.Clamp01(music);
            SfxVolume = Mathf.Clamp01(sfx);
            PlayerPrefs.SetFloat(PrefMasterVol, MasterVolume);
            PlayerPrefs.SetFloat(PrefMusicVol, MusicVolume);
            PlayerPrefs.SetFloat(PrefSfxVol, SfxVolume);
            PlayerPrefs.Save();
            ApplyAudioAndQuality();
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            ARCharacter.IsSoundMuted = muted;
            PlayerPrefs.SetInt(PrefMuted, muted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyAudioAndQuality();
        }

        public void SetQuality(int level)
        {
            int max = Mathf.Max(0, QualitySettings.names.Length - 1);
            QualityLevel = Mathf.Clamp(level, 0, max);
            PlayerPrefs.SetInt(PrefQuality, QualityLevel);
            PlayerPrefs.Save();
            QualitySettings.SetQualityLevel(QualityLevel, true);
        }

        private void ApplyAudioAndQuality()
        {
            AudioListener.volume = IsMuted ? 0f : MasterVolume;
            ARCharacter.IsSoundMuted = IsMuted;
            if (AudioManager.HasInstance)
            {
                AudioManager.Instance.RefreshVolumes();
            }
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            OnPauseChanged?.Invoke(paused);
        }

        public void StartGame(GamePlayMode mode)
        {
            SetPlayMode(mode);
            SetPaused(false);
            SceneLoader.LoadScene("ARAdventurePlay");
        }

        public void RestartGameplay()
        {
            SetPaused(false);
            SceneLoader.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void ReturnToMainMenu()
        {
            SetPaused(false);
            SceneLoader.LoadScene("MainMenu");
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
