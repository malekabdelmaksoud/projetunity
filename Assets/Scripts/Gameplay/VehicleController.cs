using UnityEngine;

namespace ARAdventure
{
    public class VehicleController : MonoBehaviour
    {
        private CharacterData _data;
        private CharacterAnimationController _animCtrl;
        private Transform _visualChild;    // The visualModel root
        private Transform _innerChild;     // child(0) inside visualModel - for body roll

        private float _arenaRadius = 0.55f;
        private float _baseY;
        private float _forwardSpeed;
        private float _headingYaw;
        private float _steerTilt;

        public float MaxSpeed { get; private set; } = 0.85f;
        public float BoostSpeed { get; private set; } = 1.25f;
        public float CurrentSpeedKmh => Mathf.Abs(_forwardSpeed) * 180f;
        public bool IsBraking { get; private set; }
        public bool IsBoosting { get; private set; }

        public void Initialize(CharacterData data, float arenaRadius, GameObject visualModel)
        {
            _data = data;
            _arenaRadius = Mathf.Max(0.25f, arenaRadius);
            _visualChild = visualModel != null ? visualModel.transform : null;
            _innerChild = (_visualChild != null && _visualChild.childCount > 0)
                ? _visualChild.GetChild(0) : _visualChild;

            _animCtrl = GetComponent<CharacterAnimationController>();
            if (_animCtrl == null) _animCtrl = gameObject.AddComponent<CharacterAnimationController>();
            _animCtrl.Initialize(data, visualModel != null ? visualModel : gameObject);

            _baseY = data != null ? data.spawnHeightOffset : 0.025f;
            if (data != null && data.movementStyle == ARCharacter.MovementStyle.HoverVehicle)
            {
                _baseY = Mathf.Max(_baseY, 0.03f);
            }
            _headingYaw = data != null ? data.modelYawOffset : 0f;
            transform.localPosition = new Vector3(0f, _baseY, 0f);
            transform.localRotation = Quaternion.Euler(0f, _headingYaw, 0f);

            if (data != null)
            {
                MaxSpeed = Mathf.Max(0.65f, data.runSpeed);
                BoostSpeed = MaxSpeed * 1.45f;
            }
        }

        private void Update()
        {
            if (GameManager.Instance.IsPaused) return;

            float throttle = Input.GetAxisRaw("Vertical");
            float steer = Input.GetAxisRaw("Horizontal");
            IsBraking = Input.GetKey(KeyCode.Space);
            IsBoosting = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

            float topSpeed = IsBoosting ? BoostSpeed : MaxSpeed;
            float accel = _data != null ? _data.acceleration * 0.7f : 1.8f;

            if (IsBraking)
            {
                _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, 0f, accel * 2.5f * Time.deltaTime);
            }
            else if (Mathf.Abs(throttle) > 0.05f)
            {
                float target = throttle > 0 ? topSpeed : -MaxSpeed * 0.45f;
                _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, target, accel * Time.deltaTime);
            }
            else
            {
                _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, 0f, accel * 0.75f * Time.deltaTime);
            }

            float steerFactor = Mathf.Clamp01(Mathf.Abs(_forwardSpeed) / 0.12f);
            float dirSign = _forwardSpeed >= -0.01f ? 1f : -1f;
            _headingYaw += steer * 135f * steerFactor * dirSign * Time.deltaTime;
            transform.localRotation = Quaternion.Euler(0f, _headingYaw, 0f);

            float yawRad = (_headingYaw - (_data != null ? _data.modelYawOffset : 0f)) * Mathf.Deg2Rad;
            Vector3 forwardDir = new Vector3(Mathf.Sin(yawRad), 0f, Mathf.Cos(yawRad));
            Vector3 nextPos = transform.localPosition + forwardDir * (_forwardSpeed * Time.deltaTime);

            Vector2 xz = new Vector2(nextPos.x, nextPos.z);
            if (xz.magnitude > _arenaRadius)
            {
                xz = xz.normalized * _arenaRadius;
                _forwardSpeed *= 0.6f; // Track wall bounce damping
            }

            float hoverBob = (_data != null && _data.movementStyle == ARCharacter.MovementStyle.HoverVehicle)
                ? Mathf.Sin(Time.time * 4f) * 0.008f
                : 0f;

            transform.localPosition = new Vector3(xz.x, _baseY + hoverBob, xz.y);

            // Body roll on steering — apply to inner child (child(0)), keep at identity + tilt only
            _steerTilt = Mathf.Lerp(_steerTilt, -steer * steerFactor * 7f, Time.deltaTime * 8f);
            if (_innerChild != null)
            {
                _innerChild.localRotation = Quaternion.Euler(0f, 0f, _steerTilt);
            }

            float wheelSpin = _forwardSpeed * 1100f;
            _animCtrl?.UpdateAnimation(Mathf.Clamp01(Mathf.Abs(_forwardSpeed) / MaxSpeed), IsBoosting, true, wheelSpin);
        }
    }
}
