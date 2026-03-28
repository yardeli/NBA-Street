using UnityEngine;

/// <summary>
/// Handles procedural animations for characters.
/// Stores initial bone rotations so it works with both primitives and real skeletal models.
/// </summary>
public class PlayerAnimator : MonoBehaviour
{
    [Header("References")]
    public Transform modelRoot;        // the visual child object
    public Transform headTransform;
    public Transform leftArm;
    public Transform rightArm;
    public Transform leftLeg;
    public Transform rightLeg;
    public Transform bodyTransform;

    [Header("Settings")]
    public float bobAmplitude = 0.03f;
    public float bobFrequency = 8f;
    public float runBobMultiplier = 1.5f;
    public float dribbleBobFrequency = 4f;
    public float limbSwingAmount = 20f;

    [Header("Animator")]
    public bool useAnimator = true; // if true, drives a Unity Animator instead of procedural

    // State
    private float _speed;
    private bool _isDribbling;
    private bool _isSprinting;
    private bool _isJumping;
    private bool _isDunking;
    private bool _isShootingAnim;
    private float _bobTimer;
    private bool _isShooting;
    private float _shootTimer;
    private ShotType _currentShotType;
    private Animator _animator;
    private bool _hasAnimator;

    // Animator parameter hashes (cached for performance)
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsSprintingHash = Animator.StringToHash("IsSprinting");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int IsJumpingHash = Animator.StringToHash("IsJumping");
    private static readonly int IsDunkingHash = Animator.StringToHash("IsDunking");
    private static readonly int IsShootingHash = Animator.StringToHash("IsShooting");

    // Initial bone rotations (captured at start, used as baseline)
    private Quaternion _initLeftArm, _initRightArm;
    private Quaternion _initLeftLeg, _initRightLeg;
    private Quaternion _initBody, _initHead;
    private Vector3 _initBodyPos;
    private Vector3 _initModelRootPos;
    private bool _initialized;

    void Start()
    {
        CaptureInitialPose();

        // Find Animator component (on this object or children)
        _animator = GetComponentInChildren<Animator>(true);
        if (_animator == null)
        {
            // Also check parent
            _animator = GetComponentInParent<Animator>();
        }

        _hasAnimator = _animator != null && _animator.runtimeAnimatorController != null;

        if (_hasAnimator)
            Debug.Log($"PlayerAnimator: Animator FOUND on '{_animator.gameObject.name}' with controller '{_animator.runtimeAnimatorController.name}'");
        else if (_animator != null)
            Debug.LogWarning($"PlayerAnimator: Animator on '{_animator.gameObject.name}' but NO controller assigned!");
        else
            Debug.LogWarning($"PlayerAnimator: NO Animator found on {gameObject.name} or children!");
    }

    void CaptureInitialPose()
    {
        if (_initialized) return;

        if (leftArm != null) _initLeftArm = leftArm.localRotation;
        if (rightArm != null) _initRightArm = rightArm.localRotation;
        if (leftLeg != null) _initLeftLeg = leftLeg.localRotation;
        if (rightLeg != null) _initRightLeg = rightLeg.localRotation;
        if (bodyTransform != null)
        {
            _initBody = bodyTransform.localRotation;
            _initBodyPos = bodyTransform.localPosition;
        }
        if (headTransform != null) _initHead = headTransform.localRotation;
        if (modelRoot != null) _initModelRootPos = modelRoot.localPosition;

        _initialized = true;
    }

    void Update()
    {
        if (!_initialized) CaptureInitialPose();
        _bobTimer += Time.deltaTime;

        // Drive Unity Animator if available
        if (_hasAnimator && useAnimator)
        {
            _animator.SetFloat(SpeedHash, _speed);
            _animator.SetBool(IsSprintingHash, _isSprinting);
            _animator.SetBool(IsJumpingHash, _isJumping);
            _animator.SetBool(IsGroundedHash, !_isJumping);
            _animator.SetBool(IsDunkingHash, _isDunking);
            _animator.SetBool(IsShootingHash, _isShootingAnim);
        }

        // Always run procedural animation for tricks/shots/dribble overlay
        UpdateProceduralAnimation();
    }

