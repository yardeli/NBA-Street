using UnityEngine;

/// <summary>
/// AI controller for CPU-controlled players using a state machine.
/// NBA Street Vol. 2-style: aggressive tricks, fast breaks, strategic gamebreakers.
/// Feeds inputs into PlayerController just like HumanInput does.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class AIController : MonoBehaviour
{
    [Header("Difficulty")]
    public AIDifficulty difficulty = AIDifficulty.Medium;

    [Header("Decision Tuning")]
    public float decisionInterval = 0.3f;
    public float shootOpenThreshold = 3.5f;     // tighter — NBA Street defenders close fast
    public float driveToBasketThreshold = 8f;
    public float passUnderPressureChance = 0.55f;

    // State machine
    public enum AIState
    {
        Idle,
        OffenseWithBall,
        OffenseWithoutBall,
        DefenseGuard,
        DefenseHelp,
        ChaseBall,
        Gamebreaker
    }

    public AIState CurrentState { get; private set; } = AIState.Idle;

    private PlayerController _player;
    private float _decisionTimer;
    private float _trickTimer;
    private float _trickComboTimer;    // chain tricks together like NBA Street
    private int _trickComboCount;      // track combo for smarter chaining
    private Vector3 _moveTarget;
    private bool _hasMoveTarget;

    // Difficulty modifiers
    private float _reactionDelay;
    private float _shotAccuracyMod;
    private float _trickFrequency;
    private float _defenseAggressiveness;
    private float _trickChainChance;   // chance to chain another trick

    void Awake()
    {
        _player = GetComponent<PlayerController>();
        _player.isHumanControlled = false;
        ApplyDifficulty();
    }

    void Start()
    {
        // Read difficulty from GameSettings
        int diff = PlayerPrefs.GetInt("Difficulty", 1);
        difficulty = (AIDifficulty)Mathf.Clamp(diff, 0, 3);
        ApplyDifficulty();
    }

    void ApplyDifficulty()
    {
        switch (difficulty)
        {
            case AIDifficulty.Easy:
                _reactionDelay = 0.7f;
                _shotAccuracyMod = -0.15f;
                _trickFrequency = 0.12f;
                _defenseAggressiveness = 0.25f;
                _trickChainChance = 0.05f;
                decisionInterval = 0.45f;
                break;
            case AIDifficulty.Medium:
                _reactionDelay = 0.35f;
                _shotAccuracyMod = 0f;
                _trickFrequency = 0.35f;
                _defenseAggressiveness = 0.5f;
                _trickChainChance = 0.2f;
                decisionInterval = 0.25f;
                break;
            case AIDifficulty.Hard:
                _reactionDelay = 0.1f;
                _shotAccuracyMod = 0.1f;
                _trickFrequency = 0.55f;
                _defenseAggressiveness = 0.8f;
                _trickChainChance = 0.4f;
                decisionInterval = 0.15f;
                break;
            case AIDifficulty.Legend:
                _reactionDelay = 0.03f;
                _shotAccuracyMod = 0.2f;
                _trickFrequency = 0.75f;
                _defenseAggressiveness = 0.95f;
                _trickChainChance = 0.6f;
                decisionInterval = 0.08f;
                break;
        }
    }

    void Update()
    {
        if (_player.gameManager == null || !_player.gameManager.isPlaying) return;
        if (_player.isPerformingAction) return;

        _decisionTimer -= Time.deltaTime;
        _trickTimer -= Time.deltaTime;
        _trickComboTimer -= Time.deltaTime;

        if (_trickComboTimer <= 0) _trickComboCount = 0;

        if (_decisionTimer <= 0)
        {
            _decisionTimer = decisionInterval + Random.Range(0, _reactionDelay);
            UpdateState();
            MakeDecision();
        }

        // Movement toward target
        if (_hasMoveTarget)
        {
            Vector3 dir = (_moveTarget - transform.position);
            dir.y = 0;
            if (dir.magnitude > 0.5f)
            {
                _player.moveInput = dir.normalized;
                // Sprint when far away or on fast break
                _player.sprintInput = dir.magnitude > 4f || IsOnFastBreak();
            }
            else
            {
                _player.moveInput = Vector3.zero;
                _hasMoveTarget = false;
            }
        }
        else
        {
            _player.moveInput = Vector3.zero;
        }
    }

    void UpdateState()
    {
        BallController ball = _player.ball;
        if (ball == null) ball = FindAnyObjectByType<BallController>();
        if (ball == null) { CurrentState = AIState.Idle; return; }

        bool myTeamHasBall = false;
        bool iHaveBall = _player.hasBall;

        if (!iHaveBall)
        {
            var allPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var p in allPlayers)
            {
                if (p.teamIndex == _player.teamIndex && p.hasBall)
                {
                    myTeamHasBall = true;
                    break;
                }
            }
        }

        if (ball.State == BallController.BallState.Loose)
        {
            CurrentState = AIState.ChaseBall;
        }
        else if (iHaveBall)
        {
            var gbMeter = FindAnyObjectByType<GamebreakerMeter>();
            if (gbMeter != null && gbMeter.GetActiveLevel(_player.teamIndex) > 0)
                CurrentState = AIState.Gamebreaker;
            else
                CurrentState = AIState.OffenseWithBall;
        }
        else if (myTeamHasBall)
        {
            CurrentState = AIState.OffenseWithoutBall;
        }
        else
        {
            PlayerController ballHandler = FindBallHandler();
            if (ballHandler != null)
            {
                float distToBallHandler = Vector3.Distance(transform.position, ballHandler.transform.position);
                bool amClosestDefender = AmClosestDefenderTo(ballHandler);

                if (amClosestDefender || distToBallHandler < 3f)
                    CurrentState = AIState.DefenseGuard;
                else
                    CurrentState = AIState.DefenseHelp;
            }
            else
            {
                CurrentState = AIState.DefenseGuard;
            }
        }
    }

    void MakeDecision()
    {
        switch (CurrentState)
        {
            case AIState.OffenseWithBall: DecideOffenseWithBall(); break;
            case AIState.OffenseWithoutBall: DecideOffenseWithoutBall(); break;
            case AIState.DefenseGuard: DecideDefenseGuard(); break;
            case AIState.DefenseHelp: DecideDefenseHelp(); break;
            case AIState.ChaseBall: DecideChaseBall(); break;
            case AIState.Gamebreaker: DecideGamebreaker(); break;
        }
    }

    // ─── OFFENSE WITH BALL ───
    void DecideOffenseWithBall()
    {
        if (_player.targetBasket == null) return;

        float distToBasket = Vector3.Distance(transform.position, _player.targetBasket.position);
        float nearestDefDist = GetNearestDefenderDistance();
        bool isOpen = nearestDefDist > shootOpenThreshold;

        // Fast break — sprint to basket if we have numbers advantage
        if (IsOnFastBreak())
        {
            if (distToBasket < _player.dunkRange * 1.2f)
            {
                _player.shootInput = true; // slam it home
                return;
            }
            SetMoveTarget(_player.targetBasket.position);
            _player.sprintInput = true;
            return;
        }

        // Close to basket — always dunk/layup (NBA Street: never pass up a dunk)
        if (distToBasket < _player.dunkRange)
        {
            _player.shootInput = true;
            return;
        }

        // Layup range with opening
        if (distToBasket < _player.layupRange && nearestDefDist > 2f)
        {
            _player.shootInput = true;
            return;
        }

        // Open shot from range — stat-based decision
        if (isOpen && distToBasket < 11f)
        {
            float shootChance = 0.4f + _shotAccuracyMod;
            if (_player.stats != null)
                shootChance += _player.stats.shooting / 15f; // shooters shoot

            if (distToBasket > 6.75f) // beyond the arc — only if good shooter
                shootChance -= 0.15f;

            if (Random.value < shootChance)
            {
                _player.shootInput = true;
                return;
            }
        }

        // NBA Street style: chain tricks when safe to build GB meter
        if (_trickTimer <= 0 && nearestDefDist > 1.5f)
        {
            float trickChance = _trickFrequency;

            // More tricks when leading (show off) or when GB meter is almost full
            var scoring = FindAnyObjectByType<ScoringManager>();
            if (scoring != null)
            {
                int myScore = _player.teamIndex == 0 ? scoring.Team0Score : scoring.Team1Score;
                int theirScore = _player.teamIndex == 0 ? scoring.Team1Score : scoring.Team0Score;
                if (myScore > theirScore) trickChance += 0.1f; // showboat when ahead
            }

            // Chain tricks: higher chance to do another trick right after one
            if (_trickComboCount > 0 && _trickComboTimer > 0)
                trickChance = _trickChainChance + _trickComboCount * 0.1f;

            if (Random.value < trickChance)
            {
                _trickTimer = 0.4f + Random.Range(0f, 0.6f); // shorter cooldown for chains
                _trickComboTimer = 1.5f;
                _trickComboCount++;
                _player.trickInput = true;
                _player.sprintInput = Random.value < 0.4f + _trickFrequency * 0.3f; // turbo tricks
                // Directional input for trick variety
                Vector3 trickDir = transform.right * (Random.value > 0.5f ? 1 : -1);
                _player.moveInput = trickDir;
                return;
            }
        }

        // Under pressure — pass or try to juke
        if (nearestDefDist < _player.stealRange)
        {
            if (Random.value < passUnderPressureChance)
            {
                _player.passInput = true;
                return;
            }
            // Try to juke past — turbo + move sideways
            Vector3 jukeDir = transform.right * (Random.value > 0.5f ? 1 : -1);
            SetMoveTarget(transform.position + jukeDir * 3f);
            _player.sprintInput = true;
            return;
        }

        // Drive to basket
        if (distToBasket > _player.dunkRange)
        {
            // Drive with some juke movement — don't go straight
            Vector3 basketDir = (_player.targetBasket.position - transform.position).normalized;
            float juke = Mathf.Sin(Time.time * 2f + transform.position.x) * 2f;
            Vector3 driveTarget = _player.targetBasket.position + transform.right * juke;
            SetMoveTarget(driveTarget);
            _player.sprintInput = distToBasket > 6f;
        }
    }

    // ─── OFFENSE WITHOUT BALL ───
    void DecideOffenseWithoutBall()
    {
        if (_player.targetBasket == null) return;

        PlayerController ballHandler = FindTeammateBallHandler();
        if (ballHandler == null) return;

        Vector3 basketPos = _player.targetBasket.position;
        float distToBasket = Vector3.Distance(transform.position, basketPos);

        // Cut to basket for alley-oop opportunity
        if (Random.value < 0.2f && distToBasket > 5f)
        {
            Vector3 cutTarget = basketPos + Random.insideUnitSphere * 2f;
            cutTarget.y = 0;
            SetMoveTarget(cutTarget);
            _player.sprintInput = true;
            return;
        }

        // Space the floor — stay wide for open shots
        Vector3 handlerToBasket = (basketPos - ballHandler.transform.position).normalized;
        Vector3 perpendicular = Vector3.Cross(handlerToBasket, Vector3.up);

        // Pick a side based on current position
        float side = Vector3.Dot(transform.position - ballHandler.transform.position, perpendicular) > 0 ? 1f : -1f;
        Vector3 spacingSpot = ballHandler.transform.position + handlerToBasket * 4f + perpendicular * side * 5f;
        spacingSpot.y = 0;

        // Stay inside the court
        spacingSpot.x = Mathf.Clamp(spacingSpot.x, -13f, 13f);
        spacingSpot.z = Mathf.Clamp(spacingSpot.z, -7f, 7f);

        SetMoveTarget(spacingSpot);
    }

    // ─── DEFENSE GUARD ───
    void DecideDefenseGuard()
    {
        PlayerController ballHandler = FindBallHandler();
        if (ballHandler == null) return;

        Transform defendBasket = GetDefendingBasket();
        if (defendBasket == null)
        {
            SetMoveTarget(ballHandler.transform.position);
            return;
        }

        // Stay between ball handler and basket — NBA Street defensive positioning
        float guardDistance = 0.25f + (1f - _defenseAggressiveness) * 0.15f;
        Vector3 guardPos = Vector3.Lerp(ballHandler.transform.position, defendBasket.position, guardDistance);
        SetMoveTarget(guardPos);

        float distToHandler = Vector3.Distance(transform.position, ballHandler.transform.position);

        // Steal attempt — more aggressive at higher difficulty
        if (distToHandler < _player.stealRange && Random.value < _defenseAggressiveness * 0.35f)
        {
            // Trick counter if handler is mid-trick (high risk/reward, NBA Street style)
            if (ballHandler.isPerformingAction)
            {
                _player.sprintInput = true;
                _player.blockStealInput = true; // triggers trick counter
            }
            else
            {
                _player.blockStealInput = true;
            }
        }

        // Block attempt when handler is shooting
        if (ballHandler.isPerformingAction && distToHandler < 3f)
        {
            float blockChance = 0.3f + _defenseAggressiveness * 0.5f;
            if (Random.value < blockChance)
                _player.shootInput = true;
        }

        // Press up on ball handler aggressively at high difficulty
        if (_defenseAggressiveness > 0.6f && distToHandler > _player.stealRange * 0.8f && distToHandler < 5f)
        {
            SetMoveTarget(ballHandler.transform.position);
            _player.sprintInput = distToHandler > 3f;
        }
    }

    // ─── DEFENSE HELP ───
    void DecideDefenseHelp()
    {
        PlayerController ballHandler = FindBallHandler();
        if (ballHandler == null) return;

        Transform defendBasket = GetDefendingBasket();
        if (defendBasket == null) return;

        // Position in the paint to cut off drives
        Vector3 paintPos = defendBasket.position;
        Vector3 handlerDir = (ballHandler.transform.position - paintPos).normalized;
        Vector3 helpPos = paintPos + handlerDir * 3f;

        // Offset perpendicular to avoid stacking with other defenders
        float offset = (transform.position.z > paintPos.z) ? 2f : -2f;
        helpPos += Vector3.forward * offset;
        helpPos.y = 0;

        SetMoveTarget(helpPos);

        // Rotate to double-team if handler drives close
        float distToHandler = Vector3.Distance(transform.position, ballHandler.transform.position);
        if (distToHandler < 3f && _defenseAggressiveness > 0.5f)
        {
            SetMoveTarget(ballHandler.transform.position);
            _player.sprintInput = true;

            if (distToHandler < _player.stealRange && Random.value < 0.2f)
                _player.blockStealInput = true;
        }
    }

    // ─── CHASE BALL ───
    void DecideChaseBall()
    {
        BallController ball = _player.ball;
        if (ball == null) ball = FindAnyObjectByType<BallController>();
        if (ball != null)
        {
            SetMoveTarget(ball.transform.position);
            _player.sprintInput = true;
        }
    }

    // ─── GAMEBREAKER ───
    void DecideGamebreaker()
    {
        if (_player.targetBasket == null) return;

        float distToBasket = Vector3.Distance(transform.position, _player.targetBasket.position);

        // Check GB level — Legend AI pockets L1 for L2 when possible
        var gbMeter = FindAnyObjectByType<GamebreakerMeter>();
        if (gbMeter != null)
        {
            int level = gbMeter.GetActiveLevel(_player.teamIndex);

            // Score-aware: use GB more aggressively when behind
            var scoring = FindAnyObjectByType<ScoringManager>();
            bool isBehind = false;
            if (scoring != null)
            {
                int myScore = _player.teamIndex == 0 ? scoring.Team0Score : scoring.Team1Score;
                int theirScore = _player.teamIndex == 0 ? scoring.Team1Score : scoring.Team0Score;
                isBehind = theirScore > myScore;
            }

            // Legend: try to pocket L1 for L2 if ahead
            if (difficulty == AIDifficulty.Legend && level == 1 && !isBehind)
            {
                // Keep playing normally to build L2
                DecideOffenseWithBall();
                return;
            }
        }

        // Do a trick on the way to the basket for maximum style
        if (distToBasket > _player.dunkRange * 2f && _trickTimer <= 0)
        {
            _trickTimer = 0.5f;
            _player.trickInput = true;
            _player.sprintInput = true;
        }

        // Drive to basket for the gamebreaker dunk
        if (distToBasket > _player.dunkRange * 1.2f)
        {
            SetMoveTarget(_player.targetBasket.position);
            _player.sprintInput = true;
        }
        else
        {
            _player.shootInput = true; // GB dunk
        }
    }

    // ─── HELPERS ───

    void SetMoveTarget(Vector3 target)
    {
        _moveTarget = target;
        _moveTarget.y = 0;
        _hasMoveTarget = true;
    }

    /// <summary>
    /// Detect fast break — we have the ball and more players near basket than defense
    /// </summary>
    bool IsOnFastBreak()
    {
        if (!_player.hasBall || _player.targetBasket == null) return false;

        float distToBasket = Vector3.Distance(transform.position, _player.targetBasket.position);
        if (distToBasket > 15f) return false; // too far for fast break

        int nearbyTeammates = 0;
        int nearbyDefenders = 0;
        float fastBreakZone = 10f;

        var allPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        foreach (var p in allPlayers)
        {
            if (p == _player) continue;
            float distFromBasket = Vector3.Distance(p.transform.position, _player.targetBasket.position);
            if (distFromBasket < fastBreakZone)
            {
                if (p.teamIndex == _player.teamIndex) nearbyTeammates++;
                else nearbyDefenders++;
            }
        }

        return nearbyDefenders <= nearbyTeammates; // advantage or equal numbers
    }

    float GetNearestDefenderDistance()
    {
        float nearest = float.MaxValue;
        var allPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        foreach (var p in allPlayers)
        {
            if (p.teamIndex == _player.teamIndex) continue;
            float dist = Vector3.Distance(transform.position, p.transform.position);
            if (dist < nearest) nearest = dist;
        }
        return nearest;
    }

    PlayerController FindBallHandler()
    {
        var allPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        foreach (var p in allPlayers)
        {
            if (p.hasBall) return p;
        }
        return null;
    }

    PlayerController FindTeammateBallHandler()
    {
        var allPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        foreach (var p in allPlayers)
        {
            if (p.teamIndex == _player.teamIndex && p.hasBall && p != _player) return p;
        }
        return null;
    }

    bool AmClosestDefenderTo(PlayerController target)
    {
        float myDist = Vector3.Distance(transform.position, target.transform.position);
        var allPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        foreach (var p in allPlayers)
        {
            if (p == _player || p.teamIndex != _player.teamIndex) continue;
            float theirDist = Vector3.Distance(p.transform.position, target.transform.position);
            if (theirDist < myDist) return false;
        }
        return true;
    }

    Transform GetDefendingBasket()
    {
        var scoring = FindAnyObjectByType<ScoringManager>();
        if (scoring == null) return null;
        return _player.teamIndex == 0 ? scoring.leftBasket : scoring.rightBasket;
    }
}

public enum AIDifficulty
{
    Easy,
    Medium,
    Hard,
    Legend
}
