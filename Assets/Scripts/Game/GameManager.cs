using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Central game manager — handles game flow, team setup, possession, and coordination.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Team Setup")]
    public List<PlayerStats> team0Roster = new List<PlayerStats>();
    public List<PlayerStats> team1Roster = new List<PlayerStats>();

    [Header("Spawn Points")]
    public Transform[] team0SpawnPoints;
    public Transform[] team1SpawnPoints;
    public Transform halfCourtPoint;
    public Transform leftBasket;
    public Transform rightBasket;

    [Header("Prefabs")]
    public GameObject playerPrefab;
    public GameObject ballPrefab;

    [Header("Game State")]
    public bool isPlaying;
    public int possessionTeam;

    [Header("Practice Mode")]
    public bool practiceMode; // solo player, no AI, no shot clock

    [Header("Player Scale")]
    public float playerScale = 1f; // scale multiplier for spawned players (1 = use FBX import size)

    // References
    public List<PlayerController> Team0Players { get; private set; } = new List<PlayerController>();
    public List<PlayerController> Team1Players { get; private set; } = new List<PlayerController>();
    public List<PlayerController> AllPlayers { get; private set; } = new List<PlayerController>();
    public PlayerController HumanPlayer { get; private set; }
    public BallController Ball { get; private set; }

    private ScoringManager _scoring;
    private TrickSystem _trickSystem;
    private GamebreakerMeter _gbMeter;
    private int _humanTeam = 0;
    private int _humanPlayerIndex = 0;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        _scoring = GetComponent<ScoringManager>();
        _trickSystem = GetComponent<TrickSystem>();
        _gbMeter = GetComponent<GamebreakerMeter>();

        if (_scoring != null)
        {
            _scoring.leftBasket = leftBasket;
            _scoring.rightBasket = rightBasket;
        }

        // Check practice mode from GameSettings
        if (GameSettings.PracticeMode)
            practiceMode = true;

        if (!practiceMode)
        {
            // Override rosters if coming from Team Select screen
            if (GameSettings.Team0Roster != null && GameSettings.Team0Roster.Count >= 3)
                team0Roster = GameSettings.Team0Roster;
            if (GameSettings.Team1Roster != null && GameSettings.Team1Roster.Count >= 3)
                team1Roster = GameSettings.Team1Roster;
        }

        // Disable shot clock in practice mode
        if (practiceMode && _scoring != null)
            _scoring.useShotClock = false;

        // Apply difficulty setting
        int diff = PlayerPrefs.GetInt("Difficulty", 1);
        GameSettings.Difficulty = (AIDifficulty)diff;

        StartCoroutine(InitializeGame());
    }

    IEnumerator InitializeGame()
    {
        yield return null; // wait one frame for everything to initialize

        // Find Court_Real hoops if basket references are missing
        if (leftBasket == null || rightBasket == null)
            FindCourtRealHoops();

        if (practiceMode)
            SpawnPracticePlayer();
        else
            SpawnTeams();

        SpawnBall();
        SetupCamera();

        yield return new WaitForSeconds(0.5f);

        StartGame();
    }

    void FindCourtRealHoops()
    {
        GameObject courtReal = GameObject.Find("Court_Real");
        if (courtReal == null) return;

        // Copy to array first to avoid collection modification errors
        Transform[] allTransforms = courtReal.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < allTransforms.Length; i++)
        {
            if (allTransforms[i] == null) continue;
            if (allTransforms[i].name == "BasketballHoop" && leftBasket == null)
            {
                leftBasket = allTransforms[i];
                Debug.Log($"Found left basket: {allTransforms[i].name} at {allTransforms[i].position}");
            }
            else if (allTransforms[i].name == "BasketballHoop_1" && rightBasket == null)
            {
                rightBasket = allTransforms[i];
                Debug.Log($"Found right basket: {allTransforms[i].name} at {allTransforms[i].position}");
            }
        }

        // Also set on ScoringManager
        var scoring = GetComponent<ScoringManager>();
        if (scoring != null)
        {
            if (leftBasket != null) scoring.leftBasket = leftBasket;
            if (rightBasket != null) scoring.rightBasket = rightBasket;
        }
    }

    void SpawnTeams()
    {
        // Spawn team 0 (human team by default)
        for (int i = 0; i < team0Roster.Count && i < 3; i++)
        {
            Vector3 spawnPos = team0SpawnPoints != null && i < team0SpawnPoints.Length
                ? team0SpawnPoints[i].position
                : new Vector3(-5f + i * 3f, 0f, -3f);

            GameObject playerObj = Instantiate(playerPrefab, spawnPos, Quaternion.identity);
            if (playerScale != 1f) playerObj.transform.localScale = Vector3.one * playerScale;
            PlayerController pc = playerObj.GetComponent<PlayerController>();
            pc.stats = team0Roster[i];
            pc.teamIndex = 0;
            pc.gameManager = this;
            pc.trickSystem = _trickSystem;
            pc.targetBasket = rightBasket; // team 0 attacks right

            // Set up visual colors
            SetPlayerColors(playerObj, team0Roster[i], new Color(0.2f, 0.4f, 0.9f)); // blue

            if (i == 0)
            {
                // First player is human-controlled
                var ai = playerObj.GetComponent<AIController>();
                if (ai != null) Destroy(ai);
                if (playerObj.GetComponent<HumanInput>() == null)
                    playerObj.AddComponent<HumanInput>();
                pc.isHumanControlled = true;
                HumanPlayer = pc;
            }

            playerObj.name = $"Team0_{team0Roster[i].playerName}";
            Team0Players.Add(pc);
            AllPlayers.Add(pc);
        }

        // Spawn team 1 (CPU)
        for (int i = 0; i < team1Roster.Count && i < 3; i++)
        {
            Vector3 spawnPos = team1SpawnPoints != null && i < team1SpawnPoints.Length
                ? team1SpawnPoints[i].position
                : new Vector3(-5f + i * 3f, 0f, 3f);

            GameObject playerObj = Instantiate(playerPrefab, spawnPos, Quaternion.identity);
            if (playerScale != 1f) playerObj.transform.localScale = Vector3.one * playerScale;
            PlayerController pc = playerObj.GetComponent<PlayerController>();
            pc.stats = team1Roster[i];
            pc.teamIndex = 1;
            pc.gameManager = this;
            pc.trickSystem = _trickSystem;
            pc.targetBasket = leftBasket; // team 1 attacks left

            SetPlayerColors(playerObj, team1Roster[i], new Color(0.9f, 0.2f, 0.2f)); // red

            playerObj.name = $"Team1_{team1Roster[i].playerName}";
            Team1Players.Add(pc);
            AllPlayers.Add(pc);
        }
    }

    void SpawnPracticePlayer()
    {
        Vector3 spawnPos = halfCourtPoint != null ? halfCourtPoint.position : Vector3.zero;

        GameObject playerObj = Instantiate(playerPrefab, spawnPos, Quaternion.identity);
        playerObj.transform.localScale = Vector3.one * playerScale;
        PlayerController pc = playerObj.GetComponent<PlayerController>();

        // Use first roster player or a default
        if (team0Roster.Count > 0)
            pc.stats = team0Roster[0];

        pc.teamIndex = 0;
        pc.gameManager = this;
        pc.trickSystem = _trickSystem;
        pc.targetBasket = rightBasket;

        // Human controlled — remove AI
        var ai = playerObj.GetComponent<AIController>();
        if (ai != null) Destroy(ai);
        if (playerObj.GetComponent<HumanInput>() == null)
            playerObj.AddComponent<HumanInput>();
        pc.isHumanControlled = true;
        HumanPlayer = pc;

        SetPlayerColors(playerObj, pc.stats, new Color(0.2f, 0.4f, 0.9f));
        playerObj.name = "Practice_Player";
        Team0Players.Add(pc);
        AllPlayers.Add(pc);

        Debug.Log("Practice mode: 1 player spawned, no AI, no shot clock");
    }

    void SetPlayerColors(GameObject playerObj, PlayerStats stats, Color teamColor)
    {
        // Color the placeholder model based on team
        Renderer[] renderers = playerObj.GetComponentsInChildren<Renderer>();
        foreach (var r in renderers)
        {
            if (r.gameObject.name.Contains("Body") || r.gameObject.name.Contains("Jersey"))
            {
                var mat = new Material(r.sharedMaterial);
                mat.color = teamColor;
                r.material = mat;
            }
            else if (r.gameObject.name.Contains("Shorts") || r.gameObject.name.Contains("Legs"))
            {
                var mat = new Material(r.sharedMaterial);
                mat.color = teamColor * 0.7f;
                r.material = mat;
            }
        }
    }

    void SpawnBall()
    {
        Vector3 spawnPos = halfCourtPoint != null ? halfCourtPoint.position + Vector3.up : Vector3.up;
        GameObject ballObj = Instantiate(ballPrefab, spawnPos, Quaternion.identity);
        Ball = ballObj.GetComponent<BallController>();
        ballObj.name = "Basketball";

        // Give all players a reference to the ball
        foreach (var p in AllPlayers)
            p.ball = Ball;
    }

    void SetupCamera()
    {
        StreetCamera cam = FindAnyObjectByType<StreetCamera>();
        if (cam != null && HumanPlayer != null)
        {
            cam.SetTarget(HumanPlayer.transform);
        }
    }

    void StartGame()
    {
        isPlaying = true;

        // Give ball to team 0 point guard
        if (Team0Players.Count > 0 && Ball != null)
        {
            possessionTeam = 0;
            Team0Players[0].ReceiveBall(Ball);
            if (_scoring != null) _scoring.PossessionTeam = 0;
        }
    }

    // ─── GAME FLOW ───

    /// <summary>
    /// Called after a score — reset positions and give ball to the specified team.
    /// </summary>
    public void OnScoreComplete(int newPossessionTeam)
    {
        StartCoroutine(ResetAfterScore(newPossessionTeam));
    }

    IEnumerator ResetAfterScore(int newPossessionTeam)
    {
        isPlaying = false;

        // Brief pause
        yield return new WaitForSeconds(1.5f);

        // Reset player positions
        for (int i = 0; i < Team0Players.Count; i++)
        {
            Vector3 pos = team0SpawnPoints != null && i < team0SpawnPoints.Length
                ? team0SpawnPoints[i].position
                : new Vector3(-5f + i * 3f, 0f, -3f);
            Team0Players[i].GetComponent<CharacterController>().enabled = false;
            Team0Players[i].transform.position = pos;
            Team0Players[i].GetComponent<CharacterController>().enabled = true;
            Team0Players[i].hasBall = false;
        }

        for (int i = 0; i < Team1Players.Count; i++)
        {
            Vector3 pos = team1SpawnPoints != null && i < team1SpawnPoints.Length
                ? team1SpawnPoints[i].position
                : new Vector3(-5f + i * 3f, 0f, 3f);
            Team1Players[i].GetComponent<CharacterController>().enabled = false;
            Team1Players[i].transform.position = pos;
            Team1Players[i].GetComponent<CharacterController>().enabled = true;
            Team1Players[i].hasBall = false;
        }

        // Give ball to first player on possession team at half court
        possessionTeam = newPossessionTeam;
        if (_scoring != null) _scoring.PossessionTeam = newPossessionTeam;

        var possTeam = newPossessionTeam == 0 ? Team0Players : Team1Players;
        if (possTeam.Count > 0)
        {
            Vector3 halfCourt = halfCourtPoint != null ? halfCourtPoint.position : Vector3.zero;
            Ball.ResetToPosition(halfCourt + Vector3.up);
            yield return new WaitForSeconds(0.2f);
            possTeam[0].ReceiveBall(Ball);
        }

        if (_scoring != null) _scoring.ResetShotClock();
        isPlaying = true;
    }

    /// <summary>
    /// Called when possession changes (steal, turnover).
    /// </summary>
    public void OnPossessionChange(int newTeam)
    {
        possessionTeam = newTeam;
        if (_scoring != null)
        {
            _scoring.PossessionTeam = newTeam;
            _scoring.ResetShotClock();
        }

        // Update camera target
        StreetCamera cam = FindAnyObjectByType<StreetCamera>();
        if (cam != null)
        {
            PlayerController ballHandler = null;
            foreach (var p in AllPlayers)
            {
                if (p.hasBall) { ballHandler = p; break; }
            }
            if (ballHandler != null)
            {
                if (ballHandler.isHumanControlled || ballHandler.teamIndex == _humanTeam)
                    cam.SetTarget(ballHandler.transform);
            }
        }
    }

    /// <summary>
    /// Switch which player the human controls on their team.
    /// </summary>
    public void SwitchControlledPlayer(int team)
    {
        if (team != _humanTeam) return;

        var teamPlayers = team == 0 ? Team0Players : Team1Players;
        if (teamPlayers.Count <= 1) return;

        // Find the player closest to the ball
        PlayerController closest = null;
        float closestDist = float.MaxValue;

        foreach (var p in teamPlayers)
        {
            if (p == HumanPlayer) continue;
            float dist = Ball != null
                ? Vector3.Distance(p.transform.position, Ball.transform.position)
                : 999f;
            if (dist < closestDist)
            {
                closestDist = dist;
                closest = p;
            }
        }

        if (closest == null) return;

        // Remove human control from current
        if (HumanPlayer != null)
        {
            var input = HumanPlayer.GetComponent<HumanInput>();
            if (input != null) Destroy(input);
            HumanPlayer.isHumanControlled = false;
            if (HumanPlayer.GetComponent<AIController>() == null)
                HumanPlayer.gameObject.AddComponent<AIController>();
        }

        // Add human control to new player
        var aiComp = closest.GetComponent<AIController>();
        if (aiComp != null) Destroy(aiComp);
        if (closest.GetComponent<HumanInput>() == null)
            closest.gameObject.AddComponent<HumanInput>();
        closest.isHumanControlled = true;
        HumanPlayer = closest;

        // Update camera
        StreetCamera cam = FindAnyObjectByType<StreetCamera>();
        if (cam != null) cam.SetTarget(closest.transform);
    }

    /// <summary>
    /// Try to activate gamebreaker for a team.
    /// </summary>
    public void AttemptGamebreaker(int team)
    {
        if (_gbMeter != null)
            _gbMeter.TryActivate(team);
    }

    /// <summary>
    /// Get active gamebreaker level for a team.
    /// </summary>
    public int GetActiveGamebreakerLevel(int team)
    {
        return _gbMeter != null ? _gbMeter.GetActiveLevel(team) : 0;
    }

    /// <summary>
    /// Consume gamebreaker after a scored shot.
    /// </summary>
    public void ConsumeGamebreaker(int team)
    {
        if (_gbMeter != null)
            _gbMeter.Consume(team);
    }

    /// <summary>
    /// End the game and show results.
    /// </summary>
    public void EndGame(int winningTeam)
    {
        isPlaying = false;

        // Find MVP (most trick points — simplified)
        var hud = FindAnyObjectByType<GameHUD>();
        if (hud != null)
        {
            string winner = winningTeam == 0 ? "TEAM BLUE" : "TEAM RED";
            int score0 = _scoring != null ? _scoring.Team0Score : 0;
            int score1 = _scoring != null ? _scoring.Team1Score : 0;
            hud.ShowGameOver(winner, score0, score1);
        }
    }

    /// <summary>
    /// Restart the current game.
    /// </summary>
    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>
    /// Return to main menu.
    /// </summary>
    public void ReturnToMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}
