using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Tracks trick points toward Gamebreaker activation for each team.
/// L1: fill once, use for bonus + subtract 1 from opponent.
/// L2: fill twice (pocket L1), unblockable + subtract 3 from opponent.
/// </summary>
public class GamebreakerMeter : MonoBehaviour
{
    [Header("Settings")]
    public int pointsToFill = 40000;         // slightly lower threshold for more frequent GBs
    public float gamebreakerDuration = 12f;   // a bit more time to use it
    public float cancelWindow = 0.5f;
    public float autoPocketDelay = 3f;       // seconds after L1 ready before auto-pocket

    [Header("Events")]
    public UnityEvent<int, float> OnMeterUpdated;           // team, fillPercent (0-2 for L2)
    public UnityEvent<int, int> OnGamebreakerReady;         // team, level
    public UnityEvent<int> OnGamebreakerActivated;          // team
    public UnityEvent<int> OnGamebreakerExpired;            // team
    public UnityEvent<int> OnGamebreakerCancelled;          // team that got cancelled

    // Per-team state
    private int[] _trickPoints = new int[2];
    private int[] _gamebreakerLevel = new int[2]; // 0=none, 1=L1 ready, 2=L2 ready
    private bool[] _isActive = new bool[2];
    private float[] _activeTimer = new float[2];
    private bool[] _isPocketed = new bool[2];     // L1 pocketed, working toward L2
    private float[] _readyTimer = new float[2];   // time since GB became ready (for auto-pocket)

    void Update()
    {
        for (int t = 0; t < 2; t++)
        {
            if (_isActive[t])
            {
                _activeTimer[t] -= Time.deltaTime;
                if (_activeTimer[t] <= 0)
                {
                    _isActive[t] = false;
                    _gamebreakerLevel[t] = 0;
                    _trickPoints[t] = 0;
                    OnGamebreakerExpired?.Invoke(t);
                }
            }

            // Auto-pocket L1 if not activated quickly — builds toward L2
            if (_gamebreakerLevel[t] == 1 && !_isActive[t] && !_isPocketed[t])
            {
                _readyTimer[t] += Time.deltaTime;
                if (_readyTimer[t] >= autoPocketDelay)
                {
                    PocketGamebreaker(t);
                    _readyTimer[t] = 0f;
                }
            }
        }
    }

    /// <summary>
    /// Add trick points for a team toward gamebreaker meter.
    /// </summary>
    public void AddTrickPoints(int team, int points)
    {
        if (_isActive[team]) return; // already activated, don't add more

        _trickPoints[team] += points;

        // Check if meter filled
        if (_trickPoints[team] >= pointsToFill)
        {
            if (_isPocketed[team])
            {
                // Already pocketed L1 — this fills L2
                _gamebreakerLevel[team] = 2;
                _trickPoints[team] = 0;
                _isPocketed[team] = false;
                OnGamebreakerReady?.Invoke(team, 2);
            }
            else if (_gamebreakerLevel[team] == 0)
            {
                // First fill — L1 ready
                _gamebreakerLevel[team] = 1;
                _trickPoints[team] = 0;
                OnGamebreakerReady?.Invoke(team, 1);
            }
        }

        // Update UI
        float percent = (float)_trickPoints[team] / pointsToFill;
        if (_isPocketed[team]) percent += 1f; // show as >100% toward L2
        if (_gamebreakerLevel[team] > 0 && !_isPocketed[team]) percent = _gamebreakerLevel[team];
        OnMeterUpdated?.Invoke(team, percent);
    }

    /// <summary>
    /// Attempt to activate the gamebreaker for a team.
    /// Returns true if activated.
    /// </summary>
    public bool TryActivate(int team)
    {
        if (_gamebreakerLevel[team] == 0) return false;

        if (_gamebreakerLevel[team] == 1 && !_isActive[team])
        {
            // Player can choose: activate L1 now, or pocket it for L2
            // For simplicity, if they press the button, they activate.
            // To pocket: they just don't press and keep earning points.
            // But we need a way to pocket — let's use: tap = activate, hold = pocket
            // For now, single press = activate
            _isActive[team] = true;
            _activeTimer[team] = gamebreakerDuration;
            OnGamebreakerActivated?.Invoke(team);

            // VFX
            var vfx = FindAnyObjectByType<VFXManager>();
            if (vfx != null) vfx.TriggerGamebreakerActivation(team, 1);

            // Audio
            var audio = AudioManager.Instance;
            if (audio != null) audio.PlaySFX("gamebreaker_activate");

            return true;
        }

        if (_gamebreakerLevel[team] == 2 && !_isActive[team])
        {
            _isActive[team] = true;
            _activeTimer[team] = gamebreakerDuration;
            OnGamebreakerActivated?.Invoke(team);

            var vfx = FindAnyObjectByType<VFXManager>();
            if (vfx != null) vfx.TriggerGamebreakerActivation(team, 2);

            var audio = AudioManager.Instance;
            if (audio != null) audio.PlaySFX("gamebreaker_activate_l2");

            return true;
        }

        return false;
    }

    /// <summary>
    /// Pocket L1 gamebreaker (save it to work toward L2).
    /// </summary>
    public void PocketGamebreaker(int team)
    {
        if (_gamebreakerLevel[team] == 1)
        {
            _isPocketed[team] = true;
            _gamebreakerLevel[team] = 0; // reset level, keep earning
            _trickPoints[team] = 0;
        }
    }

    /// <summary>
    /// Opponent attempts to cancel a pocketed gamebreaker.
    /// </summary>
    public bool TryCancelPocketed(int targetTeam)
    {
        if (!_isPocketed[targetTeam]) return false;

        // Tight timing window — caller must handle the input timing check
        _isPocketed[targetTeam] = false;
        _gamebreakerLevel[targetTeam] = 0;
        _trickPoints[targetTeam] = 0;
        OnGamebreakerCancelled?.Invoke(targetTeam);
        return true;
    }

    /// <summary>
    /// Get the active gamebreaker level for a team (0 = none).
    /// </summary>
    public int GetActiveLevel(int team)
    {
        return _isActive[team] ? _gamebreakerLevel[team] : 0;
    }

    /// <summary>
    /// Consume the gamebreaker after a successful shot.
    /// </summary>
    public void Consume(int team)
    {
        _isActive[team] = false;
        _gamebreakerLevel[team] = 0;
        _trickPoints[team] = 0;
        _isPocketed[team] = false;
    }

    /// <summary>
    /// Is L2 gamebreaker active (unblockable)?
    /// </summary>
    public bool IsUnblockable(int team)
    {
        return _isActive[team] && _gamebreakerLevel[team] == 2;
    }

    /// <summary>
    /// Get fill percentage (0-1 for L1, 1-2 for toward L2).
    /// </summary>
    public float GetFillPercent(int team)
    {
        float percent = (float)_trickPoints[team] / pointsToFill;
        if (_isPocketed[team]) percent += 1f;
        return percent;
    }

    public void ResetAll()
    {
        for (int i = 0; i < 2; i++)
        {
            _trickPoints[i] = 0;
            _gamebreakerLevel[i] = 0;
            _isActive[i] = false;
            _activeTimer[i] = 0;
            _isPocketed[i] = false;
        }
    }
}
