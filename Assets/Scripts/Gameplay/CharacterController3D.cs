using UnityEngine;

namespace ARAdventure
{
    public class CharacterController3D : MonoBehaviour
    {
        private CharacterData _data;
        private CharacterAnimationController _animCtrl;
        private Transform _arenaRoot;
        private Transform _visualChild;    // The visualModel root (Sketchfab_model)
        private Transform _innerChild;     // child(0) inside visualModel - for banking rotation

        private float _arenaRadius = 0.5f;
        private float _baseY;
        private float _offsetY;
        private float _verticalVel;
        private float _currentSpeed;
        private float _headingYaw;
        private bool _isGrounded = true;
        private float _nextStepSoundTime;
        private float _invulnerableUntil;

        public bool IsVehicleMode { get; private set; }
        public Vector3 LocalPosition => transform.localPosition;
        public bool IsGrounded => _isGrounded;

        public void Initialize(CharacterData data, Transform arenaRoot, float arenaRadius, GameObject visualModel)
        {
            _data = data;
            _arenaRoot = arenaRoot;
            _arenaRadius = Mathf.Max(0.2f, arenaRadius);
            _visualChild = visualModel != null ? visualModel.transform : null;
            // Cache the inner child (child(0)) for banking tilt — this is where childXRotation lives
            _innerChild = (_visualChild != null && _visualChild.childCount > 0)
                ? _visualChild.GetChild(0) : _visualChild;

            _animCtrl = gameObject.GetComponent<CharacterAnimationController>();
            if (_animCtrl == null) _animCtrl = gameObject.AddComponent<CharacterAnimationController>();
            _animCtrl.Initialize(data, visualModel != null ? visualModel : gameObject);

            _baseY = data != null ? data.spawnHeightOffset : 0.03f;
            if (data != null && (data.characterId == "Dragon" || data.characterId == "PhoenixBird"))
            {
                _baseY = Mathf.Max(_baseY, 0.22f);
            }
            transform.localPosition = new Vector3(0f, _baseY, 0f);
            _headingYaw = data != null ? data.modelYawOffset : 0f;
            transform.localRotation = Quaternion.Euler(0f, _headingYaw, 0f);

            IsVehicleMode = data != null &&
                            (data.movementStyle == ARCharacter.MovementStyle.Vehicle ||
                             data.movementStyle == ARCharacter.MovementStyle.HoverVehicle);
        }

        private void Update()
        {
            if (GameManager.Instance.IsPaused) return;
            if (IsVehicleMode) return; // Handled by VehicleController

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector3 inputDir = new Vector3(h, 0f, v);
            if (inputDir.sqrMagnitude > 1f) inputDir.Normalize();

            bool isRunning = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            float walkSpd = _data != null ? _data.walkSpeed : 0.35f;
            float runSpd = _data != null ? _data.runSpeed : 0.72f;
            float accel = _data != null ? _data.acceleration : 3.0f;
            float rotSpd = _data != null ? _data.rotationSpeed : 10f;
            float jumpH = _data != null ? _data.jumpHeight : 0.18f;
            float grav = _data != null ? _data.gravity : -2.2f;

            float targetSpeed = inputDir.sqrMagnitude > 0.01f ? (isRunning ? runSpd : walkSpd) : 0f;
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, accel * Time.deltaTime);

            if (inputDir.sqrMagnitude > 0.01f)
            {
                float targetYaw = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg + (_data != null ? _data.modelYawOffset : 0f);
                _headingYaw = Mathf.LerpAngle(_headingYaw, targetYaw, Time.deltaTime * rotSpd);
                transform.localRotation = Quaternion.Euler(0f, _headingYaw, 0f);

                Vector3 move = inputDir * (_currentSpeed * Time.deltaTime);
                Vector3 nextPos = transform.localPosition + move;
                nextPos = ClampToArena(nextPos);
                transform.localPosition = new Vector3(nextPos.x, _baseY + _offsetY, nextPos.z);

                if (_isGrounded && Time.time >= _nextStepSoundTime)
                {
                    _nextStepSoundTime = Time.time + (isRunning ? 0.28f : 0.45f);
                    if (_data != null && _data.characterAudio != null && AudioManager.HasInstance && Random.value < 0.35f)
                    {
                        AudioManager.Instance.PlayClip(_data.characterAudio, 0.35f);
                    }
                }
            }

            // Jump & Gravity
            if (Input.GetKeyDown(KeyCode.Space) && _isGrounded)
            {
                _verticalVel = Mathf.Sqrt(Mathf.Max(0.01f, -2f * grav * jumpH));
                _isGrounded = false;
                if (AudioManager.HasInstance) AudioManager.Instance.PlayJump();
            }

            if (!_isGrounded || _offsetY > 0.0001f)
            {
                _verticalVel += grav * Time.deltaTime;
                _offsetY += _verticalVel * Time.deltaTime;
                if (_offsetY <= 0f)
                {
                    _offsetY = 0f;
                    _verticalVel = 0f;
                    _isGrounded = true;
                }
            }
            else if (_data != null && _data.movementStyle == ARCharacter.MovementStyle.Flyer)
            {
                _offsetY = Mathf.Sin(Time.time * 2.4f) * 0.03f;
            }
            else if (_data != null && _data.movementStyle == ARCharacter.MovementStyle.Swimmer)
            {
                _offsetY = Mathf.Sin(Time.time * 2.0f) * 0.025f;
            }

            Vector3 pos = transform.localPosition;
            pos.y = _baseY + _offsetY;
            transform.localPosition = pos;

            // Banking visual tilt — apply to inner child (child(0)) which should stay at identity normally
            if (_innerChild != null && _data != null &&
                (_data.movementStyle == ARCharacter.MovementStyle.Flyer || _data.movementStyle == ARCharacter.MovementStyle.Swimmer))
            {
                float bank = -h * 18f;
                Vector3 baseEuler = new Vector3(0f, 0f, bank);
                _innerChild.localRotation = Quaternion.Slerp(_innerChild.localRotation, Quaternion.Euler(baseEuler), Time.deltaTime * 6f);
            }

            float normSpd = runSpd > 0.01f ? _currentSpeed / runSpd : 0f;
            _animCtrl?.UpdateAnimation(normSpd, isRunning, _isGrounded);
        }

        private Vector3 ClampToArena(Vector3 localPos)
        {
            Vector2 xz = new Vector2(localPos.x, localPos.z);
            if (xz.magnitude > _arenaRadius)
            {
                xz = xz.normalized * _arenaRadius;
            }
            return new Vector3(xz.x, localPos.y, xz.y);
        }

        public bool CanTakeHazardHit()
        {
            if (Time.time < _invulnerableUntil) return false;
            _invulnerableUntil = Time.time + 1.25f;
            return true;
        }
    }
}
