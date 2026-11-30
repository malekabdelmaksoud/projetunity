using System.Collections.Generic;
using UnityEngine;
using Vuforia;

public class ARCharacter : MonoBehaviour
{
    public enum MovementStyle
    {
        Walker,
        Vehicle,
        HoverVehicle,
        Flyer,
        Swimmer
    }

    [Header("Character Info")]
    public string characterName = "Character";
    public float modelYawOffset = 0f;

    [Header("Movement (Arrow Keys / WASD)")]
    public float walkSpeed = 0.28f;
    public float runSpeed = 0.62f;
    public float rotationSpeed = 10f;
    public float acceleration = 2.4f;
    public float jumpHeight = 0.16f;
    public float gravity = -1.8f;

    [Header("Audio")]
    public float autoSoundInterval = 2.5f;
    public static bool IsSoundMuted = false;

    public bool IsFixed { get; private set; }

    private Animator _animator;
    private AudioSource _audioSource;
    private Renderer[] _renderers;
    private ObserverBehaviour _observer;
    private Transform _originalParent;
    private Vector3 _originalLocalPos;
    private Quaternion _originalLocalRot;
    private Transform _fixedAnchor;
    private Transform _envTransform;
    private Renderer[] _envRenderers;
    private Bounds _envLocalBounds;
    private bool _hasEnvBounds;
    private List<Transform> _envProps = new List<Transform>();
    private List<Vector3> _envPropBaseRot = new List<Vector3>();
    private List<Vector3> _envPropBaseScale = new List<Vector3>();
    private GameObject _rippleRing;
    private Renderer _rippleRenderer;
    private float _rippleTimer;

    private MovementStyle _style;
    private float _currentSpeed;
    private Vector3 _currentVelocity;
    private float _currentRoll;
    private float _currentPitch;
    private float _headingYaw;
    private float _orbitAngle;
    private List<Transform> _wheels = new List<Transform>();

    private float _baseLocalY;
    private float _verticalVelocity;
    private float _currentOffsetY;
    private bool _wasTracked;
    private float _nextAutoSoundTime;

    private void Awake()
    {
        _animator = GetComponentInChildren<Animator>();
        _audioSource = GetComponent<AudioSource>();
        _observer = GetComponentInParent<ObserverBehaviour>();

        DetermineMovementStyle();

        // ── FIX ORIENTATION FOR ALL 12 CHARACTERS ──
        // glTFast imports Sketchfab GLBs with an internal -90° X rotation on child(0) for most models.
        // The movement methods override the ROOT rotation to pure Euler(pitch, yaw, roll),
        // so only the CHILD rotation matters for final orientation.
        // We must set child(0).localRotation explicitly for EVERY character.
        if (transform.childCount > 0)
        {
            Transform child0 = transform.GetChild(0);
            switch (characterName)
            {
                // ── GROUP A: glTFast leaves child(0) at -90° X (counter-rotation from GLB).
                //    Clearing to identity makes Y-up mesh appear correctly upright.
                case "BlueWhale":
                case "Crocodile":
                case "Crow":
                case "PhoenixBird":
                case "ToonCat":
                case "Zombie":
                    child0.localRotation = Quaternion.identity;
                    break;

                // ── WOLF: needs +90° X because its rig/animation pitches the spine vertically
                case "Wolf":
                    child0.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    break;

                // ── HOVERCAR: Z-up model, rotate -90° X so wheels sit flat
                case "HoverCar":
                    child0.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    break;

                // ── GROUP B: glTFast leaves child(0) at identity.
                //    These models' mesh data is Z-up (from FBX origin), so they need -90° X
                //    to bring the head (Z-axis) to point up (Y-axis).
                case "CartoonCar":
                case "SportCar":
                    child0.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    break;

                case "Dragon":
                    child0.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    break;

                case "TRex":
                    child0.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    break;

                // ── DEFAULT: clear any import rotation
                default:
                    child0.localRotation = Quaternion.identity;
                    break;
            }
        }

        // Filter out Sketchfab ground/shadow planes (black squares)
        var validRenderers = new List<Renderer>();
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (IsUnwantedShadowPlane(r))
            {
                r.enabled = false;
                r.gameObject.SetActive(false);
                continue;
            }
            validRenderers.Add(r);
        }
        _renderers = validRenderers.ToArray();

