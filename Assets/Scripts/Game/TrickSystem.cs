using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The heart of the game — combo-based trick system like Tony Hawk meets fighting game inputs.
/// Manages trick execution, combo chains, and trick point popups.
/// </summary>
public class TrickSystem : MonoBehaviour
{
    [Header("Trick Database")]
    public List<TrickDefinition> allTricks = new List<TrickDefinition>();

    [Header("Combo Settings")]
    public float comboWindowTime = 1.8f;  // wider window for chains — NBA Street was forgiving
    public int maxComboMultiplier = 6;    // higher max for bigger combos
    public float offTheHeezayRange = 2.5f;// wider range for bouncing ball off defender head

    [Header("Events")]
    public UnityEvent<PlayerController, int, string> OnTrickPointsAwarded; // player, points, trickName
    public UnityEvent<int, int> OnComboUpdate; // teamIndex, multiplier

    // Per-player combo tracking
    private Dictionary<PlayerController, ComboState> _comboStates = new Dictionary<PlayerController, ComboState>();
    private Dictionary<PlayerController, float> _trickCooldowns = new Dictionary<PlayerController, float>();

    // Reference to gamebreaker meter
    private GamebreakerMeter _gamebreakerMeter;

    void Start()
    {
        _gamebreakerMeter = FindAnyObjectByType<GamebreakerMeter>();
    }

    void Update()
    {
        // Update combo timers
        List<PlayerController> expired = new List<PlayerController>();
        foreach (var kvp in _comboStates)
        {
            var state = kvp.Value;
            state.timer -= Time.deltaTime;
            if (state.timer <= 0f)
            {
                // Combo expired — bank the points
                BankComboPoints(kvp.Key, state);
                expired.Add(kvp.Key);
            }
        }
        foreach (var p in expired)
            _comboStates.Remove(p);

        // Update cooldowns — copy keys to avoid modifying dict during iteration
        List<PlayerController> cooldownDone = new List<PlayerController>();
        var cooldownKeys = new List<PlayerController>(_trickCooldowns.Keys);
        for (int i = 0; i < cooldownKeys.Count; i++)
        {
            var key = cooldownKeys[i];
            float val = _trickCooldowns[key] - Time.deltaTime;
            _trickCooldowns[key] = val;
            if (val <= 0)
                cooldownDone.Add(key);
        }
        foreach (var p in cooldownDone)
            _trickCooldowns.Remove(p);
    }

    /// <summary>
    /// Attempt to perform a trick. Called by PlayerController.
    /// </summary>
    public void AttemptTrick(PlayerController player, bool isSprinting, Vector3 moveDir)
    {
        // Check cooldown
        if (_trickCooldowns.ContainsKey(player)) return;

        // Determine input type
        TrickInput input = DetermineInput(isSprinting, moveDir);

        // Check for Off the Heezay opportunity
        if (isSprinting && input == TrickInput.TurboTrickForward)
        {
            if (TryOffTheHeezay(player)) return;
        }

        // Find matching trick
        TrickDefinition trick = FindMatchingTrick(input, player);
        if (trick == null) return;

        // Check handling requirement
        if (player.stats != null && player.stats.handling < trick.minHandlingRequired)
            return;

        // Execute the trick
        ExecuteTrick(player, trick);
    }

    TrickInput DetermineInput(bool sprinting, Vector3 moveDir)
    {
        if (!sprinting)
            return TrickInput.TapTrick;

        if (moveDir.magnitude < 0.1f)
            return TrickInput.TurboTrick;

        // Determine primary direction
        float absX = Mathf.Abs(moveDir.x);
        float absZ = Mathf.Abs(moveDir.z);

        if (absX > absZ)
            return moveDir.x > 0 ? TrickInput.TurboTrickRight : TrickInput.TurboTrickLeft;
        else
            return moveDir.z > 0 ? TrickInput.TurboTrickForward : TrickInput.TurboTrickBack;
    }

