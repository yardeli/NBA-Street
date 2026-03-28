using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Manages scoring, shot clock, and basket detection.
/// Street rules: inside arc = 1pt, outside arc = 2pts. First to 21 win by 2.
/// </summary>
public class ScoringManager : MonoBehaviour
{
    [Header("Game Settings")]
    public int pointsToWin = 21;
    public bool winByTwo = true;
    public bool useShotClock = true;
    public float shotClockDuration = 24f;

    [Header("Court Geometry")]
    public float threePointDistance = 6.75f; // distance from basket for a "3" (2pts in street rules)
    public Transform leftBasket;
    public Transform rightBasket;

    [Header("Events")]
    public UnityEvent<int, int> OnScoreChanged;        // team, newScore
    public UnityEvent<int> OnGameWon;                    // winning team
    public UnityEvent OnShotClockViolation;
    public UnityEvent<int, int, bool> OnBasketScored;   // team, points, isGamebreaker

    // State
    public int Team0Score { get; private set; }
    public int Team1Score { get; private set; }
    public float ShotClock { get; private set; }
    public int PossessionTeam { get; set; }
    public bool IsGameOver { get; private set; }

    private GameManager _gameManager;

    // Basket detection state (per basket)
    private bool _leftTopTriggered;
    private bool _rightTopTriggered;
    private float _topTriggerResetTimer;

    void Start()
    {
        _gameManager = GetComponent<GameManager>();
        ResetShotClock();
    }

    void Update()
    {
        if (IsGameOver) return;

        // Shot clock countdown
        if (useShotClock && _gameManager != null && _gameManager.isPlaying)
        {
            float prevClock = ShotClock;
            ShotClock -= Time.deltaTime;

            // Shot clock warning sounds at 5s, 3s, 2s, 1s
            if (prevClock > 5f && ShotClock <= 5f)
            {
                var audio = AudioManager.Instance;
                if (audio != null) audio.PlaySFX("countdown_beep");
            }
            if (prevClock > 3f && ShotClock <= 3f)
            {
                var audio = AudioManager.Instance;
                if (audio != null) audio.PlaySFX("countdown_beep");
            }

            if (ShotClock <= 0f)
            {
                var audio = AudioManager.Instance;
                if (audio != null) audio.PlaySFX("buzzer");
                ShotClockViolation();
            }
        }

        // Reset top trigger after timeout (prevents stale triggers)
        if (_topTriggerResetTimer > 0)
        {
            _topTriggerResetTimer -= Time.deltaTime;
            if (_topTriggerResetTimer <= 0)
            {
                _leftTopTriggered = false;
                _rightTopTriggered = false;
            }
        }
    }

    /// <summary>
    /// Called by BasketTrigger when ball enters a trigger zone.
    /// </summary>
    public void OnBallEnteredTrigger(string triggerTag, Transform basket, BallController ball)
    {
        bool isLeft = basket.position.x < 0;

        if (triggerTag == "ScoreTriggerTop")
        {
            // Ball entered from the top — first step of valid basket
            if (isLeft) _leftTopTriggered = true;
            else _rightTopTriggered = true;
            _topTriggerResetTimer = 2f; // 2 second window to pass through bottom
        }
        else if (triggerTag == "ScoreTriggerBottom")
        {
            // Check if top was triggered first (valid basket)
            bool validBasket = isLeft ? _leftTopTriggered : _rightTopTriggered;
            if (validBasket)
            {
                RegisterScore(ball, basket);

                // Reset triggers
                _leftTopTriggered = false;
                _rightTopTriggered = false;
            }
        }
    }

    void RegisterScore(BallController ball, Transform basket)
    {
        if (IsGameOver) return;

        int scoringTeam = ball.LastTeam;

        // Determine points: check distance of last shooter from basket
        // In street rules: inside arc = 1pt, outside = 2pts
        float shootDist = 10f; // default
        if (ball.LastHolder != null)
            shootDist = Vector3.Distance(ball.LastHolder.transform.position, basket.position);

        int points = shootDist > threePointDistance ? 2 : 1;

        // Check if this was a gamebreaker
        bool isGamebreaker = false;
        if (_gameManager != null)
        {
            int gbLevel = _gameManager.GetActiveGamebreakerLevel(scoringTeam);
            if (gbLevel > 0)
            {
                isGamebreaker = true;
                // Subtract points from opponent — scales with level
                // L1: -1 point, L2: -3 points (devastating comeback mechanic)
                int otherTeam = 1 - scoringTeam;
                int otherScore = otherTeam == 0 ? Team0Score : Team1Score;
                int subtractPoints = gbLevel == 1 ? 1 : 3;
                // Don't subtract below 0
                subtractPoints = Mathf.Min(subtractPoints, otherScore);
                SubtractScore(otherTeam, subtractPoints);
                _gameManager.ConsumeGamebreaker(scoringTeam);
            }
        }

        // Add points
        AddScore(scoringTeam, points);

        // Events & effects
        OnBasketScored?.Invoke(scoringTeam, points, isGamebreaker);

        var audio = AudioManager.Instance;
        if (audio != null)
        {
            audio.PlaySFX("swish");
            audio.PlaySFX("crowd_cheer");
        }

        var vfx = FindAnyObjectByType<VFXManager>();
        if (vfx != null)
            vfx.TriggerScoreEffects(basket.position, isGamebreaker);

        var cam = FindAnyObjectByType<StreetCamera>();
        if (cam != null)
            cam.Shake(isGamebreaker ? 0.5f : 0.15f);

        // Check win
        CheckWinCondition();

        if (!IsGameOver)
        {
            // Reset possession to other team from half court
            ResetShotClock();
            if (_gameManager != null)
                _gameManager.OnScoreComplete(1 - scoringTeam);
        }
    }

    void AddScore(int team, int points)
    {
        if (team == 0) Team0Score += points;
        else Team1Score += points;

        OnScoreChanged?.Invoke(team, team == 0 ? Team0Score : Team1Score);
    }

    void SubtractScore(int team, int points)
    {
        if (team == 0) Team0Score = Mathf.Max(0, Team0Score - points);
        else Team1Score = Mathf.Max(0, Team1Score - points);

        OnScoreChanged?.Invoke(team, team == 0 ? Team0Score : Team1Score);
    }

    void CheckWinCondition()
    {
        int score0 = Team0Score;
        int score1 = Team1Score;

        bool team0Wins = score0 >= pointsToWin && (!winByTwo || score0 - score1 >= 2);
        bool team1Wins = score1 >= pointsToWin && (!winByTwo || score1 - score0 >= 2);

        if (team0Wins)
        {
            IsGameOver = true;
            OnGameWon?.Invoke(0);
        }
        else if (team1Wins)
        {
            IsGameOver = true;
            OnGameWon?.Invoke(1);
        }
    }

    void ShotClockViolation()
    {
        OnShotClockViolation?.Invoke();
        ResetShotClock();

        // Turnover — other team gets ball at half court
        int newPossession = 1 - PossessionTeam;
        if (_gameManager != null)
            _gameManager.OnScoreComplete(newPossession);
    }

    public void ResetShotClock()
    {
        ShotClock = shotClockDuration;
    }

    public void ResetScores()
    {
        Team0Score = 0;
        Team1Score = 0;
        IsGameOver = false;
        ResetShotClock();
    }

    public int GetScore(int team) => team == 0 ? Team0Score : Team1Score;
}
