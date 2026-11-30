using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARAdventure
{
    public class CharacterSelectionManager : MonoBehaviour
    {
        public enum PreviewAnimState
        {
            Idle,
            Walk,
            Run,
            Jump
        }

        [Header("3D Preview Stage")]
        public Transform previewStageRoot;
        public float autoRotateSpeed = 22f;
        public bool autoRotate = true;

        [Header("UI References")]
        public Transform characterListContainer;
        public TMP_Text charNameText;
        public TMP_Text charMetaText;
        public TMP_Text charDescText;
        public TMP_Text charTargetText;
        public Image charTargetPreviewImage;
        public Button selectCharacterButton;
        public TMP_Text selectButtonText;
        public MainMenuController menuController;

        private readonly List<Button> _listButtons = new List<Button>();
        private CharacterData _inspectedCharacter;
        private GameObject _previewInstance;
        private Animator _previewAnimator;
        private PreviewAnimState _animState = PreviewAnimState.Idle;
        private float _manualYaw;
        private float _jumpTimer;
        private Vector3 _previewBasePos;
        private readonly List<Transform> _wheels = new List<Transform>();

        public void PopulateCharacters()
        {
            var db = GameManager.Instance.database;
            if (db == null || characterListContainer == null) return;

            for (int i = characterListContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(characterListContainer.GetChild(i).gameObject);
            }
            _listButtons.Clear();

            foreach (var c in db.characters)
            {
                if (c == null) continue;
                CreateCharacterListButton(c);
            }

            var initial = GameManager.Instance.SelectedCharacter ?? (db.characters.Count > 0 ? db.characters[0] : null);
            if (initial != null)
            {
                InspectCharacter(initial);
            }
        }

        private void CreateCharacterListButton(CharacterData data)
        {
            var btnGo = new GameObject($"CharBtn_{data.characterId}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIButtonEffects));
            btnGo.transform.SetParent(characterListContainer, false);

            var layout = btnGo.AddComponent<LayoutElement>();
            layout.preferredHeight = 52;
            layout.minHeight = 48;

            var img = btnGo.GetComponent<Image>();
            img.color = new Color(0.12f, 0.16f, 0.24f, 0.95f);

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(btnGo.transform, false);
            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.text = $"{data.displayName}  <size=13><color=#8FB4D9>({data.category})</color></size>";
            tmp.fontSize = 18;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.color = Color.white;
            var tRect = tmp.rectTransform;
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = new Vector2(16, 4);
            tRect.offsetMax = new Vector2(-12, -4);

            var btn = btnGo.GetComponent<Button>();
            CharacterData captured = data;
            btn.onClick.AddListener(() =>
            {
                InspectCharacter(captured);
                if (AudioManager.HasInstance) AudioManager.Instance.PlayUIClick();
            });
            _listButtons.Add(btn);
        }

        public void InspectCharacter(CharacterData data)
        {
            if (data == null) return;
            _inspectedCharacter = data;
            SpawnPreview(data);
            UpdateInfoUI();
        }

        private void SpawnPreview(CharacterData data)
        {
            if (previewStageRoot == null) return;
            if (_previewInstance != null) Destroy(_previewInstance);
            _wheels.Clear();
            _previewAnimator = null;

            if (data.modelPrefab == null) return;

            _previewInstance = Instantiate(data.modelPrefab, previewStageRoot, false);
            _previewInstance.name = $"Preview_{data.characterId}";

            // Strip any embedded cameras/lights/listeners from imported GLBs
            foreach (var cam in _previewInstance.GetComponentsInChildren<Camera>(true))
                Destroy(cam);
            foreach (var lgt in _previewInstance.GetComponentsInChildren<Light>(true))
                Destroy(lgt);
            foreach (var al in _previewInstance.GetComponentsInChildren<AudioListener>(true))
                Destroy(al);

            // Filter Sketchfab shadow planes
            foreach (var r in _previewInstance.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (n.Contains("plane_unnamed") || n.Contains("ground_sg") || n == "plane_0" || n.Contains("shadow_plane"))
                {
                    r.enabled = false;
                    r.gameObject.SetActive(false);
                }
            }

            if (Mathf.Abs(data.childXRotation) > 0.1f && _previewInstance.transform.childCount > 0)
            {
                _previewInstance.transform.GetChild(0).localRotation = Quaternion.Euler(data.childXRotation, 0f, 0f);
            }

            // Normalize preview size to ~1.5 units tall/wide so all 12 models fit the turntable
            Bounds bounds = CalculateRendererBounds(_previewInstance);
            float maxExtent = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z, 0.01f);
            float normScale = 1.6f / maxExtent;
            _previewInstance.transform.localScale = Vector3.one * normScale;

            bounds = CalculateRendererBounds(_previewInstance);
            float bottomOffset = previewStageRoot.position.y - bounds.min.y;
            _previewBasePos = new Vector3(0f, bottomOffset, 0f);
            _previewInstance.transform.localPosition = _previewBasePos;
            _manualYaw = data.modelYawOffset;
            _previewInstance.transform.localRotation = Quaternion.Euler(0f, _manualYaw, 0f);

            _previewAnimator = _previewInstance.GetComponentInChildren<Animator>();
            if (_previewAnimator == null) _previewAnimator = _previewInstance.AddComponent<Animator>();
            if (data.animatorController != null)
            {
                _previewAnimator.runtimeAnimatorController = data.animatorController;
            }

            foreach (var t in _previewInstance.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("wheel") && !n.Contains("rotation") && !n.Contains("end"))
                    _wheels.Add(t);
            }

            SetPreviewAnimation(PreviewAnimState.Idle);
        }

        private static Bounds CalculateRendererBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(false);
            Bounds b = new Bounds(root.transform.position, Vector3.one * 0.5f);
            bool init = false;
            foreach (var r in renderers)
            {
                if (!r.enabled) continue;
                if (!init)
                {
                    b = r.bounds;
                    init = true;
                }
                else
                {
                    b.Encapsulate(r.bounds);
                }
            }
            return b;
        }

        public void SetPreviewAnimation(PreviewAnimState state)
        {
            _animState = state;
            if (state == PreviewAnimState.Jump) _jumpTimer = 0f;

            if (_previewAnimator != null && _previewAnimator.runtimeAnimatorController != null)
            {
                _previewAnimator.enabled = true;
                switch (state)
                {
                    case PreviewAnimState.Idle:
                        _previewAnimator.speed = 0.65f;
                        break;
                    case PreviewAnimState.Walk:
                        _previewAnimator.speed = 1.25f;
                        break;
                    case PreviewAnimState.Run:
                        _previewAnimator.speed = 2.0f;
                        break;
                    case PreviewAnimState.Jump:
                        _previewAnimator.speed = 1.4f;
                        break;
                }
            }
        }

        public void PreviewIdle() => SetPreviewAnimation(PreviewAnimState.Idle);
        public void PreviewWalk() => SetPreviewAnimation(PreviewAnimState.Walk);
        public void PreviewRun() => SetPreviewAnimation(PreviewAnimState.Run);
        public void PreviewJump() => SetPreviewAnimation(PreviewAnimState.Jump);

        public void RotatePreviewLeft()
        {
            autoRotate = false;
            _manualYaw -= 35f;
        }

        public void RotatePreviewRight()
        {
            autoRotate = false;
            _manualYaw += 35f;
        }

        public void ToggleAutoRotate()
        {
            autoRotate = !autoRotate;
        }

        public void ConfirmSelectCharacter()
        {
            if (_inspectedCharacter == null) return;
            GameManager.Instance.SelectCharacter(_inspectedCharacter);
            if (_inspectedCharacter.characterAudio != null && AudioManager.HasInstance)
            {
                AudioManager.Instance.PlayClip(_inspectedCharacter.characterAudio, 0.85f);
            }
            UpdateInfoUI();
            if (menuController != null) menuController.RefreshHeaderSummary();
        }

        private void UpdateInfoUI()
        {
            if (_inspectedCharacter == null) return;
            var selected = GameManager.Instance.SelectedCharacter;
            bool isSelected = selected != null && selected.characterId == _inspectedCharacter.characterId;

            if (charNameText != null) charNameText.text = _inspectedCharacter.displayName.ToUpperInvariant();
            if (charMetaText != null) charMetaText.text = $"Type: {_inspectedCharacter.category}  |  Movement: {_inspectedCharacter.movementStyle}  |  Home: {_inspectedCharacter.defaultWorld}";
            if (charDescText != null) charDescText.text = _inspectedCharacter.description;
            if (charTargetText != null) charTargetText.text = $"Vuforia Image Target: {_inspectedCharacter.printedTargetLabel}";

            if (charTargetPreviewImage != null)
            {
                charTargetPreviewImage.sprite = _inspectedCharacter.targetPreviewSprite;
                charTargetPreviewImage.enabled = _inspectedCharacter.targetPreviewSprite != null;
            }

            if (selectCharacterButton != null)
            {
                var img = selectCharacterButton.GetComponent<Image>();
                if (img != null)
                {
                    img.color = isSelected
                        ? new Color(0.15f, 0.72f, 0.45f, 1f)
                        : new Color(0.18f, 0.52f, 0.88f, 1f);
                }
            }
            if (selectButtonText != null)
            {
                selectButtonText.text = isSelected ? "CHARACTER SELECTED" : "SELECT CHARACTER";
            }

            var db = GameManager.Instance.database;
            if (db != null)
            {
                for (int i = 0; i < _listButtons.Count && i < db.characters.Count; i++)
                {
                    var img = _listButtons[i].GetComponent<Image>();
                    if (img == null) continue;
                    bool isInspected = db.characters[i].characterId == _inspectedCharacter.characterId;
                    bool isGlobalSel = selected != null && db.characters[i].characterId == selected.characterId;
                    if (isInspected)
                        img.color = new Color(0.2f, 0.48f, 0.78f, 1f);
                    else if (isGlobalSel)
                        img.color = new Color(0.14f, 0.42f, 0.28f, 0.95f);
                    else
                        img.color = new Color(0.11f, 0.14f, 0.21f, 0.92f);
                }
            }
        }

        private void Update()
        {
            if (_previewInstance == null || !gameObject.activeInHierarchy) return;

            if (autoRotate)
            {
                _manualYaw += autoRotateSpeed * Time.unscaledDeltaTime;
            }
            _previewInstance.transform.localRotation = Quaternion.Euler(0f, _manualYaw, 0f);

            // Procedural motion feedback for vehicles and Jump state
            float yOffset = 0f;
            if (_animState == PreviewAnimState.Jump)
            {
                _jumpTimer += Time.unscaledDeltaTime * 3.2f;
                yOffset = Mathf.Abs(Mathf.Sin(_jumpTimer)) * 0.35f;
            }
            else if (_animState == PreviewAnimState.Walk)
            {
                yOffset = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) * 0.04f;
            }
            else if (_animState == PreviewAnimState.Run)
            {
                yOffset = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 11f)) * 0.07f;
            }

            _previewInstance.transform.localPosition = _previewBasePos + Vector3.up * yOffset;

            if (_wheels.Count > 0)
            {
                float wheelSpeed = _animState == PreviewAnimState.Run ? 720f :
                                   _animState == PreviewAnimState.Walk ? 360f : 0f;
                if (wheelSpeed > 0f)
                {
                    foreach (var w in _wheels)
                    {
                        if (w != null) w.Rotate(Vector3.right, wheelSpeed * Time.unscaledDeltaTime, Space.Self);
                    }
                }
            }
        }
    }
}