    // ─── INLINE FALLBACK TRICK TABLE ───
    // Used when ScriptableObject TrickDefinitions aren't assigned
    private static readonly (string name, TrickInput input, int points, float duration, float handling, string display)[] _fallbackTricks =
    {
        ("BasicCrossover",     TrickInput.TapTrick,           500,  0.35f, 0f, "CROSSOVER"),
        ("Hesitation",         TrickInput.TapTrick,           600,  0.3f,  0f, "HESITATION"),
        ("StutterStep",        TrickInput.TapTrick,           550,  0.3f,  0f, "STUTTER STEP"),
        ("SpinMove",           TrickInput.TurboTrick,         2000, 0.45f, 3f, "SPIN MOVE"),
        ("BehindTheBack",      TrickInput.TurboTrick,         1800, 0.4f,  2f, "BEHIND THE BACK"),
        ("ThroughTheLegs",     TrickInput.TurboTrickLeft,     2200, 0.4f,  4f, "THROUGH THE LEGS"),
        ("KillerCrossover",    TrickInput.TurboTrickRight,    2500, 0.45f, 5f, "KILLER CROSSOVER"),
        ("Shamgod",            TrickInput.TurboTrickForward,  5000, 0.5f,  7f, "SHAMGOD"),
        ("DoubleBack",         TrickInput.TurboTrickBack,     3000, 0.45f, 5f, "DOUBLE BACK"),
    };

    TrickDefinition FindMatchingTrick(TrickInput input, PlayerController player)
    {
        // First try ScriptableObject tricks
        List<TrickDefinition> matches = new List<TrickDefinition>();
        foreach (var trick in allTricks)
        {
            if (trick.inputCombo == input && trick.trickType == TrickType.Dribble)
            {
                if (player.stats == null || player.stats.handling >= trick.minHandlingRequired)
                    matches.Add(trick);
            }
        }

        if (matches.Count > 0)
            return matches[Random.Range(0, matches.Count)];

        // Fallback: try any SO trick
        foreach (var trick in allTricks)
        {
            if (trick.trickType == TrickType.Dribble &&
                (player.stats == null || player.stats.handling >= trick.minHandlingRequired))
                matches.Add(trick);
        }
        if (matches.Count > 0)
            return matches[Random.Range(0, matches.Count)];

        // No SOs available: use inline fallback table
        return CreateFallbackTrick(input, player);
    }

    TrickDefinition CreateFallbackTrick(TrickInput input, PlayerController player)
    {
        float handling = player.stats != null ? player.stats.handling : 5f;

        // Find matching tricks from fallback table
        List<int> matchingIndices = new List<int>();
        for (int i = 0; i < _fallbackTricks.Length; i++)
        {
            if (_fallbackTricks[i].input == input && handling >= _fallbackTricks[i].handling)
                matchingIndices.Add(i);
        }

        // Fallback to any basic trick if no exact match
        if (matchingIndices.Count == 0)
        {
            for (int i = 0; i < _fallbackTricks.Length; i++)
            {
                if (_fallbackTricks[i].input == TrickInput.TapTrick)
                    matchingIndices.Add(i);
            }
        }

        if (matchingIndices.Count == 0) return null;

        var selected = _fallbackTricks[matchingIndices[Random.Range(0, matchingIndices.Count)]];

        // Create a temporary TrickDefinition (not saved to disk)
        var td = ScriptableObject.CreateInstance<TrickDefinition>();
        td.trickName = selected.name;
        td.displayName = selected.display;
        td.trickType = TrickType.Dribble;
        td.inputCombo = selected.input;
        td.trickPoints = selected.points;
        td.duration = selected.duration;
        td.cooldownTime = 0.3f;
        td.canBeCountered = selected.points >= 2000;
        td.counterWindow = 0.3f;
        td.minHandlingRequired = selected.handling;
        return td;
    }

    void ExecuteTrick(PlayerController player, TrickDefinition trick)
    {
        // Lock the player during the trick
        player.LockAction(trick.duration);

        // Set cooldown
        _trickCooldowns[player] = trick.cooldownTime;

        // Animate
        var animator = player.GetComponent<PlayerAnimator>();
        if (animator != null)
            animator.TriggerTrickAnimation(trick.trickName);

        // Add to combo
        AddToCombo(player, trick.trickPoints, trick.displayName);

        // Audio
        var audio = AudioManager.Instance;
        if (audio != null)
        {
            audio.PlaySFX("trick_" + trick.trickType.ToString().ToLower());
            if (trick.trickPoints >= 5000)
                audio.PlaySFX("crowd_ooh");
        }

        // Camera zoom for big tricks
        if (trick.trickPoints >= 2000)
        {
            var cam = FindAnyObjectByType<StreetCamera>();
            if (cam != null) cam.TriggerTrickZoom();
        }
    }

