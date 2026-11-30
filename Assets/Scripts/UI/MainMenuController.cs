using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARAdventure
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("Panels")]
        public GameObject homePanel;
        public GameObject playModeModal;
        public GameObject worldSelectPanel;
        public GameObject characterSelectPanel;
        public GameObject howToPlayPanel;
        public GameObject settingsPanel;

        [Header("Managers")]
        public WorldSelectionManager worldSelectionManager;
        public CharacterSelectionManager characterSelectionManager;

        [Header("Header & Preview")]
        public TMP_Text currentSelectionSummary;
        public Transform menuBgCamera;
        public Transform menuBgStage;
        public MenuAnimator menuAnimator;

        [Header("Settings Controls")]
        public Slider masterVolumeSlider;
        public Slider musicVolumeSlider;
        public Slider sfxVolumeSlider;
        public Toggle muteToggle;
        public Toggle anyTargetToggle;
        public TMP_Dropdown qualityDropdown;

        private GameObject _bgShowcaseModel;
        private string _bgShowcaseCharId;
        private Vector3 _camBasePos;

        private void Start()
        {
            Time.timeScale = 1f;
            var gm = GameManager.Instance;
            if (AudioManager.HasInstance) AudioManager.Instance.PlayMenuMusic();
            else AudioManager.Instance.PlayMenuMusic();

            if (menuBgCamera != null) _camBasePos = menuBgCamera.position;

            InitSettingsUI();
            if (worldSelectionManager != null) worldSelectionManager.PopulateWorlds();
            if (characterSelectionManager != null) characterSelectionManager.PopulateCharacters();

            ShowHome();
            RefreshHeaderSummary();
        }

        private void Update()
        {
            // Gentle camera drift for cinematic feel
            if (menuBgCamera != null)
            {
                float t = Time.unscaledTime * 0.35f;
                menuBgCamera.position = _camBasePos + new Vector3(Mathf.Sin(t) * 0.25f, Mathf.Cos(t * 0.6f) * 0.08f, 0f);
                menuBgCamera.LookAt(new Vector3(0f, 0.8f, 0f));
            }
            // Character preview rotation handled by MenuAnimator if present;
            // fall back to simple rotation if MenuAnimator is not assigned.
            if (menuAnimator == null && _bgShowcaseModel != null && homePanel != null && homePanel.activeSelf)
            {
                _bgShowcaseModel.transform.Rotate(Vector3.up, 20f * Time.unscaledDeltaTime, Space.World);
            }
        }

        private void HideAllPanels()
        {
            if (homePanel != null) homePanel.SetActive(false);
            if (playModeModal != null) playModeModal.SetActive(false);
            if (worldSelectPanel != null) worldSelectPanel.SetActive(false);
            if (characterSelectPanel != null) characterSelectPanel.SetActive(false);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        public void ShowHome()
        {
            HideAllPanels();
            if (homePanel != null) homePanel.SetActive(true);
            if (menuBgStage != null) menuBgStage.gameObject.SetActive(true);
            RefreshHeaderSummary();
        }

        public void OpenPlayModeModal()
        {
            if (playModeModal != null) playModeModal.SetActive(true);
        }

        public void ClosePlayModeModal()
        {
            if (playModeModal != null) playModeModal.SetActive(false);
        }

        public void LaunchARMode()
        {
            GameManager.Instance.StartGame(GamePlayMode.ARMode);
        }

        public void LaunchDesktopSimulation()
        {
            GameManager.Instance.StartGame(GamePlayMode.DesktopSimulation);
        }

        public void OpenWorldSelect()
        {
            HideAllPanels();
            if (worldSelectPanel != null) worldSelectPanel.SetActive(true);
            if (worldSelectionManager != null) worldSelectionManager.RefreshSelectionVisuals();
        }

        public void OpenCharacterSelect()
        {
            HideAllPanels();
            if (menuBgStage != null) menuBgStage.gameObject.SetActive(false);
            if (characterSelectPanel != null) characterSelectPanel.SetActive(true);
            if (characterSelectionManager != null)
            {
                characterSelectionManager.InspectCharacter(GameManager.Instance.SelectedCharacter);
            }
        }

        public void OpenHowToPlay()
        {
            HideAllPanels();
            if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
        }

        public void OpenSettings()
        {
            HideAllPanels();
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        public void ExitGame()
        {
            GameManager.Instance.QuitGame();
        }

        public void RefreshHeaderSummary()
        {
            var world = GameManager.Instance.SelectedWorld;
            var ch = GameManager.Instance.SelectedCharacter;
            if (currentSelectionSummary != null)
            {
                string wName = world != null ? world.worldName : "None";
                string cName = ch != null ? ch.displayName : "None";
                currentSelectionSummary.text = $"ACTIVE WORLD: <color=#4CE0B3>{wName}</color>   |   CHARACTER: <color=#5BC0FF>{cName}</color>";
            }

            if (menuBgStage != null && ch != null && ch.characterId != _bgShowcaseCharId)
            {
                _bgShowcaseCharId = ch.characterId;
                if (_bgShowcaseModel != null) Destroy(_bgShowcaseModel);
                if (ch.modelPrefab != null)
                {
                    _bgShowcaseModel = Instantiate(ch.modelPrefab, menuBgStage, false);
                    foreach (var cam in _bgShowcaseModel.GetComponentsInChildren<Camera>(true)) Destroy(cam);
                    foreach (var lgt in _bgShowcaseModel.GetComponentsInChildren<Light>(true)) Destroy(lgt);
                    foreach (var al in _bgShowcaseModel.GetComponentsInChildren<AudioListener>(true)) Destroy(al);
                    foreach (var r in _bgShowcaseModel.GetComponentsInChildren<Renderer>(true))
                    {
                        string n = r.gameObject.name.ToLowerInvariant();
                        if (n.Contains("plane_unnamed") || n.Contains("ground_sg") || n == "plane_0")
                            r.enabled = false;
                    }
                    // ── FIX ORIENTATION ──────────────────────────────────
                    // Clear both root and child(0) import rotations
                    _bgShowcaseModel.transform.localRotation = Quaternion.identity;
                    if (_bgShowcaseModel.transform.childCount > 0)
                        _bgShowcaseModel.transform.GetChild(0).localRotation = Quaternion.identity;

                    _bgShowcaseModel.transform.localScale = Vector3.one * (ch.modelScale * 7.5f);
                    _bgShowcaseModel.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                    var anim = _bgShowcaseModel.GetComponentInChildren<Animator>();
                    if (anim == null) anim = _bgShowcaseModel.AddComponent<Animator>();
                    if (ch.animatorController != null) anim.runtimeAnimatorController = ch.animatorController;

                    // Add procedural audio for the character preview
                    var audio = _bgShowcaseModel.GetComponent<CharacterProceduralAudio>() ??
                                _bgShowcaseModel.AddComponent<CharacterProceduralAudio>();
                    audio.characterId = ch.characterId;
                    audio.volume = 0.5f;
                    audio.spatialBlend = 0f;  // 2D - always audible in menu

                    // Tell the MenuAnimator about the new preview
                    if (menuAnimator != null)
                        menuAnimator.SetCharacterPreview(_bgShowcaseModel.transform);
                }
            }
        }

        private void InitSettingsUI()
        {
            var gm = GameManager.Instance;
            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.value = gm.MasterVolume;
                masterVolumeSlider.onValueChanged.AddListener(_ => OnVolumeChanged());
            }
            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.value = gm.MusicVolume;
                musicVolumeSlider.onValueChanged.AddListener(_ => OnVolumeChanged());
            }
            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.value = gm.SfxVolume;
                sfxVolumeSlider.onValueChanged.AddListener(_ => OnVolumeChanged());
            }
            if (muteToggle != null)
            {
                muteToggle.isOn = gm.IsMuted;
                muteToggle.onValueChanged.AddListener(v => gm.SetMuted(v));
            }
            if (anyTargetToggle != null)
            {
                anyTargetToggle.isOn = gm.AllowAnyVuforiaTarget;
                anyTargetToggle.onValueChanged.AddListener(v => gm.SetAllowAnyVuforiaTarget(v));
            }
            if (qualityDropdown != null)
            {
                qualityDropdown.ClearOptions();
                qualityDropdown.AddOptions(new System.Collections.Generic.List<string>(QualitySettings.names));
                qualityDropdown.value = gm.QualityLevel;
                qualityDropdown.onValueChanged.AddListener(v => gm.SetQuality(v));
            }
        }

        private void OnVolumeChanged()
        {
            float m = masterVolumeSlider != null ? masterVolumeSlider.value : 0.85f;
            float mu = musicVolumeSlider != null ? musicVolumeSlider.value : 0.45f;
            float s = sfxVolumeSlider != null ? sfxVolumeSlider.value : 0.85f;
            GameManager.Instance.SetVolumes(m, mu, s);
        }
    }
}