    void LateUpdate()
    {
        // After the Animator applies bone transforms, clamp the model so it never
        // sinks below its initial position. The shoot animation's knee bend
        // moves the hips/root bone downward — we counteract that here.
        if (_hasAnimator && modelRoot != null && (_isShootingAnim || _isDribbling))
        {
            Vector3 modelPos = modelRoot.localPosition;
            if (modelPos.y < _initModelRootPos.y)
            {
                modelPos.y = _initModelRootPos.y;
                modelRoot.localPosition = modelPos;
            }
        }

        // Also clamp the CharacterModel child if it drifts down
        if (_hasAnimator && _animator != null && (_isShootingAnim))
        {
            Vector3 animPos = _animator.transform.localPosition;
            if (animPos.y < 0)
            {
                animPos.y = 0;
                _animator.transform.localPosition = animPos;
            }
        }
    }

    void UpdateProceduralAnimation()
    {
        if (modelRoot == null) return;

        // Body bob — subtle vertical bounce when moving
        if (bodyTransform != null)
        {
            float bobAmount = _speed > 0.1f ? bobAmplitude * (1f + _speed * runBobMultiplier) : bobAmplitude * 0.2f;
            float freq = _isDribbling ? dribbleBobFrequency : bobFrequency;
            float yOffset = Mathf.Sin(_bobTimer * freq) * bobAmount;
            bodyTransform.localPosition = _initBodyPos + Vector3.up * yOffset;
        }

        // Limb swing — apply RELATIVE to the initial pose, not absolute
        if (_speed > 0.1f)
        {
            float swing = Mathf.Sin(_bobTimer * bobFrequency) * limbSwingAmount * _speed;

            if (leftArm != null)
                leftArm.localRotation = _initLeftArm * Quaternion.Euler(swing, 0, 0);
            if (rightArm != null)
                rightArm.localRotation = _initRightArm * Quaternion.Euler(-swing, 0, 0);
            if (leftLeg != null)
                leftLeg.localRotation = _initLeftLeg * Quaternion.Euler(-swing * 0.7f, 0, 0);
            if (rightLeg != null)
                rightLeg.localRotation = _initRightLeg * Quaternion.Euler(swing * 0.7f, 0, 0);
        }
        else
        {
            // Idle — return to rest pose with subtle sway
            float sway = Mathf.Sin(_bobTimer * 2f) * 3f;
            if (leftArm != null)
                leftArm.localRotation = _initLeftArm * Quaternion.Euler(0, 0, -sway);
            if (rightArm != null)
                rightArm.localRotation = _initRightArm * Quaternion.Euler(0, 0, sway);
            if (leftLeg != null)
                leftLeg.localRotation = _initLeftLeg;
            if (rightLeg != null)
                rightLeg.localRotation = _initRightLeg;
        }

        // Dribbling hand motion — relative to rest pose
        if (_isDribbling && rightArm != null)
        {
            float dribble = Mathf.Sin(_bobTimer * dribbleBobFrequency * 2f) * 15f;
            rightArm.localRotation = _initRightArm * Quaternion.Euler(dribble + 20f, 0, 0);
        }

        // Shot animation
        if (_isShooting)
        {
            _shootTimer += Time.deltaTime;
            HandleShotAnimation();
        }
    }

    void HandleShotAnimation()
    {
        float t = _shootTimer;

        switch (_currentShotType)
        {
            case ShotType.JumpShot:
                if (rightArm != null)
                    rightArm.localRotation = _initRightArm * Quaternion.Euler(-120f * Mathf.Clamp01(t * 3f), 0, 0);
                if (leftArm != null)
                    leftArm.localRotation = _initLeftArm * Quaternion.Euler(-100f * Mathf.Clamp01(t * 3f), 0, 0);
                break;

            case ShotType.Layup:
                if (rightArm != null)
                    rightArm.localRotation = _initRightArm * Quaternion.Euler(-140f * Mathf.Clamp01(t * 2.5f), 0, 0);
                break;

            case ShotType.Dunk:
                float dunkPhase = t * 2f;
                float angle = dunkPhase < 0.5f
                    ? Mathf.Lerp(0, -150f, dunkPhase * 2f)
                    : Mathf.Lerp(-150f, -60f, (dunkPhase - 0.5f) * 2f);
                if (rightArm != null)
                    rightArm.localRotation = _initRightArm * Quaternion.Euler(angle, 0, 0);
                if (leftArm != null)
                    leftArm.localRotation = _initLeftArm * Quaternion.Euler(angle * 0.6f, 0, 0);
                break;
        }

        if (t > 1f)
        {
            _isShooting = false;
            _shootTimer = 0f;
        }
    }

    // ─── PUBLIC API (called by PlayerController) ───

    public void SetSpeed(float normalizedSpeed)
    {
        _speed = normalizedSpeed;
    }

