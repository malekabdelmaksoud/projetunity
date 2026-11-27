using UnityEngine;

public class ARCharacter : MonoBehaviour
{
    [Header("Character Info")]
    public string characterName = "Character";

    [Header("Movement (Arrow Keys / WASD)")]
    public float walkSpeed = 0.30f;
    public float runSpeed = 0.65f;
    public float rotationSpeed = 12f;
    public float jumpHeight = 0.16f;
    public float gravity = -1.8f;

    [Header("Audio")]
    public float autoSoundInterval = 2.5f;
    public static bool IsSoundMuted = false;

    private Animator _animator;
    private AudioSource _audioSource;
    private Renderer[] _renderers;
    private float _baseLocalY;
    private float _verticalVelocity;
    private float _currentOffsetY;
    private bool _wasTracked;
    private float _nextAutoSoundTime;

    private void Awake()
    {
        _animator = GetComponentInChildren<Animator>();
        _audioSource = GetComponent<AudioSource>();
        _renderers = GetComponentsInChildren<Renderer>(true);
        _baseLocalY = transform.localPosition.y;
    }

    private void Update()
    {
        bool tracked = IsVisibleAndTracked();
        if (IsSoundMuted)
        {
            if (_audioSource != null && _audioSource.isPlaying)
                _audioSource.Stop();
        }
        else if (tracked && !_wasTracked)
        {
            PlaySound();
            _nextAutoSoundTime = Time.time + autoSoundInterval;
        }
        else if (!tracked && _wasTracked && _audioSource != null && _audioSource.isPlaying)
        {
            _audioSource.Stop();
        }
        _wasTracked = tracked;

        if (!tracked)
        {
            return;
        }

        // Automatic periodic character sound while visible (when not muted)
        if (!IsSoundMuted && _audioSource != null && !_audioSource.isPlaying && Time.time >= _nextAutoSoundTime)
        {
            PlaySound();
            _nextAutoSoundTime = Time.time + autoSoundInterval;
        }

        // Play sound on V key
        if (Input.GetKeyDown(KeyCode.V))
        {
            PlaySound();
        }

        // Optional live scale +/-
        if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus))
            transform.localScale *= 1.15f;
        else if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus))
            transform.localScale *= 0.87f;

        float moveX = 0f;
        float moveZ = 0f;

        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) moveX -= 1f;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) moveX += 1f;
        if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) moveZ -= 1f;
        if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) moveZ += 1f;

        Vector3 inputDir = new Vector3(moveX, 0f, moveZ);
        bool isMoving = inputDir.sqrMagnitude > 0.001f;
        bool isRunning = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        if (isMoving)
        {
            inputDir.Normalize();
            Vector3 worldMoveDir = ComputeMoveDirection(inputDir);
            float speed = isRunning ? runSpeed : walkSpeed;

            Vector3 localDelta = transform.parent != null
                ? transform.parent.InverseTransformDirection(worldMoveDir) * (speed * Time.deltaTime)
                : worldMoveDir * (speed * Time.deltaTime);
            localDelta.y = 0f;

            Vector3 nextLocalPos = transform.localPosition + localDelta;
            nextLocalPos.x = Mathf.Clamp(nextLocalPos.x, -0.45f, 0.45f);
            nextLocalPos.z = Mathf.Clamp(nextLocalPos.z, -0.45f, 0.45f);
            transform.localPosition = nextLocalPos;

            if (worldMoveDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(worldMoveDir, transform.parent != null ? transform.parent.up : Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }
        }

        // Jump & Gravity
        if (_currentOffsetY <= 0.0001f && Input.GetKeyDown(KeyCode.Space))
        {
            _verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
            PlaySound();
        }

        if (_currentOffsetY > 0f || _verticalVelocity > 0f)
        {
            _verticalVelocity += gravity * Time.deltaTime;
            _currentOffsetY += _verticalVelocity * Time.deltaTime;
            if (_currentOffsetY <= 0f)
            {
                _currentOffsetY = 0f;
                _verticalVelocity = 0f;
            }
            Vector3 p = transform.localPosition;
            p.y = _baseLocalY + _currentOffsetY;
            transform.localPosition = p;
        }

        if (_animator != null)
        {
            _animator.speed = isMoving ? (isRunning ? 1.6f : 1.15f) : 0.75f;
        }
    }

    public void PlaySound()
    {
        if (!IsSoundMuted && _audioSource != null && _audioSource.clip != null && !_audioSource.isPlaying)
        {
            _audioSource.Play();
        }
    }

    private Vector3 ComputeMoveDirection(Vector3 inputDir)
    {
        Transform targetUpRef = transform.parent != null ? transform.parent : transform;
        Vector3 up = targetUpRef.up;

        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 camForward = Vector3.ProjectOnPlane(cam.transform.forward, up).normalized;
            Vector3 camRight = Vector3.ProjectOnPlane(cam.transform.right, up).normalized;
            if (camForward.sqrMagnitude > 0.001f && camRight.sqrMagnitude > 0.001f)
            {
                return (camForward * inputDir.z + camRight * inputDir.x).normalized;
            }
        }

        return targetUpRef.TransformDirection(inputDir).normalized;
    }

    public bool IsVisibleAndTracked()
    {
        if (!gameObject.activeInHierarchy) return false;
        if (_renderers == null || _renderers.Length == 0) return true;

        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null && _renderers[i].enabled)
                return true;
        }
        return false;
    }
}
