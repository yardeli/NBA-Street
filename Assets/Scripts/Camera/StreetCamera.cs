using UnityEngine;

/// <summary>
/// Third-person follow camera — stays behind and above the player like a spectator
/// in the stands. Angles itself so the target hoop is always visible in frame.
/// Never goes behind the hoop or low to the ground.
/// </summary>
public class StreetCamera : MonoBehaviour
{
    [Header("Follow Target")]
    public Transform target;

    [Header("Position Settings")]
    public float followDistance = 10f;      // how far behind the player
    public float cameraHeight = 6f;         // spectator in the stands height
    public float sideOffset = 4f;           // slight side angle
    public float smoothTime = 0.25f;        // smooth follow speed

    [Header("Look Settings")]
    public float lookAheadHeight = 1.5f;    // look at player mid-body
    public float lookTowardHoopStrength = 0.3f; // how much the camera biases toward the hoop
    public float rotationSmoothTime = 0.15f;

    [Header("Zoom")]
    public float baseFOV = 60f;
    public float trickFOV = 55f;
    public float dunkFOV = 50f;
    public float fovSmoothTime = 0.3f;
    public float zoomResetDelay = 1.2f;

    [Header("Screen Shake")]
    public float shakeDecay = 8f;

    // State
    private Vector3 _velocity = Vector3.zero;
    private float _shakeIntensity;
    private float _targetFOV;
    private float _fovVelocity;
    private float _zoomResetTimer;
    private Camera _camera;
    private Vector3 _currentLookTarget;
    private Vector3 _lookVelocity;
    private Transform _targetHoop;

    void Awake()
    {
        _camera = GetComponent<Camera>();
        _targetFOV = baseFOV;
    }

    void Start()
    {
        if (_camera != null)
            _camera.fieldOfView = baseFOV;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Find the nearest hoop to know which direction to angle
        UpdateTargetHoop();

        // Auto-reset zoom
        _zoomResetTimer -= Time.deltaTime;
        if (_zoomResetTimer <= 0 && _targetFOV != baseFOV)
            _targetFOV = baseFOV;

        // Smooth FOV
        if (_camera != null)
            _camera.fieldOfView = Mathf.SmoothDamp(_camera.fieldOfView, _targetFOV, ref _fovVelocity, fovSmoothTime);

        // Calculate camera position: behind the player, angled so the hoop is visible
        Vector3 playerPos = target.position;
        Vector3 toHoop = Vector3.zero;

        if (_targetHoop != null)
        {
            toHoop = (_targetHoop.position - playerPos).normalized;
            toHoop.y = 0;
        }

        // Camera goes OPPOSITE of the hoop direction (behind the player relative to hoop)
        // This ensures the hoop is always in front/visible
        Vector3 behindDir = -toHoop;
        if (behindDir.magnitude < 0.1f)
            behindDir = -target.forward; // fallback to player forward

        // Add side offset perpendicular to the behind direction
        Vector3 sideDir = Vector3.Cross(Vector3.up, behindDir).normalized;

        Vector3 desiredPos = playerPos
            + behindDir * followDistance
            + sideDir * sideOffset
            + Vector3.up * cameraHeight;

        // Clamp: never go below spectator height
        if (desiredPos.y < 4f) desiredPos.y = 4f;

        // Smooth follow
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, smoothTime);

        // Screen shake
        if (_shakeIntensity > 0.01f)
        {
            transform.position += Random.insideUnitSphere * _shakeIntensity;
            _shakeIntensity *= 1f - (shakeDecay * Time.deltaTime);
            if (_shakeIntensity < 0.01f) _shakeIntensity = 0f;
        }

        // Look target: blend between player and hoop so hoop stays in frame
        Vector3 playerLook = playerPos + Vector3.up * lookAheadHeight;
        Vector3 hoopLook = _targetHoop != null ? _targetHoop.position : playerLook;
        Vector3 lookTarget = Vector3.Lerp(playerLook, hoopLook, lookTowardHoopStrength);

        _currentLookTarget = Vector3.SmoothDamp(_currentLookTarget, lookTarget, ref _lookVelocity, rotationSmoothTime);
        transform.rotation = Quaternion.LookRotation(_currentLookTarget - transform.position);
    }

    void UpdateTargetHoop()
    {
        // Find nearest hoop by checking GameManager baskets
        var gm = GameManager.Instance;
        if (gm == null) return;

        float distL = gm.leftBasket != null ? Vector3.Distance(target.position, gm.leftBasket.position) : 999f;
        float distR = gm.rightBasket != null ? Vector3.Distance(target.position, gm.rightBasket.position) : 999f;

        _targetHoop = distL < distR ? gm.leftBasket : gm.rightBasket;
    }

    // ─── PUBLIC API ───

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        _velocity = Vector3.zero;
        _lookVelocity = Vector3.zero;
        if (newTarget != null)
            _currentLookTarget = newTarget.position + Vector3.up * lookAheadHeight;
    }

    public void TriggerTrickZoom()
    {
        _targetFOV = trickFOV;
        _zoomResetTimer = zoomResetDelay;
    }

    public void TriggerDunkZoom()
    {
        _targetFOV = dunkFOV;
        _zoomResetTimer = zoomResetDelay * 1.5f;
    }

    public void TriggerFastBreakZoom()
    {
        _targetFOV = baseFOV + 8f;
        _zoomResetTimer = zoomResetDelay;
    }

    public void ResetZoom()
    {
        _targetFOV = baseFOV;
        _zoomResetTimer = 0f;
    }

    public void Shake(float intensity)
    {
        _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
    }

    // Keep for compatibility — no longer needed with auto-hoop tracking
    public void SwingSide(int side) { }
}
