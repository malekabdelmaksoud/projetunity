using UnityEngine;
using Vuforia;

namespace ARAdventure
{
    public class VuforiaTargetController : MonoBehaviour
    {
        public string trackableName;
        public ARGameManager arGameManager;

        private ObserverBehaviour _observer;
        private bool _isTracked;

        private void Awake()
        {
            _observer = GetComponent<ObserverBehaviour>();
            if (_observer != null)
            {
                if (string.IsNullOrEmpty(trackableName))
                {
                    trackableName = _observer.TargetName;
                }
                _observer.OnTargetStatusChanged += OnTargetStatusChanged;
            }
        }

        private void OnDestroy()
        {
            if (_observer != null)
            {
                _observer.OnTargetStatusChanged -= OnTargetStatusChanged;
            }
        }

        private void OnTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus status)
        {
            bool trackedNow = status.Status == Status.TRACKED || status.Status == Status.EXTENDED_TRACKED;
            if (trackedNow == _isTracked) return;
            _isTracked = trackedNow;

            if (arGameManager != null)
            {
                if (_isTracked)
                    arGameManager.OnTargetFound(this);
                else
                    arGameManager.OnTargetLost(this);
            }
        }
    }
}