        if (_style == MovementStyle.Vehicle || _style == MovementStyle.HoverVehicle)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("wheel") && !n.Contains("rotation") && !n.Contains("end"))
                    _wheels.Add(t);
            }
        }

        _originalParent = transform.parent;
        if (transform.localPosition.sqrMagnitude > 1.0f)
        {
            transform.localPosition = Vector3.zero;
        }
        _originalLocalPos = transform.localPosition;
        if (characterName == "Dragon" || characterName == "PhoenixBird")
        {
            _originalLocalPos.y = Mathf.Max(_originalLocalPos.y, 0.36f);
            transform.localPosition = _originalLocalPos;
        }
        else if (characterName == "Wolf")
        {
            _originalLocalPos.y = Mathf.Max(_originalLocalPos.y, 0.08f);
            transform.localPosition = _originalLocalPos;
        }
        _originalLocalRot = transform.localRotation;
        _headingYaw = transform.localEulerAngles.y;
        _baseLocalY = transform.localPosition.y;

        foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            smr.updateWhenOffscreen = true;
        }

        if (_originalParent != null)
        {
            var handler = _originalParent.GetComponent<DefaultObserverEventHandler>();
            if (handler != null)
            {
                handler.StatusFilter = DefaultObserverEventHandler.TrackingStatusFilter.Tracked;
            }

            _envTransform = _originalParent.Find("AR_Environment");
            if (_envTransform != null)
            {
                if (_envTransform.localPosition.y > -0.04f)
                {
                    _envTransform.localPosition = new Vector3(0f, -0.06f, 0.12f);
                }
                _envRenderers = _envTransform.GetComponentsInChildren<Renderer>(true);
                CacheEnvironmentBoundsAndProps();

                // Position Dragon & PhoenixBird directly above the volcano crater using mesh-based _envLocalBounds
                if ((characterName == "Dragon" || characterName == "PhoenixBird") && _hasEnvBounds)
                {
                    _envLocalBounds.Expand(new Vector3(0.22f, 0f, 0.22f));
                    _originalLocalPos = new Vector3(_envLocalBounds.center.x, _envLocalBounds.max.y + 0.04f, _envLocalBounds.center.z);
                    transform.localPosition = _originalLocalPos;
                    _baseLocalY = _originalLocalPos.y;
                }
            }
        }
    }

    private void CacheEnvironmentBoundsAndProps()
    {
        if (_envTransform == null || _originalParent == null) return;
        Bounds b = new Bounds(Vector3.zero, Vector3.zero);
        bool init = false;
        Matrix4x4 parentInv = _originalParent.worldToLocalMatrix;

        foreach (var r in _envRenderers)
        {
            if (r == null) continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Matrix4x4 m = parentInv * r.transform.localToWorldMatrix;
                Bounds lb = mf.sharedMesh.bounds;
                Vector3 c = lb.center, e = lb.extents;
                for (int ix = -1; ix <= 1; ix += 2)
                for (int iy = -1; iy <= 1; iy += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                {
                    Vector3 pt = m.MultiplyPoint3x4(c + new Vector3(e.x * ix, e.y * iy, e.z * iz));
                    if (!init) { b = new Bounds(pt, Vector3.zero); init = true; }
                    else b.Encapsulate(pt);
                }
            }
            if (r.transform != _envTransform)
            {
                _envProps.Add(r.transform);
                _envPropBaseRot.Add(r.transform.localEulerAngles);
                _envPropBaseScale.Add(r.transform.localScale);
            }
        }

        if (init)
        {
            // Keep a comfortable inner margin so the character stays visibly inside its environment
            b.Expand(new Vector3(-0.10f, 0f, -0.10f));
            _envLocalBounds = b;
            _hasEnvBounds = true;
        }
    }

    private Vector3 ClampToEnvironment(Vector3 localPos)
    {
        if (_hasEnvBounds)
        {
            localPos.x = Mathf.Clamp(localPos.x, _envLocalBounds.min.x, _envLocalBounds.max.x);
            localPos.z = Mathf.Clamp(localPos.z, _envLocalBounds.min.z, _envLocalBounds.max.z);
        }
        else
        {
            localPos.x = Mathf.Clamp(localPos.x, -0.32f, 0.32f);
            localPos.z = Mathf.Clamp(localPos.z, -0.32f, 0.32f);
        }
        return localPos;
    }

    private void DetermineMovementStyle()
    {
        switch (characterName)
        {
            case "SportCar":
            case "CartoonCar":
            case "HoverCar":
                _style = MovementStyle.Vehicle;
                walkSpeed = 0.45f;
                runSpeed = 0.90f;
                acceleration = 1.8f;
                break;
            case "PhoenixBird":
            case "Crow":
            case "Dragon":
                _style = MovementStyle.Flyer;
                walkSpeed = 0.35f;
                runSpeed = 0.72f;
                acceleration = 2.2f;
                break;
            case "BlueWhale":
                _style = MovementStyle.Swimmer;
                walkSpeed = 0.28f;
                runSpeed = 0.55f;
                acceleration = 1.4f;
                break;
            default:
                _style = MovementStyle.Walker;
                walkSpeed = 0.28f;
                runSpeed = 0.62f;
                acceleration = 2.5f;
                break;
        }
    }

    private static bool IsUnwantedShadowPlane(Renderer r)
    {
        if (r == null) return true;
        string goName = r.gameObject.name.ToLowerInvariant();
        if (goName.Contains("plane_unnamed") || goName == "plane_0" || goName == "plane")
            return true;

        foreach (var mat in r.sharedMaterials)
        {
            if (mat == null) continue;
            string mName = mat.name.ToLowerInvariant();
            if (mName.Contains("unnamed") || mName.Contains("ground_sg") || mName == "plane_0")
                return true;
        }
        return false;
    }

    public void SetFixed(bool fix)
    {
        if (IsFixed == fix) return;
        IsFixed = fix;

        if (IsFixed)
        {
            if (_fixedAnchor == null)
            {
                var anchorGo = new GameObject($"FixedAnchor_{characterName}");
                _fixedAnchor = anchorGo.transform;
            }

            Camera cam = Camera.main;
            if (cam != null)
            {
                _fixedAnchor.position = cam.transform.position + cam.transform.forward * 1.15f - cam.transform.up * 0.08f;
                Vector3 flatForward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;
                _fixedAnchor.rotation = Quaternion.LookRotation(flatForward, Vector3.up);
            }

            transform.SetParent(_fixedAnchor, false);
            transform.localPosition = _originalLocalPos;
            _headingYaw = 180f + modelYawOffset;
            transform.localRotation = Quaternion.Euler(0f, _headingYaw, 0f);
            _baseLocalY = _originalLocalPos.y;
            _currentOffsetY = 0f;
            _verticalVelocity = 0f;
            _currentSpeed = 0f;
            _currentVelocity = Vector3.zero;
            SetRenderersEnabled(true);

            if (_envTransform != null)
            {
                if (_envRenderers == null) _envRenderers = _envTransform.GetComponentsInChildren<Renderer>(true);
                _envTransform.SetParent(_fixedAnchor, false);
                _envTransform.localPosition = Vector3.zero;
                _envTransform.localRotation = Quaternion.identity;
                SetEnvRenderersEnabled(true);
            }
        }
        else
        {
            transform.SetParent(_originalParent, false);
            transform.localPosition = _originalLocalPos;
            transform.localRotation = _originalLocalRot;
            _headingYaw = _originalLocalRot.eulerAngles.y;
            _baseLocalY = _originalLocalPos.y;
            _currentOffsetY = 0f;
            _verticalVelocity = 0f;
            _currentSpeed = 0f;
            _currentVelocity = Vector3.zero;

            if (_envTransform != null && _originalParent != null)
            {
                _envTransform.SetParent(_originalParent, false);
                _envTransform.localPosition = Vector3.zero;
                _envTransform.localRotation = Quaternion.identity;
            }

            bool stillTracked = _observer != null && _observer.TargetStatus.Status == Status.TRACKED;
            SetRenderersEnabled(stillTracked);
            SetEnvRenderersEnabled(stillTracked);
        }
    }

    private void LateUpdate()
    {
        if (IsFixed)
        {
            SetRenderersEnabled(true);
            SetEnvRenderersEnabled(true);
        }
    }

    private void SetRenderersEnabled(bool state)
    {
        if (_renderers == null) return;
        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null && _renderers[i].enabled != state)
                _renderers[i].enabled = state;
        }
    }

    private void SetEnvRenderersEnabled(bool state)
    {
        if (_envRenderers == null) return;
        for (int i = 0; i < _envRenderers.Length; i++)
        {
            if (_envRenderers[i] != null && _envRenderers[i].enabled != state)
                _envRenderers[i].enabled = state;
        }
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
            _currentSpeed = 0f;
            _currentVelocity = Vector3.zero;
            return;
        }

        if (!IsSoundMuted && _audioSource != null && !_audioSource.isPlaying && Time.time >= _nextAutoSoundTime)
        {
            PlaySound();
            _nextAutoSoundTime = Time.time + autoSoundInterval;
        }

        if (Input.GetKeyDown(KeyCode.V))
            PlaySound();

        if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus))
            transform.localScale *= 1.15f;
        else if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus))
            transform.localScale *= 0.87f;

        if (_style == MovementStyle.Vehicle || _style == MovementStyle.HoverVehicle)
            UpdateVehicleMovement();
        else
            UpdateOrganicMovement();

        UpdateEnvironmentReaction();
    }

    private void UpdateEnvironmentReaction()
    {
        if (_envTransform == null) return;

        float moveSpeed = (_style == MovementStyle.Vehicle || _style == MovementStyle.HoverVehicle)
            ? Mathf.Abs(_currentSpeed)
            : _currentVelocity.magnitude;
        bool isMoving = moveSpeed > 0.03f;

        // 1. Smart realistic reaction: part/clear props blocking the character or very close, and restore smoothly when clear
        Camera cam = Camera.main;
        Vector3 charCenter = transform.position + Vector3.up * 0.08f;
        Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;
        Vector3 camToChar = charCenter - camPos;
        float camToCharDist = camToChar.magnitude;
        Vector3 camToCharDir = camToCharDist > 0.001f ? (camToChar / camToCharDist) : Vector3.forward;

        for (int i = 0; i < _envProps.Count; i++)
        {
            Transform prop = _envProps[i];
            if (prop == null) continue;
            Vector3 baseRot = _envPropBaseRot[i];
            Vector3 baseScale = _envPropBaseScale[i];

            float distToChar = Vector3.Distance(prop.position, transform.position);

            // Check if this prop is blocking the camera's view of the character
            bool blockingView = false;
            if (cam != null)
            {
                Vector3 camToProp = prop.position - camPos;
                float proj = Vector3.Dot(camToProp, camToCharDir);
                if (proj > 0.05f && proj < camToCharDist + 0.05f)
                {
                    float perpDist = Vector3.Cross(camToProp, camToCharDir).magnitude;
                    if (perpDist < 0.16f && distToChar < 0.45f)
                        blockingView = true;
                }
            }

            // Don't shrink the ground/floor itself, only obstacles/trees/props above ground
            string pn = prop.name.ToLowerInvariant();
            bool isGround = pn.Contains("ground") || pn.Contains("terrain") || pn.Contains("water") || pn.Contains("road") || pn.Contains("floor") || pn.Contains("asphalt");

            if (!isGround && (blockingView || distToChar < 0.16f))
            {
                // Smoothly part/shrink obstacle out of the way so character stays clearly visible
                prop.localScale = Vector3.Lerp(prop.localScale, baseScale * 0.05f, 10f * Time.deltaTime);
                continue;
            }

            // Restore scale smoothly when character moves away
            prop.localScale = Vector3.Lerp(prop.localScale, baseScale, 7f * Time.deltaTime);

            if (isMoving && distToChar < 0.35f)
            {
                float sway = Mathf.Sin(Time.time * 10f + i) * (1f - distToChar / 0.35f) * 6f;
                prop.localRotation = Quaternion.Euler(baseRot.x + sway, baseRot.y, baseRot.z + sway * 0.5f);
            }
            else
            {
                prop.localRotation = Quaternion.Slerp(prop.localRotation, Quaternion.Euler(baseRot), 6f * Time.deltaTime);
            }
        }

        // 2. Expanding water ripple / dust / ember trail ring under the moving character
        if (_rippleRing == null && transform.parent != null)
        {
            _rippleRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _rippleRing.name = "Env_MotionRipple";
            var col = _rippleRing.GetComponent<Collider>();
            if (col != null) Destroy(col);
            _rippleRing.transform.SetParent(transform.parent, false);
            _rippleRenderer = _rippleRing.GetComponent<Renderer>();
            if (_rippleRenderer != null)
            {
                var mat = new Material(Shader.Find("Standard"));
                mat.SetFloat("_Mode", 3);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.renderQueue = 3000;
                Color rc = (characterName == "BlueWhale" || characterName == "Crocodile")
                    ? new Color(0.45f, 0.85f, 1f, 0.5f)
                    : (characterName == "Dragon" || characterName == "PhoenixBird")
                        ? new Color(1f, 0.45f, 0.1f, 0.5f)
                        : new Color(0.9f, 0.9f, 0.85f, 0.4f);
                mat.color = rc;
                _rippleRenderer.sharedMaterial = mat;
            }
        }

        if (_rippleRing != null)
        {
            if (isMoving)
            {
                _rippleTimer += Time.deltaTime * 2.2f;
                if (_rippleTimer > 1f)
                {
                    _rippleTimer = 0f;
                    _rippleRing.transform.localPosition = new Vector3(transform.localPosition.x, _baseLocalY + 0.005f, transform.localPosition.z);
                }
                float s = Mathf.Lerp(0.06f, 0.24f, _rippleTimer);
                _rippleRing.transform.localScale = new Vector3(s, 0.002f, s);
                if (_rippleRenderer != null)
                {
                    _rippleRenderer.enabled = true;
                    Color c = _rippleRenderer.sharedMaterial.color;
                    c.a = (1f - _rippleTimer) * 0.45f;
                    _rippleRenderer.sharedMaterial.color = c;
                }
            }
            else if (_rippleRenderer != null)
            {
                _rippleRenderer.enabled = false;
            }
        }
    }

    private void UpdateVehicleMovement()
    {
        float throttle = 0f;
        if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) throttle += 1f;
        if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) throttle -= 0.65f;

        float steer = 0f;
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) steer -= 1f;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) steer += 1f;

        bool isTurbo = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        float maxSpd = isTurbo ? runSpeed : walkSpeed;
        float targetSpd = throttle * maxSpd;

        float rate = Mathf.Abs(throttle) > 0.01f ? acceleration : acceleration * 0.65f;
        _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpd, rate * Time.deltaTime);

        float steerDir = _currentSpeed >= -0.02f ? 1f : -1f;
        float turnFactor = Mathf.Abs(_currentSpeed) > 0.03f ? 1.0f : 0.45f;
        if (Mathf.Abs(steer) > 0.01f)
        {
            _headingYaw += steer * steerDir * 120f * turnFactor * Time.deltaTime;
        }

        // Realistic suspension body roll & pitch
        float targetRoll = -steer * Mathf.Clamp01(Mathf.Abs(_currentSpeed) / walkSpeed) * 7f;
        float targetPitch = -throttle * 3.5f;
        _currentRoll = Mathf.Lerp(_currentRoll, targetRoll, 8f * Time.deltaTime);
        _currentPitch = Mathf.Lerp(_currentPitch, targetPitch, 8f * Time.deltaTime);
        transform.localRotation = Quaternion.Euler(_currentPitch, _headingYaw, _currentRoll);

        // Drive along local heading direction
        Vector3 localForward = Quaternion.Euler(0f, _headingYaw - modelYawOffset, 0f) * Vector3.forward;
        Vector3 nextLocalPos = transform.localPosition + localForward * (_currentSpeed * Time.deltaTime);
        nextLocalPos = ClampToEnvironment(nextLocalPos);

        if (_style == MovementStyle.HoverVehicle)
        {
            nextLocalPos.y = _baseLocalY + 0.025f + Mathf.Sin(Time.time * 3.5f) * 0.012f;
        }
        transform.localPosition = nextLocalPos;

        // Spin wheels proportionally to speed
        float wheelDeg = _currentSpeed * 950f * Time.deltaTime;
        for (int i = 0; i < _wheels.Count; i++)
        {
            if (_wheels[i] != null)
                _wheels[i].Rotate(Vector3.right, wheelDeg, Space.Self);
        }

        if (_animator != null)
        {
            float spdNorm = Mathf.Abs(_currentSpeed) / Mathf.Max(walkSpeed, 0.01f);
            _animator.speed = Mathf.Clamp(spdNorm * 1.2f, 0.1f, 2.0f);
        }
    }

    private void UpdateOrganicMovement()
    {
        float moveX = 0f;
        float moveZ = 0f;

        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) moveX -= 1f;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) moveX += 1f;
        if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) moveZ -= 1f;
        if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) moveZ += 1f;

        Vector3 inputDir = new Vector3(moveX, 0f, moveZ);
        bool isMoving = inputDir.sqrMagnitude > 0.001f;
        bool isRunning = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        Vector3 targetVel = Vector3.zero;
        if (isMoving)
        {
            inputDir.Normalize();
            Vector3 worldMoveDir = ComputeMoveDirection(inputDir);
            float speed = isRunning ? runSpeed : walkSpeed;
            targetVel = worldMoveDir * speed;

            if (worldMoveDir.sqrMagnitude > 0.001f)
            {
                Vector3 up = transform.parent != null ? transform.parent.up : Vector3.up;
                Quaternion targetRot = Quaternion.LookRotation(worldMoveDir, up) * Quaternion.Euler(0f, modelYawOffset, 0f);
                Quaternion desiredLocalRot = transform.parent != null
                    ? Quaternion.Inverse(transform.parent.rotation) * targetRot
                    : targetRot;

                // Bank into turns for flyers
                float angleDiff = Mathf.DeltaAngle(transform.localEulerAngles.y, desiredLocalRot.eulerAngles.y);
                float targetBank = _style == MovementStyle.Flyer ? Mathf.Clamp(-angleDiff * 0.45f, -22f, 22f) : 0f;
                _currentRoll = Mathf.Lerp(_currentRoll, targetBank, 6f * Time.deltaTime);

                float yaw = Mathf.LerpAngle(transform.localEulerAngles.y, desiredLocalRot.eulerAngles.y, rotationSpeed * Time.deltaTime);
                float pitch = _style == MovementStyle.Swimmer ? Mathf.Sin(Time.time * 3f) * 5f : 0f;
                transform.localRotation = Quaternion.Euler(pitch, yaw, _currentRoll);
            }
        }
        else
        {
            _currentRoll = Mathf.Lerp(_currentRoll, 0f, 6f * Time.deltaTime);
            float pitch = _style == MovementStyle.Swimmer ? Mathf.Sin(Time.time * 2f) * 4f : 0f;
            transform.localRotation = Quaternion.Euler(pitch, transform.localEulerAngles.y, _currentRoll);
        }

        _currentVelocity = Vector3.MoveTowards(_currentVelocity, targetVel, acceleration * Time.deltaTime);

        Vector3 nextLocalPos = transform.localPosition;
        if (_currentVelocity.sqrMagnitude > 0.00001f)
        {
            Vector3 localDelta = transform.parent != null
                ? transform.parent.InverseTransformDirection(_currentVelocity) * Time.deltaTime
                : _currentVelocity * Time.deltaTime;
            localDelta.y = 0f;

            nextLocalPos += localDelta;
            nextLocalPos = ClampToEnvironment(nextLocalPos);
        }

        // Jump & Natural Vertical Motion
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
        }

        float hoverY = 0f;
        if (_style == MovementStyle.Flyer)
            hoverY = 0.06f + Mathf.Sin(Time.time * 4.5f) * 0.02f;
        else if (_style == MovementStyle.Swimmer)
            hoverY = 0.03f + Mathf.Sin(Time.time * 2.5f) * 0.015f;

        nextLocalPos.y = _baseLocalY + _currentOffsetY + hoverY;
        transform.localPosition = nextLocalPos;

        // Drive Animator naturally: gentle idle when stopped, walk/run speed when moving
        if (_animator != null)
        {
            float spd = _currentVelocity.magnitude;
            if (_style == MovementStyle.Flyer || _style == MovementStyle.Swimmer)
                _animator.speed = spd > 0.02f ? (isRunning ? 1.55f : 1.1f) : 0.7f;
            else
                _animator.speed = spd > 0.02f ? (isRunning ? 1.65f : 1.0f) : 0.12f;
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
        if (IsFixed) return true;

        if (_observer != null)
        {
            return _observer.TargetStatus.Status == Status.TRACKED;
        }

        if (_renderers == null || _renderers.Length == 0) return true;
        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null && _renderers[i].enabled)
                return true;
        }
        return false;
    }
}