    public void SetSprinting(bool sprinting)
    {
        _isSprinting = sprinting;
    }

    public void SetJumping(bool jumping)
    {
        _isJumping = jumping;
    }

    public void SetDunking(bool dunking)
    {
        _isDunking = dunking;
        Debug.Log($"SetDunking({dunking}) — hasAnimator={_hasAnimator}");
    }

    public void SetShootingAnim(bool shooting)
    {
        _isShootingAnim = shooting;
        Debug.Log($"SetShootingAnim({shooting}) — hasAnimator={_hasAnimator}");
    }

    public void SetDribbling(bool dribbling)
    {
        _isDribbling = dribbling;
    }

    public void TriggerShot(ShotType type)
    {
        _isShooting = true;
        _shootTimer = 0f;
        _currentShotType = type;
    }

    public void TriggerPass()
    {
        if (rightArm != null)
            StartCoroutine(QuickBoneAction(rightArm, _initRightArm, Quaternion.Euler(-60f, 0, 0), 0.3f));
    }

    public void TriggerSteal()
    {
        if (rightArm != null)
            StartCoroutine(QuickBoneAction(rightArm, _initRightArm, Quaternion.Euler(-30f, -60f, 0), 0.25f));
    }

    public void TriggerBlock()
    {
        if (rightArm != null)
            rightArm.localRotation = _initRightArm * Quaternion.Euler(-150f, 0, 0);
        if (leftArm != null)
            leftArm.localRotation = _initLeftArm * Quaternion.Euler(-150f, 0, 0);
    }

    public void TriggerTrickCounter()
    {
        StartCoroutine(CelebrationPose());
    }

    public void TriggerAnkleBreak()
    {
        StartCoroutine(StumbleAnimation());
    }

    public void TriggerCelebration()
    {
        StartCoroutine(CelebrationPose());
    }

    public void TriggerTrickAnimation(string trickName)
    {
        StartCoroutine(TrickMove(trickName));
    }

    // ─── COROUTINE ANIMATIONS (all relative to initial pose) ───

    System.Collections.IEnumerator QuickBoneAction(Transform bone, Quaternion initRot, Quaternion deltaRot, float duration)
    {
        float t = 0;
        while (t < duration)
        {
            t += Time.deltaTime;
            float blend = Mathf.Sin(t / duration * Mathf.PI);
            bone.localRotation = initRot * Quaternion.Slerp(Quaternion.identity, deltaRot, blend);
            yield return null;
        }
        bone.localRotation = initRot;
    }

    System.Collections.IEnumerator StumbleAnimation()
    {
        float t = 0;
        Quaternion initBody = bodyTransform != null ? _initBody : Quaternion.identity;
        while (t < 0.8f)
        {
            t += Time.deltaTime;
            float lean = Mathf.Sin(t / 0.8f * Mathf.PI) * 15f;
            if (bodyTransform != null)
                bodyTransform.localRotation = initBody * Quaternion.Euler(0, 0, lean);
            yield return null;
        }
        if (bodyTransform != null)
            bodyTransform.localRotation = initBody;
    }

    System.Collections.IEnumerator CelebrationPose()
    {
        if (rightArm != null)
            rightArm.localRotation = _initRightArm * Quaternion.Euler(-150f, 0, 20f);
        if (leftArm != null)
            leftArm.localRotation = _initLeftArm * Quaternion.Euler(-150f, 0, -20f);
        yield return new WaitForSeconds(1f);
        if (rightArm != null) rightArm.localRotation = _initRightArm;
        if (leftArm != null) leftArm.localRotation = _initLeftArm;
    }

