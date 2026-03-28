using UnityEngine;

/// <summary>
/// Controls the basketball: held by players, shot physics, bouncing off rims/walls.
/// The ball is a sphere with a Rigidbody — no out of bounds (bounces off fences).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class BallController : MonoBehaviour
{
    [Header("References")]
    public PhysicsMaterial rimPhysics;
    public PhysicsMaterial backboardPhysics;
    public PhysicsMaterial courtPhysics;

    [Header("Dribble")]
    public float dribbleHeight = 0.6f;           // higher base height
    public float dribbleSpeed = 5f;              // slightly slower for visible bounce
    public float dribbleBounce = 1.2f;           // much bigger bounce — looks like real dribbling
    public float dribbleSprintMultiplier = 1.5f; // faster dribble when sprinting

    [Header("Shot Arc")]
    public float shotArcHeight = 3.5f;       // higher arc — more dramatic shots
    public float dunkArcHeight = 0.8f;       // slight arc on dunks for drama
    public float layupArcHeight = 2f;        // higher layup arc
    public float baseShotFlightTime = 0.7f;  // base time — scales with distance
    public float flightTimePerUnit = 0.04f;  // extra time per unit of distance

    [Header("Pass")]
    public float passArcHeight = 0.6f;
    public float alleyOopArcHeight = 2.5f;   // high lob for alley-oops

    [Header("Visual")]
    public float spinSpeed = 900f;           // faster spin — more visual energy
    public TrailRenderer trail;

    // State
    public enum BallState { Held, InFlight, Loose, Dead }
    public BallState State { get; private set; } = BallState.Loose;

    public PlayerController Holder { get; private set; }
    public PlayerController LastHolder { get; private set; }
    public int LastTeam { get; private set; }

    private Rigidbody _rb;
    private SphereCollider _collider;

    // Shot flight
    private Vector3 _shotStart;
    private Vector3 _shotTarget;
    private float _shotArc;
    private float _shotTimer;
    private float _shotDuration;
    private bool _shotWillScore;
    private ShotType _shotType;
    private bool _isInFlight;

    // Pass flight
    private PlayerController _passTarget;
    private Vector3 _passStart;
    private float _passTimer;
    private float _passDuration;
    private bool _isAlleyOop;

    // Dribble
    private float _dribbleTimer;

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _collider = GetComponent<SphereCollider>();
        trail = GetComponentInChildren<TrailRenderer>();
    }

    void FixedUpdate()
    {
        switch (State)
        {
            case BallState.Held:
                UpdateHeld();
                break;
            case BallState.InFlight:
                UpdateFlight();
                break;
            case BallState.Loose:
                // Physics handles it — just add some visual spin
                break;
        }
    }

    void UpdateHeld()
    {
        if (Holder == null)
        {
            State = BallState.Loose;
            EnablePhysics(true);
            return;
        }

        // Follow the holder's ball hold point with a dribble bounce
        float speedMult = Holder.isSprinting ? dribbleSprintMultiplier : 1f;
        _dribbleTimer += Time.fixedDeltaTime * dribbleSpeed * speedMult;
        float dribbleY = Mathf.Abs(Mathf.Sin(_dribbleTimer)) * dribbleBounce + dribbleHeight;

        Vector3 holdPos = Holder.ballHoldPoint != null
            ? Holder.ballHoldPoint.position
            : Holder.transform.position + Holder.transform.right * 0.4f;

        Vector3 targetPos = holdPos + Vector3.down * (1f - dribbleY);
        transform.position = Vector3.Lerp(transform.position, targetPos, 15f * Time.fixedDeltaTime);

        // Disable physics while held
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
    }

    void UpdateFlight()
    {
        if (_passTarget != null)
        {
            UpdatePassFlight();
            return;
        }

        UpdateShotFlight();
    }

    void UpdateShotFlight()
    {
        _shotTimer += Time.fixedDeltaTime;
        float t = _shotTimer / _shotDuration;

        if (t >= 1f)
        {
            // Shot arrived at target
            transform.position = _shotTarget;

            if (_shotWillScore)
            {
                // Let it drop through the net — slight downward velocity
                EnablePhysics(true);
                _rb.linearVelocity = Vector3.down * 2f;
            }
            else
            {
                // Miss — deflect off rim toward shooter's side (not random)
                EnablePhysics(true);
                Vector3 fromShooter = (_shotStart - _shotTarget).normalized;
                Vector3 missDir = fromShooter + Random.insideUnitSphere * 0.6f;
                missDir.y = Mathf.Abs(missDir.y) * 0.7f + 0.3f; // always bounces up
                _rb.linearVelocity = missDir.normalized * 4f;
            }

            State = BallState.Loose;
            return;
        }

        // Parabolic arc interpolation
        Vector3 pos = Vector3.Lerp(_shotStart, _shotTarget, t);
        float arcY = _shotArc * 4f * t * (1f - t); // parabola peaking at t=0.5
        pos.y += arcY;

        transform.position = pos;

        // Visual spin
        transform.Rotate(Vector3.right, spinSpeed * Time.fixedDeltaTime, Space.World);

        // Trail
        if (trail != null)
            trail.emitting = true;
    }

    void UpdatePassFlight()
    {
        _passTimer += Time.fixedDeltaTime;

        // Update target position (receiver might be moving)
        Vector3 targetPos = _passTarget.transform.position + Vector3.up * 0.8f;
        float t = _passTimer / _passDuration;

        if (t >= 1f || Vector3.Distance(transform.position, targetPos) < 0.8f)
        {
            // Pass arrived
            _passTarget.ReceiveBall(this);

            if (_isAlleyOop)
            {
                // Trigger alley-oop dunk
                var trickSystem = FindAnyObjectByType<TrickSystem>();
                if (trickSystem != null)
                    trickSystem.AwardPoints(_passTarget, 8000, "ALLEY-OOP!");
            }

            _passTarget = null;
            return;
        }

        // Lerp with arc — higher lob for alley-oops
        float arcH = _isAlleyOop ? alleyOopArcHeight : passArcHeight;
        Vector3 pos = Vector3.Lerp(_passStart, targetPos, t);
        pos.y += arcH * 4f * t * (1f - t);
        transform.position = pos;

        // Spin
        transform.Rotate(Vector3.right, spinSpeed * 0.5f * Time.fixedDeltaTime, Space.World);
    }

    // ─── PUBLIC API ───

    /// <summary>
    /// Set this player as the ball holder.
    /// </summary>
    public void SetHolder(PlayerController player)
    {
        Holder = player;
        LastHolder = player;
        LastTeam = player.teamIndex;
        State = BallState.Held;
        EnablePhysics(false);

        if (trail != null)
            trail.emitting = false;
    }

    /// <summary>
    /// Release the ball as a shot toward the target basket.
    /// </summary>
    public void Shoot(PlayerController shooter, Transform basket, ShotType type, bool willScore)
    {
        _shotStart = transform.position;

        // Always target the Torus (rim ring) if it exists
        Transform torus = basket != null ? FindDeep(basket, "Torus") : null;
        if (torus == null && basket != null) torus = FindDeep(basket, "torus");

        if (torus != null)
            _shotTarget = torus.position;
        else if (basket != null)
            _shotTarget = basket.position + Vector3.up * 3.05f;
        else
            _shotTarget = shooter.transform.position + shooter.transform.forward * 5f + Vector3.up * 3f;

        // Force all shots to score (they always go through the torus)
        willScore = true;

        _shotType = type;
        _shotWillScore = willScore;
        _shotTimer = 0f;

        // Distance-based flight time — far shots take longer, dunks are fast
        float dist = Vector3.Distance(_shotStart, _shotTarget);
        _shotDuration = type switch
        {
            ShotType.Dunk => 0.4f,                              // dunks are explosive
            ShotType.Layup => 0.5f + dist * 0.02f,              // quick layup
            _ => baseShotFlightTime + dist * flightTimePerUnit   // scales with distance
        };

        _shotArc = type switch
        {
            ShotType.Dunk => dunkArcHeight,
            ShotType.Layup => layupArcHeight,
            _ => shotArcHeight + dist * 0.1f  // farther shots get higher arc
        };

        LastHolder = shooter;
        LastTeam = shooter.teamIndex;
        Holder = null;
        State = BallState.InFlight;
        EnablePhysics(false);
    }

    /// <summary>
    /// Pass the ball to a teammate.
    /// </summary>
    public void Pass(PlayerController target, bool alleyOop)
    {
        _passTarget = target;
        _passStart = transform.position;
        _passTimer = 0f;
        _isAlleyOop = alleyOop;

        float dist = Vector3.Distance(transform.position, target.transform.position);
        _passDuration = dist / 18f; // pass speed

        Holder = null;
        State = BallState.InFlight;
        EnablePhysics(false);
    }

    /// <summary>
    /// Deflect the ball (from a block).
    /// </summary>
    public void Deflect(Vector3 direction)
    {
        State = BallState.Loose;
        Holder = null;
        _passTarget = null;
        EnablePhysics(true);
        _rb.linearVelocity = direction.normalized * 8f + Vector3.up * 4f;
    }

    /// <summary>
    /// Teleport ball to a position (e.g., after a score for inbound).
    /// </summary>
    public void ResetToPosition(Vector3 position)
    {
        transform.position = position;
        State = BallState.Loose;
        Holder = null;
        _passTarget = null;
        EnablePhysics(true);
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;

        if (trail != null)
            trail.emitting = false;
    }

    Transform FindDeep(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform child in parent)
        {
            Transform found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    void EnablePhysics(bool enabled)
    {
        _rb.isKinematic = !enabled;
        _rb.useGravity = enabled;
        if (!enabled)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }
    }

    // ─── COLLISION ───

    void OnCollisionEnter(Collision collision)
    {
        if (State != BallState.Loose) return;

        // Ball bounce sound
        var audio = AudioManager.Instance;
        if (audio != null)
        {
            if (collision.gameObject.CompareTag("Court"))
                audio.PlaySFX("ball_bounce");
            else if (collision.gameObject.name.Contains("Rim"))
                audio.PlaySFX("rim_hit");
            else if (collision.gameObject.name.Contains("Backboard"))
                audio.PlaySFX("backboard_hit");
            else if (collision.gameObject.name.Contains("Wall") || collision.gameObject.name.Contains("Fence"))
                audio.PlaySFX("wall_bounce");
        }
    }

    void OnTriggerEnter(Collider other)
    {
        // Loose ball pickup — any player can grab it
        if (State == BallState.Loose)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player != null && !player.isPerformingAction)
            {
                player.ReceiveBall(this);
            }
        }
    }
}