    bool TryOffTheHeezay(PlayerController player)
    {
        // Find a nearby defender to bounce the ball off their head
        var allPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        foreach (var p in allPlayers)
        {
            if (p.teamIndex == player.teamIndex) continue;

            float dist = Vector3.Distance(player.transform.position, p.transform.position);
            if (dist > offTheHeezayRange) continue;

            // Off the Heezay!
            player.LockAction(0.8f);

            // Ball bounces off defender's head then back
            if (player.ball != null)
            {
                StartCoroutine(OffTheHeezaySequence(player, p));
            }

            AwardPoints(player, 10000, "OFF THE HEEZAY!");

            // Defender stumbles
            p.TriggerStumble();

            var cam = FindAnyObjectByType<StreetCamera>();
            if (cam != null)
            {
                cam.TriggerTrickZoom();
                cam.Shake(0.25f);
            }

            // VFX
            var vfx = FindAnyObjectByType<VFXManager>();
            if (vfx != null)
                vfx.TriggerAnkleBreaker(p.transform.position);

            return true;
        }
        return false;
    }

    System.Collections.IEnumerator OffTheHeezaySequence(PlayerController player, PlayerController victim)
    {
        BallController ball = player.ball;
        if (ball == null) yield break;

        // Ball flies to victim's head
        Vector3 headPos = victim.transform.position + Vector3.up * 1.8f;
        float t = 0;
        Vector3 startPos = ball.transform.position;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            ball.transform.position = Vector3.Lerp(startPos, headPos, t / 0.3f);
            yield return null;
        }

        // Bounce back
        t = 0;
        startPos = ball.transform.position;
        Vector3 returnPos = player.ballHoldPoint != null ? player.ballHoldPoint.position : player.transform.position + Vector3.up;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            ball.transform.position = Vector3.Lerp(startPos, returnPos, t / 0.3f);
            yield return null;
        }

        // Ball back in hand
        ball.SetHolder(player);
    }

    // ─── COMBO SYSTEM ───

    void AddToCombo(PlayerController player, int points, string trickName)
    {
        if (!_comboStates.ContainsKey(player))
        {
            _comboStates[player] = new ComboState();
        }

        var state = _comboStates[player];
        state.multiplier = Mathf.Min(state.multiplier + 1, maxComboMultiplier);
        state.timer = comboWindowTime;

        int finalPoints = points * state.multiplier;
        state.totalPoints += finalPoints;

        // Show popup
        string popup = state.multiplier > 1
            ? $"+{finalPoints} {trickName} x{state.multiplier} COMBO!"
            : $"+{finalPoints} {trickName}!";

        OnTrickPointsAwarded?.Invoke(player, finalPoints, popup);
        OnComboUpdate?.Invoke(player.teamIndex, state.multiplier);

        // Feed into gamebreaker meter
        if (_gamebreakerMeter != null)
            _gamebreakerMeter.AddTrickPoints(player.teamIndex, finalPoints);

        // Show floating text
        var hud = FindAnyObjectByType<GameHUD>();
        if (hud != null)
            hud.ShowTrickPopup(player.transform.position + Vector3.up * 2.5f, popup, finalPoints);
    }

    void BankComboPoints(PlayerController player, ComboState state)
    {
        // Combo ended — points already fed to gamebreaker meter incrementally
        OnComboUpdate?.Invoke(player.teamIndex, 0);
    }

    /// <summary>
    /// Award points directly (for steals, blocks, etc. — not part of trick combos).
    /// </summary>
    public void AwardPoints(PlayerController player, int points, string label)
    {
        OnTrickPointsAwarded?.Invoke(player, points, label);

        if (_gamebreakerMeter != null)
            _gamebreakerMeter.AddTrickPoints(player.teamIndex, points);

        var hud = FindAnyObjectByType<GameHUD>();
        if (hud != null)
            hud.ShowTrickPopup(player.transform.position + Vector3.up * 2.5f, $"+{points} {label}", points);
    }

    private class ComboState
    {
        public int multiplier = 0;
        public int totalPoints = 0;
        public float timer = 0f;
    }
}
