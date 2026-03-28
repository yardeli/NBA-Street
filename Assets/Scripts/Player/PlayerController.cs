using UnityEngine;

/// <summary>
/// Core player movement and action controller.
/// Handles both offense (ball handler) and defense states.
/// Input is fed externally by HumanInput or AIController.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    public PlayerStats stats;
    public Transform ballHoldPoint;     // where the ball sits when dribbling
    public Transform shootPoint;        // where the ball releases from on a shot
    public Transform modelRoot;         // child object holding the visual model

    [Header("Movement Tuning")]
    public float baseMoveSpeed = 8.5f;           // faster base for arcade feel
    public float sprintMultiplier = 1.6f;        // more noticeable turbo boost
    public float acceleration = 45f;             // snappy acceleration — instant response
    public float deceleration = 40f;             // quick stops for jukes
    public float rotationSpeed = 20f;            // tighter turning

    [Header("Turbo")]
    public float maxTurbo = 100f;
    public float turboDrainRate = 25f;           // slower drain — turbo is fun, let them use it
    public float turboRegenRate = 20f;           // faster regen for aggressive play
    public float turboRegenDelay = 0.3f;         // shorter delay before regen kicks in

    [Header("Shooting")]
    public float shotPowerMin = 8f;
    public float shotPowerMax = 14f;
    public float dunkRange = 4.5f;               // wider dunk range — dunks are the highlight
    public float layupRange = 6.5f;              // wider layup zone
    public float shotTimingWindow = 0.3f;

    [Header("Passing")]
    public float passSpeed = 22f;                // faster passes for arcade tempo
    public float passSearchRadius = 20f;         // wider search — always find a teammate
    public float passSearchAngle = 120f;         // wider angle for forgiving passes

    [Header("Defense")]
    public float stealRange = 2.5f;              // wider steal range for street ball
    public float stealCooldown = 0.6f;           // faster steal recovery
    public float blockJumpHeight = 3.0f;         // higher blocks — more dramatic
    public float blockDuration = 0.5f;
    public float blockCooldown = 1.2f;           // longer block cooldown to prevent spam

    // ── State ──
    [HideInInspector] public bool hasBall;
    [HideInInspector] public bool isSprinting;
    [HideInInspector] public bool isPerformingAction; // locked during tricks, shots, etc.
    [HideInInspector] public int teamIndex; // 0 or 1
    [HideInInspector] public bool isHumanControlled;

    // Turbo state
    public float CurrentTurbo { get; private set; }
    public float TurboPercent => CurrentTurbo / maxTurbo;

    // Movement input (set by HumanInput or AIController)
    [HideInInspector] public Vector3 moveInput;
    [HideInInspector] public bool sprintInput;
    [HideInInspector] public bool shootInput;
    [HideInInspector] public bool dunkInput;
    [HideInInspector] public bool passInput;
    [HideInInspector] public bool trickInput;
    [HideInInspector] public bool blockStealInput;
    [HideInInspector] public bool switchInput;
    [HideInInspector] public bool gamebreakerInput;

    // Internal
    private CharacterController _cc;
    private Vector3 _currentVelocity;
    private float _verticalVelocity;
    private float _turboRegenTimer;
    private float _stealCooldownTimer;
    private float _blockCooldownTimer;
    private float _actionTimer;
    private bool _isBlocking;
    private bool _isJumping;
    private float _gravity = -20f;
    private float _jumpVelocity;
    private float _lockedY = -999f; // when set, player can't go below this Y

    // Cached references set by GameManager
    [HideInInspector] public BallController ball;
    [HideInInspector] public GameManager gameManager;
    [HideInInspector] public TrickSystem trickSystem;
    [HideInInspector] public Transform targetBasket; // the basket we're attacking

    // Animation
    private PlayerAnimator _animator;

    void Awake()
    {
        _cc = GetComponent<CharacterController>();
        _animator = GetComponent<PlayerAnimator>();
        CurrentTurbo = maxTurbo;
    }

    void Update()
    {
        if (gameManager != null && !gameManager.isPlaying) return;

        UpdateTimers();
        HandleMovement();
        HandleActions();
        ApplyGravity();

        // Lock Y position during shots — never sink into floor
        if (_lockedY > -900f && transform.position.y < _lockedY)
        {
            Vector3 pos = transform.position;
            pos.y = _lockedY;
            transform.position = pos;
        }
    }

    void UpdateTimers()
    {
        float dt = Time.deltaTime;

        if (_stealCooldownTimer > 0) _stealCooldownTimer -= dt;
        if (_blockCooldownTimer > 0) _blockCooldownTimer -= dt;
        if (_actionTimer > 0)
        {
            _actionTimer -= dt;
            if (_actionTimer <= 0) isPerformingAction = false;
        }

        // Turbo regen — only when NOT sprinting
        if (!isSprinting)
        {
            _turboRegenTimer -= dt;
            if (_turboRegenTimer <= 0)
                CurrentTurbo = Mathf.Min(maxTurbo, CurrentTurbo + turboRegenRate * dt);
        }
    }

    void HandleMovement()
    {
        if (isPerformingAction || !_cc.enabled) return;

        float targetSpeed = baseMoveSpeed;
        if (stats != null)
            targetSpeed *= stats.MoveSpeedMultiplier;

        // Sprint
        isSprinting = sprintInput && CurrentTurbo > 0 && moveInput.magnitude > 0.1f;
        if (isSprinting)
        {
            targetSpeed *= sprintMultiplier;
            CurrentTurbo -= turboDrainRate * Time.deltaTime;
            _turboRegenTimer = turboRegenDelay;
            if (CurrentTurbo < 0) CurrentTurbo = 0;
        }

        // Dead zone — kill any tiny residual input
        Vector3 input = moveInput;
        if (input.magnitude < 0.15f)
            input = Vector3.zero;

        // Calculate desired velocity — instant stop when no input (no sliding)
        if (input.magnitude > 0f)
        {
            Vector3 desiredVelocity = input.normalized * targetSpeed;
            _currentVelocity = desiredVelocity; // instant — no smoothing, no sliding
        }
        else
        {
            _currentVelocity = Vector3.zero;
        }

        // Move
        Vector3 motion = _currentVelocity * Time.deltaTime;
        motion.y = _verticalVelocity * Time.deltaTime;
        _cc.Move(motion);

        // Rotate toward movement direction
        if (_currentVelocity.magnitude > 0.5f)
        {
            Quaternion targetRot = Quaternion.LookRotation(new Vector3(_currentVelocity.x, 0, _currentVelocity.z));
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        // Animation
        if (_animator != null)
        {
            _animator.SetSpeed(_currentVelocity.magnitude / (baseMoveSpeed * sprintMultiplier));
            _animator.SetSprinting(isSprinting);
            _animator.SetDribbling(hasBall);
        }
    }

    void HandleActions()
    {
        if (isPerformingAction) return;

        if (hasBall)
        {
            HandleOffenseActions();
        }
        else
        {
            HandleDefenseActions();
        }
    }

    void HandleOffenseActions()
    {
        // Jump Shot (Space)
        if (shootInput)
        {
            shootInput = false;
            AttemptShot(false);
        }

        // Dunk (U)
        if (dunkInput)
        {
            dunkInput = false;
            AttemptShot(true);
        }

        // Pass
        if (passInput)
        {
            passInput = false;
            AttemptPass();
        }

        // Trick move — NBA Street style: tricks near defenders cause ankle breakers
        if (trickInput)
        {
            trickInput = false;
            if (trickSystem != null)
            {
                trickSystem.AttemptTrick(this, isSprinting, moveInput);

                // Check for ankle breaker — if defender is close during trick
                var allPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
                foreach (var p in allPlayers)
                {
                    if (p.teamIndex == teamIndex || p.isPerformingAction) continue;
                    float dist = Vector3.Distance(transform.position, p.transform.position);
                    if (dist < 2.5f)
                    {
                        float trickStat = stats != null ? stats.trickiness / 10f : 0.5f;
                        float handleStat = stats != null ? stats.handling / 10f : 0.5f;
                        float ankleChance = (trickStat + handleStat) * 0.25f; // up to 50%
                        if (isSprinting) ankleChance += 0.1f; // turbo tricks are nastier

                        if (Random.value < ankleChance)
                        {
                            p.TriggerStumble();
                            if (trickSystem != null)
                                trickSystem.AwardPoints(this, 5000, "ANKLE BREAKER!");

                            // Freeze frame + camera shake for drama
                            var vfx = FindAnyObjectByType<VFXManager>();
                            if (vfx != null)
                                vfx.TriggerAnkleBreaker(p.transform.position);
                            var cam = FindAnyObjectByType<StreetCamera>();
                            if (cam != null) cam.Shake(0.5f);
                        }
                        break; // only one ankle break per trick
                    }
                }
            }
        }

        // Gamebreaker activation
        if (gamebreakerInput)
        {
            gamebreakerInput = false;
            if (gameManager != null)
                gameManager.AttemptGamebreaker(teamIndex);
        }
    }

    void HandleDefenseActions()
    {
        // Steal
        if (blockStealInput && !isSprinting)
        {
            blockStealInput = false;
            AttemptSteal();
        }

        // Block
        if (shootInput)
        {
            shootInput = false;
            AttemptBlock();
        }

        // Trick counter (turbo + steal)
        if (blockStealInput && isSprinting)
        {
            blockStealInput = false;
            AttemptTrickCounter();
        }

        // Switch player
        if (switchInput)
        {
            switchInput = false;
            if (gameManager != null)
                gameManager.SwitchControlledPlayer(teamIndex);
        }
    }

    // ─── OFFENSE ACTIONS ───

    void AttemptShot(bool forceDunk = false)
    {
        if (ball == null || !hasBall) return;

        // Always target the NEAREST hoop
        Transform nearestBasket = FindNearestBasket();
        if (nearestBasket != null)
            targetBasket = nearestBasket;

        // Face the torus immediately
        Vector3 torusPos = GetRimWorldPosition();
        Vector3 lookDir = (torusPos - transform.position);
        lookDir.y = 0;
        if (lookDir.magnitude > 0.1f)
            transform.rotation = Quaternion.LookRotation(lookDir);

        ShotType shotType;
        if (forceDunk)
            shotType = ShotType.Dunk;
        else
            shotType = ShotType.JumpShot;

        isPerformingAction = true;

        if (shotType == ShotType.Dunk)
        {
            _actionTimer = 2.0f;
            if (_animator != null)
            {
                _animator.SetDunking(true);
                _animator.TriggerShot(shotType);
            }
            StartCoroutine(DunkTowardRim());
        }
        else
        {
            // Jump shot — face torus, lock Y, hold 1 second, release
            _lockedY = transform.position.y; // lock floor position
            _actionTimer = 1.5f;
            if (_animator != null)
            {
                _animator.SetShootingAnim(true);
                _animator.TriggerShot(shotType);
            }
            StartCoroutine(DelayedShotRelease(shotType, 1.0f));
            StartCoroutine(EndShootAnimation(1.3f));
        }
    }

    /// <summary>
    /// Find the nearest basketball hoop in the scene.
    /// </summary>
    Transform FindNearestBasket()
    {
        Transform nearest = null;
        float nearestDist = float.MaxValue;

        // Check GameManager baskets
        if (gameManager != null)
        {
            if (gameManager.leftBasket != null)
            {
                float d = Vector3.Distance(transform.position, gameManager.leftBasket.position);
                if (d < nearestDist) { nearestDist = d; nearest = gameManager.leftBasket; }
            }
            if (gameManager.rightBasket != null)
            {
                float d = Vector3.Distance(transform.position, gameManager.rightBasket.position);
                if (d < nearestDist) { nearestDist = d; nearest = gameManager.rightBasket; }
            }
        }

        return nearest ?? targetBasket;
    }

    /// <summary>
    /// Find the actual world position of the rim/torus on the target basket.
    /// </summary>
    Vector3 GetRimWorldPosition()
    {
        if (targetBasket == null) return transform.position + Vector3.up * 3f;

        // Look for Torus first (the actual hoop ring), then Rim as fallback
        Transform target = FindChildDeep(targetBasket, "Torus");
        if (target == null) target = FindChildDeep(targetBasket, "torus");
        if (target == null) target = targetBasket.Find("Rim");
        if (target != null)
            return target.position;

        // Fallback
        float scale = targetBasket.lossyScale.y;
        return targetBasket.position + Vector3.up * (3.05f * scale);
    }

    Transform FindChildDeep(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform child in parent)
        {
            Transform found = FindChildDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    /// <summary>
    /// Dunk: single fluid parabolic arc from current position to the rim.
    /// Player is launched like a projectile — one smooth curve, not two phases.
    /// Dunk animation plays during the entire airborne arc.
    /// </summary>
    System.Collections.IEnumerator DunkTowardRim()
    {
        // Find nearest basket
        Transform nearestBasket = FindNearestBasket();
        if (nearestBasket != null) targetBasket = nearestBasket;
        if (targetBasket == null) yield break;

        // Find the right hand bone to attach the ball to during the dunk
        Transform handBone = null;
        if (_animator != null && _animator.modelRoot != null)
        {
            Transform model = _animator.modelRoot;
            // Search for hand/wrist bones
            handBone = FindChildDeep(model, "RightHand");
            if (handBone == null) handBone = FindChildDeep(model, "r_hand_JNT");
            if (handBone == null) handBone = FindChildDeep(model, "RightForeArm");
        }

        // Attach ball to hand during dunk
        bool ballAttachedToHand = false;
        if (ball != null && handBone != null)
        {
            ball.transform.SetParent(handBone);
            ball.transform.localPosition = new Vector3(0, 0.1f, 0);
            ball.transform.localScale = Vector3.one * 0.4f; // scale relative to hand
            ballAttachedToHand = true;
        }

        Vector3 rimPos = GetRimWorldPosition();
        // Lower the dunk target by 3.5 feet (1.067m) so player dunks at rim level
        rimPos.y -= 1.067f;
        Vector3 startPos = transform.position;
        float startY = startPos.y;

        // Face the rim immediately
        Vector3 faceDir = (rimPos - startPos);
        faceDir.y = 0;
        if (faceDir.magnitude > 0.1f)
            transform.rotation = Quaternion.LookRotation(faceDir);

        _cc.enabled = false;

        // Arc parameters
        float arcDuration = 0.9f; // total flight time
        float arcPeakHeight = rimPos.y + 0.3f; // peak slightly above dunk point
        // Control point for quadratic bezier — midpoint horizontally, peak height vertically
        Vector3 midPoint = (startPos + rimPos) * 0.5f;
        midPoint.y = arcPeakHeight;

        float t = 0;
        while (t < arcDuration)
        {
            t += Time.deltaTime;
            float progress = Mathf.Clamp01(t / arcDuration);

            // Quadratic bezier: B(t) = (1-t)^2 * P0 + 2(1-t)t * P1 + t^2 * P2
            float oneMinusT = 1f - progress;
            Vector3 pos = oneMinusT * oneMinusT * startPos
                        + 2f * oneMinusT * progress * midPoint
                        + progress * progress * rimPos;

            transform.position = pos;

            // Face movement direction along the arc
            if (progress < 0.95f)
            {
                // Derivative of bezier for tangent direction
                Vector3 tangent = 2f * oneMinusT * (midPoint - startPos)
                                + 2f * progress * (rimPos - midPoint);
                tangent.y = 0; // keep facing horizontal
                if (tangent.magnitude > 0.1f)
                    transform.rotation = Quaternion.LookRotation(tangent);
            }

            yield return null;
        }

        // Arrived at rim — detach ball from hand and slam it
        transform.position = rimPos;
        if (ball != null)
        {
            // Detach from hand
            if (ballAttachedToHand)
            {
                ball.transform.SetParent(null);
                ball.transform.localScale = Vector3.one; // reset scale
            }
            ball.Shoot(this, targetBasket, ShotType.Dunk, true);
            hasBall = false;
        }

        var cam = FindAnyObjectByType<StreetCamera>();
        if (cam != null)
        {
            cam.TriggerDunkZoom();
            cam.Shake(0.5f);
        }
        var vfx = FindAnyObjectByType<VFXManager>();
        if (vfx != null) vfx.TriggerDunkEffects(rimPos);

        // HANG on the rim for 3 seconds — frozen in midair
        float hangTime = 3f;
        t = 0;
        while (t < hangTime)
        {
            t += Time.deltaTime;
            transform.position = rimPos; // stay locked at rim
            yield return null;
        }

        // Fall straight down with gravity acceleration
        Vector3 peakPos = transform.position;
        Vector3 landPos = new Vector3(peakPos.x, startY, peakPos.z);
        t = 0;
        float fallDuration = 0.45f;
        while (t < fallDuration)
        {
            t += Time.deltaTime;
            float fallProgress = (t / fallDuration) * (t / fallDuration); // quadratic = gravity
            transform.position = Vector3.Lerp(peakPos, landPos, fallProgress);
            yield return null;
        }

        transform.position = landPos;
        _cc.enabled = true;

        // Safety: make sure ball isn't still parented to hand
        if (ball != null && ball.transform.parent != null)
        {
            ball.transform.SetParent(null);
            ball.transform.localScale = Vector3.one;
        }

        if (_animator != null)
            _animator.SetDunking(false);

        isPerformingAction = false;
    }

    System.Collections.IEnumerator EndShootAnimation(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (_animator != null)
            _animator.SetShootingAnim(false);
        _lockedY = -999f; // unlock Y
    }

    System.Collections.IEnumerator DelayedShotRelease(ShotType shotType, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (ball == null) yield break;

        // Re-find nearest basket at release time (works for both hoops)
        Transform nearestBasket = FindNearestBasket();
        if (nearestBasket != null)
            targetBasket = nearestBasket;

        // Calculate shot success
        float accuracy = stats != null ? stats.ShotAccuracy : 0.5f;
        float distToBasket = targetBasket != null
            ? Vector3.Distance(transform.position, targetBasket.position)
            : 10f;

        // NBA Street style — dunks almost always score, jump shots reward stats
        float dunkStat = stats != null ? stats.dunking / 10f : 0.5f;
        float successChance = shotType switch
        {
            ShotType.Dunk => 0.92f + dunkStat * 0.08f, // 92-100% — dunks are king
            ShotType.Layup => 0.55f + accuracy * 0.35f, // 55-90% based on shooting stat
            _ => Mathf.Clamp01(0.35f + accuracy * 0.45f - (distToBasket - 6.75f) * 0.04f) // range penalty
        };

        // Gamebreaker L2 = unblockable guaranteed score
        int gbLevel = gameManager != null ? gameManager.GetActiveGamebreakerLevel(teamIndex) : 0;
        if (gbLevel >= 2) successChance = 1f;
        else if (gbLevel == 1) successChance = Mathf.Min(1f, successChance + 0.15f);

        bool willScore = Random.value < successChance;

        // Release the ball
        ball.Shoot(this, targetBasket, shotType, willScore);
        hasBall = false;

        if (_animator != null)
            _animator.SetDribbling(false);

        // Camera effects
        if (shotType == ShotType.Dunk)
        {
            var cam = FindAnyObjectByType<StreetCamera>();
            if (cam != null)
            {
                cam.TriggerDunkZoom();
                cam.Shake(0.4f);
            }
            // VFX
            var vfx = FindAnyObjectByType<VFXManager>();
            if (vfx != null) vfx.TriggerDunkEffects(transform.position);
        }
    }

    void AttemptPass()
    {
        if (ball == null || !hasBall) return;

        // Find best pass target — teammate closest to look direction
        PlayerController bestTarget = null;
        float bestScore = -1f;

        var allPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        foreach (var p in allPlayers)
        {
            if (p == this || p.teamIndex != teamIndex) continue;

            Vector3 toPlayer = (p.transform.position - transform.position);
            float dist = toPlayer.magnitude;
            if (dist > passSearchRadius) continue;

            float angle = Vector3.Angle(transform.forward, toPlayer.normalized);
            if (angle > passSearchAngle) continue;

            // Score: prefer closer players in front of us
            float score = (1f - dist / passSearchRadius) + (1f - angle / passSearchAngle);
            if (score > bestScore)
            {
                bestScore = score;
                bestTarget = p;
            }
        }

        if (bestTarget != null)
        {
            // Check for alley-oop opportunity
            bool alleyOop = false;
            if (targetBasket != null)
            {
                float targetDistToBasket = Vector3.Distance(bestTarget.transform.position, targetBasket.position);
                alleyOop = targetDistToBasket < dunkRange * 1.5f && bestTarget.stats != null && bestTarget.stats.dunking >= 6;
            }

            hasBall = false;
            ball.Pass(bestTarget, alleyOop);

            if (_animator != null)
                _animator.TriggerPass();
        }
    }

    // ─── DEFENSE ACTIONS ───

    void AttemptSteal()
    {
        if (_stealCooldownTimer > 0) return;
        _stealCooldownTimer = stealCooldown;

        if (_animator != null)
            _animator.TriggerSteal();

        // Find ball handler in range
        var allPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        foreach (var p in allPlayers)
        {
            if (p.teamIndex == teamIndex || !p.hasBall) continue;

            float dist = Vector3.Distance(transform.position, p.transform.position);
            if (dist > stealRange) continue;

            // Steal success based on stats
            float stealChance = stats != null ? stats.stealing / 10f : 0.3f;
            float resistance = p.stats != null ? p.StealResistance : 0.5f;

            // Higher chance if opponent is mid-trick
            if (p.isPerformingAction) stealChance += 0.2f;

            float finalChance = stealChance * (1f - resistance * 0.5f);

            if (Random.value < finalChance)
            {
                // Steal successful!
                p.hasBall = false;
                p.isPerformingAction = false;
                hasBall = true;

                if (p.ball != null)
                {
                    ball = p.ball;
                    ball.SetHolder(this);
                }

                // Award trick points for steal
                if (trickSystem != null)
                    trickSystem.AwardPoints(this, 2000, "STEAL!");

                if (gameManager != null)
                    gameManager.OnPossessionChange(teamIndex);
            }
            break;
        }
    }

    void AttemptBlock()
    {
        if (_blockCooldownTimer > 0 || _isBlocking) return;
        _blockCooldownTimer = blockCooldown;
        _isBlocking = true;
        isPerformingAction = true;
        _actionTimer = blockDuration;

        if (_animator != null)
            _animator.TriggerBlock();

        // Jump up
        _isJumping = true;
        if (_animator != null) _animator.SetJumping(true);
        _verticalVelocity = Mathf.Sqrt(blockJumpHeight * -2f * _gravity);

        // Check if any nearby opponent is shooting
        var allPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        foreach (var p in allPlayers)
        {
            if (p.teamIndex == teamIndex) continue;

            float dist = Vector3.Distance(transform.position, p.transform.position);
            float blockRange = 2f + (stats != null ? stats.blocking * 0.2f : 0f);

            if (dist > blockRange) continue;

            // Block timing check — must be near-simultaneous with shot
            if (p.isPerformingAction)
            {
                float blockChance = stats != null ? stats.blocking / 10f : 0.3f;
                float heightAdv = stats != null ? (stats.playerHeight - 1.8f) * 0.5f : 0f;
                blockChance += heightAdv;

                if (Random.value < blockChance)
                {
                    // Block successful!
                    if (ball != null)
                    {
                        ball.Deflect(transform.forward);
                    }

                    if (trickSystem != null)
                        trickSystem.AwardPoints(this, 3000, "BLOCKED!");

                    var cam = FindAnyObjectByType<StreetCamera>();
                    if (cam != null) cam.Shake(0.4f);

                    break;
                }
            }
        }

        StartCoroutine(EndBlock());
    }

    System.Collections.IEnumerator EndBlock()
    {
        yield return new WaitForSeconds(blockDuration);
        _isBlocking = false;
    }

    void AttemptTrickCounter()
    {
        if (_stealCooldownTimer > 0) return;
        _stealCooldownTimer = stealCooldown * 1.5f; // longer cooldown for counter

        // Find opponent doing a trick nearby
        var allPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        foreach (var p in allPlayers)
        {
            if (p.teamIndex == teamIndex || !p.isPerformingAction || !p.hasBall) continue;

            float dist = Vector3.Distance(transform.position, p.transform.position);
            if (dist > stealRange * 1.2f) continue;

            // Trick counter is high risk/reward — tighter timing needed
            float counterChance = stats != null ? (stats.stealing + stats.handling) / 20f : 0.25f;

            if (Random.value < counterChance)
            {
                // Counter successful — steal + trick points
                p.hasBall = false;
                p.isPerformingAction = false;
                hasBall = true;

                if (p.ball != null)
                {
                    ball = p.ball;
                    ball.SetHolder(this);
                }

                if (trickSystem != null)
                    trickSystem.AwardPoints(this, 7000, "TRICK COUNTER!");

                if (_animator != null)
                    _animator.TriggerTrickCounter();

                // Opponent stumbles
                if (p._animator != null)
                    p._animator.TriggerAnkleBreak();

                if (gameManager != null)
                    gameManager.OnPossessionChange(teamIndex);
            }
            break;
        }
    }

    void ApplyGravity()
    {
        if (!_cc.enabled) return;
        if (_cc.isGrounded && _verticalVelocity < 0)
        {
            _verticalVelocity = -2f; // small downward force to stay grounded
            if (_isJumping)
            {
                _isJumping = false;
                if (_animator != null) _animator.SetJumping(false);
            }
        }
        _verticalVelocity += _gravity * Time.deltaTime;
    }

    // ─── PUBLIC API ───

    /// <summary>
    /// Give the ball to this player.
    /// </summary>
    public void ReceiveBall(BallController incomingBall)
    {
        ball = incomingBall;
        hasBall = true;
        ball.SetHolder(this);

        if (_animator != null)
            _animator.SetDribbling(true);
    }

    /// <summary>
    /// Lock the player in an action state for a duration.
    /// </summary>
    public void LockAction(float duration)
    {
        isPerformingAction = true;
        _actionTimer = duration;
    }

    /// <summary>
    /// Force stumble/ankle break animation.
    /// </summary>
    public void TriggerStumble()
    {
        if (_animator != null)
            _animator.TriggerAnkleBreak();
        LockAction(0.8f);
    }

    /// <summary>
    /// Get the player's stats-adjusted steal resistance.
    /// </summary>
    public float StealResistance => stats != null ? stats.StealResistance : 0.5f;
}

public enum ShotType
{
    JumpShot,
    Layup,
    Dunk
}
