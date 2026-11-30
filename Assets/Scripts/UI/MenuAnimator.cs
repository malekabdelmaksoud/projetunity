using UnityEngine;

namespace ARAdventure
{
    /// <summary>
    /// Attach to the MenuBgStage root.
    /// Animates the platform ring rotation, pulsing glow light, and floating particles.
    /// </summary>
    public class MenuAnimator : MonoBehaviour
    {
        [Header("Platform Ring")]
        public Transform platformRing;        // Platform_Ring child
        public float ringRotateSpeed = 22f;   // degrees per second

        [Header("Platform Glow")]
        public Light platformGlow;            // Platform_GlowLight
        public float glowPulseSpeed = 1.4f;
        public float glowMin = 1.8f;
        public float glowMax = 3.5f;

        [Header("Star Field")]
        public Transform starField;           // StarField child
        public float starDriftSpeed = 2.5f;   // degrees per second Y rotation

        [Header("Character Preview")]
        public Transform characterPreview;    // Set by MainMenuController
        public float previewRotateSpeed = 20f;
        public float previewBobHeight = 0.04f;
        public float previewBobSpeed = 1.2f;

        private Vector3 _charBasePos;
        private bool _charBaseSet;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Rotate ring
            if (platformRing != null)
                platformRing.Rotate(Vector3.up, ringRotateSpeed * dt, Space.Self);

            // Pulse glow light
            if (platformGlow != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * glowPulseSpeed * 2f * Mathf.PI);
                platformGlow.intensity = Mathf.Lerp(glowMin, glowMax, pulse);
                float h, s, v;
                Color.RGBToHSV(platformGlow.color, out h, out s, out v);
                h = Mathf.Repeat(h + 0.0003f * dt, 1f);
                platformGlow.color = Color.HSVToRGB(h, s, v);
            }

            // Rotate star field slowly
            if (starField != null)
                starField.Rotate(Vector3.up, starDriftSpeed * dt, Space.Self);

            // Bob character preview
            if (characterPreview != null)
            {
                if (!_charBaseSet)
                {
                    _charBasePos = characterPreview.localPosition;
                    _charBaseSet = true;
                }
                float bob = Mathf.Sin(Time.unscaledTime * previewBobSpeed * 2f * Mathf.PI) * previewBobHeight;
                characterPreview.localPosition = _charBasePos + Vector3.up * bob;
                characterPreview.Rotate(Vector3.up, previewRotateSpeed * dt, Space.Self);
            }
        }

        /// <summary>Call from MainMenuController when a new character preview is spawned.</summary>
        public void SetCharacterPreview(Transform t)
        {
            characterPreview = t;
            _charBaseSet = false;
        }
    }
}
