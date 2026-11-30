using System.Collections.Generic;
using UnityEngine;

namespace ARAdventure
{
    public class CharacterAnimationController : MonoBehaviour
    {
        private Animator _animator;
        private readonly List<Transform> _wheels = new List<Transform>();
        private bool _hasAnimatorController;
        private float _baseSpeed = 1f;

        public void Initialize(CharacterData data, GameObject modelRoot)
        {
            _animator = modelRoot.GetComponentInChildren<Animator>();
            if (_animator == null) _animator = modelRoot.AddComponent<Animator>();

            if (data != null && data.animatorController != null && _animator.runtimeAnimatorController == null)
            {
                _animator.runtimeAnimatorController = data.animatorController;
            }
            _hasAnimatorController = _animator != null && _animator.runtimeAnimatorController != null;

            _wheels.Clear();
            foreach (var t in modelRoot.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("wheel") && !n.Contains("rotation") && !n.Contains("end"))
                    _wheels.Add(t);
            }
        }

        public void UpdateAnimation(float normalizedSpeed, bool isRunning, bool isGrounded, float wheelSpinDegPerSec = 0f)
        {
            if (_hasAnimatorController && _animator != null)
            {
                _animator.enabled = true;
                if (!isGrounded)
                {
                    _baseSpeed = 1.4f;
                }
                else if (normalizedSpeed > 0.1f)
                {
                    _baseSpeed = isRunning ? 1.9f : 1.15f;
                }
                else
                {
                    _baseSpeed = 0.6f;
                }
                _animator.speed = Mathf.Lerp(_animator.speed, _baseSpeed, Time.deltaTime * 10f);
            }

            if (_wheels.Count > 0 && Mathf.Abs(wheelSpinDegPerSec) > 0.5f)
            {
                foreach (var w in _wheels)
                {
                    if (w != null)
                    {
                        w.Rotate(Vector3.right, wheelSpinDegPerSec * Time.deltaTime, Space.Self);
                    }
                }
            }
        }
    }
}
