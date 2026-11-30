using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ARAdventure
{
    public class UIButtonEffects : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        public float hoverScale = 1.04f;
        public float speed = 14f;

        private Vector3 _baseScale = Vector3.one;
        private Vector3 _targetScale = Vector3.one;
        private Button _button;

        private void Awake()
        {
            _baseScale = transform.localScale;
            _targetScale = _baseScale;
            _button = GetComponent<Button>();
        }

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Time.unscaledDeltaTime * speed);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            _targetScale = _baseScale * hoverScale;
            if (AudioManager.HasInstance) AudioManager.Instance.PlayUIHover();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _targetScale = _baseScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            if (AudioManager.HasInstance) AudioManager.Instance.PlayUIClick();
        }
    }
}
