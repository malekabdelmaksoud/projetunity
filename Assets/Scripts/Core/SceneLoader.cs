using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ARAdventure
{
    public class SceneLoader : MonoBehaviour
    {
        private static SceneLoader _instance;
        private Canvas _overlayCanvas;
        private CanvasGroup _canvasGroup;
        private Slider _progressBar;
        private TMP_Text _statusText;
        private bool _isLoading;

        public static void LoadScene(string sceneName)
        {
            EnsureInstance().StartLoad(sceneName);
        }

        private static SceneLoader EnsureInstance()
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<SceneLoader>();
                if (_instance == null)
                {
                    var go = new GameObject("SceneLoader");
                    _instance = go.AddComponent<SceneLoader>();
                }
            }
            return _instance;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            BuildOverlayUI();
        }

        private void BuildOverlayUI()
        {
            var canvasGo = new GameObject("LoadingOverlayCanvas");
            canvasGo.transform.SetParent(transform, false);
            _overlayCanvas = canvasGo.AddComponent<Canvas>();
            _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overlayCanvas.sortingOrder = 9999;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            canvasGo.AddComponent<GraphicRaycaster>();
            _canvasGroup = canvasGo.AddComponent<CanvasGroup>();
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;

            var bgGo = new GameObject("Background");
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.05f, 0.07f, 0.12f, 1f);
            var bgRect = bgImg.rectTransform;
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            var titleGo = new GameObject("Title");
            titleGo.transform.SetParent(bgGo.transform, false);
            _statusText = titleGo.AddComponent<TextMeshProUGUI>();
            _statusText.text = "LOADING AR ADVENTURE WORLD...";
            _statusText.fontSize = 36;
            _statusText.fontStyle = FontStyles.Bold;
            _statusText.alignment = TextAlignmentOptions.Center;
            _statusText.color = Color.white;
            var titleRect = _statusText.rectTransform;
            titleRect.anchorMin = new Vector2(0.5f, 0.55f);
            titleRect.anchorMax = new Vector2(0.5f, 0.55f);
            titleRect.sizeDelta = new Vector2(800, 70);

            var sliderGo = new GameObject("ProgressBar", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(bgGo.transform, false);
            var sliderRect = sliderGo.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0.5f, 0.45f);
            sliderRect.anchorMax = new Vector2(0.5f, 0.45f);
            sliderRect.sizeDelta = new Vector2(560, 22);

            var trackGo = new GameObject("Track", typeof(RectTransform), typeof(Image));
            trackGo.transform.SetParent(sliderGo.transform, false);
            var trackImg = trackGo.GetComponent<Image>();
            trackImg.color = new Color(0.16f, 0.2f, 0.3f, 1f);
            var trackRect = trackImg.rectTransform;
            trackRect.anchorMin = Vector2.zero;
            trackRect.anchorMax = Vector2.one;
            trackRect.offsetMin = Vector2.zero;
            trackRect.offsetMax = Vector2.zero;

            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            var faRect = fillArea.GetComponent<RectTransform>();
            faRect.anchorMin = Vector2.zero;
            faRect.anchorMax = Vector2.one;
            faRect.offsetMin = Vector2.zero;
            faRect.offsetMax = Vector2.zero;

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(fillArea.transform, false);
            var fillImg = fillGo.GetComponent<Image>();
            fillImg.color = new Color(0.18f, 0.78f, 0.95f, 1f);
            var fillRect = fillImg.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            _progressBar = sliderGo.GetComponent<Slider>();
            _progressBar.fillRect = fillRect;
            _progressBar.minValue = 0f;
            _progressBar.maxValue = 1f;
            _progressBar.interactable = false;
        }

        private void StartLoad(string sceneName)
        {
            if (_isLoading) return;
            StartCoroutine(LoadRoutine(sceneName));
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            _isLoading = true;
            _canvasGroup.blocksRaycasts = true;
            if (_statusText != null)
            {
                _statusText.text = $"LOADING {sceneName.ToUpperInvariant()}...";
            }
            if (_progressBar != null) _progressBar.value = 0f;

            // Fade in
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                _canvasGroup.alpha = Mathf.Clamp01(t / 0.25f);
                yield return null;
            }
            _canvasGroup.alpha = 1f;

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            if (op != null)
            {
                op.allowSceneActivation = false;
                while (op.progress < 0.9f)
                {
                    if (_progressBar != null) _progressBar.value = Mathf.Clamp01(op.progress / 0.9f);
                    yield return null;
                }
                if (_progressBar != null) _progressBar.value = 1f;
                yield return new WaitForSecondsRealtime(0.15f);
                op.allowSceneActivation = true;
                while (!op.isDone) yield return null;
            }

            // Fade out
            t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                _canvasGroup.alpha = 1f - Mathf.Clamp01(t / 0.25f);
                yield return null;
            }
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            _isLoading = false;
        }
    }
}