    System.Collections.IEnumerator TrickMove(string trickName)
    {
        float duration = 0.45f;
        float t = 0;
        string lower = trickName.ToLower();

        if (lower.Contains("spin") && modelRoot != null)
        {
            // Full 360 spin — NBA Street signature
            Quaternion startRot = modelRoot.localRotation;
            while (t < duration)
            {
                t += Time.deltaTime;
                float ease = Mathf.SmoothStep(0, 1, t / duration);
                modelRoot.localRotation = startRot * Quaternion.Euler(0, 360f * ease, 0);
                yield return null;
            }
            modelRoot.localRotation = startRot;
        }
        else if ((lower.Contains("crossover") || lower.Contains("killer")) && modelRoot != null)
        {
            // Quick side-to-side juke
            Vector3 startPos = modelRoot.localPosition;
            float shiftAmount = lower.Contains("killer") ? 0.45f : 0.3f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float shift = Mathf.Sin(t / duration * Mathf.PI * 2f) * shiftAmount;
                float dip = -Mathf.Abs(Mathf.Sin(t / duration * Mathf.PI)) * 0.08f;
                modelRoot.localPosition = startPos + Vector3.right * shift + Vector3.up * dip;
                if (bodyTransform != null)
                    bodyTransform.localRotation = _initBody * Quaternion.Euler(0, shift * 30f, shift * -15f);
                yield return null;
            }
            modelRoot.localPosition = startPos;
            if (bodyTransform != null) bodyTransform.localRotation = _initBody;
        }
        else if (lower.Contains("behind") && rightArm != null)
        {
            // Behind the back — arm swings around
            while (t < duration)
            {
                t += Time.deltaTime;
                float angle = Mathf.Sin(t / duration * Mathf.PI) * 140f;
                rightArm.localRotation = _initRightArm * Quaternion.Euler(0, angle, 0);
                if (bodyTransform != null)
                    bodyTransform.localRotation = _initBody * Quaternion.Euler(0, angle * 0.15f, 0);
                yield return null;
            }
            rightArm.localRotation = _initRightArm;
            if (bodyTransform != null) bodyTransform.localRotation = _initBody;
        }
        else if (lower.Contains("through") || lower.Contains("legs"))
        {
            // Through the legs — body dip with leg kick
            if (modelRoot != null)
            {
                Vector3 startPos = modelRoot.localPosition;
                while (t < duration)
                {
                    t += Time.deltaTime;
                    float dip = Mathf.Sin(t / duration * Mathf.PI) * 0.15f;
                    modelRoot.localPosition = startPos + Vector3.down * dip;
                    if (rightLeg != null)
                        rightLeg.localRotation = _initRightLeg * Quaternion.Euler(-dip * 200f, 0, dip * 100f);
                    yield return null;
                }
                modelRoot.localPosition = startPos;
                if (rightLeg != null) rightLeg.localRotation = _initRightLeg;
            }
        }
        else if (lower.Contains("shamgod") && modelRoot != null)
        {
            // Shamgod — quick fake one way, snap back the other
            Vector3 startPos = modelRoot.localPosition;
            while (t < duration)
            {
                t += Time.deltaTime;
                float phase = t / duration;
                float shift;
                if (phase < 0.4f) shift = Mathf.Lerp(0, 0.4f, phase / 0.4f);
                else shift = Mathf.Lerp(0.4f, -0.3f, (phase - 0.4f) / 0.6f);
                modelRoot.localPosition = startPos + Vector3.right * shift;
                if (bodyTransform != null)
                    bodyTransform.localRotation = _initBody * Quaternion.Euler(0, 0, shift * -25f);
                yield return null;
            }
            modelRoot.localPosition = startPos;
            if (bodyTransform != null) bodyTransform.localRotation = _initBody;
        }
        else if (lower.Contains("hesitation") || lower.Contains("stutter"))
        {
            // Hesitation/stutter — quick forward-back fake
            if (modelRoot != null)
            {
                Vector3 startPos = modelRoot.localPosition;
                while (t < duration * 0.8f) // shorter duration
                {
                    t += Time.deltaTime;
                    float fake = Mathf.Sin(t / (duration * 0.8f) * Mathf.PI * 3f) * 0.12f;
                    modelRoot.localPosition = startPos + modelRoot.forward * fake;
                    yield return null;
                }
                modelRoot.localPosition = startPos;
            }
        }
        else if (lower.Contains("double") || lower.Contains("back"))
        {
            // Double back — two quick direction changes
            if (modelRoot != null)
            {
                Vector3 startPos = modelRoot.localPosition;
                while (t < duration)
                {
                    t += Time.deltaTime;
                    float shift = Mathf.Sin(t / duration * Mathf.PI * 4f) * 0.2f;
                    modelRoot.localPosition = startPos + Vector3.right * shift;
                    yield return null;
                }
                modelRoot.localPosition = startPos;
            }
        }
        else if (modelRoot != null)
        {
            // Generic trick — bob and weave
            Vector3 startPos = modelRoot.localPosition;
            while (t < duration)
            {
                t += Time.deltaTime;
                float bob = Mathf.Sin(t / duration * Mathf.PI * 3f) * 0.12f;
                float sway = Mathf.Cos(t / duration * Mathf.PI * 2f) * 0.1f;
                modelRoot.localPosition = startPos + Vector3.up * bob + Vector3.right * sway;
                yield return null;
            }
            modelRoot.localPosition = startPos;
        }
    }
}
