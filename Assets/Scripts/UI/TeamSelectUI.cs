using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Team selection screen — pick 3 players per team, view stat bars.
/// </summary>
public class TeamSelectUI : MonoBehaviour
{
    [Header("Player Database")]
    public List<PlayerStats> availablePlayers = new List<PlayerStats>();

    [Header("UI References")]
    public Transform playerListContainer;   // parent for player buttons
    public GameObject playerCardPrefab;
    public Text team0NamesText;
    public Text team1NamesText;
    public Button startGameButton;
    public Button backButton;

    [Header("Stat Display")]
    public Text selectedNameText;
    public Slider speedBar;
    public Slider handlingBar;
    public Slider shootingBar;
    public Slider dunkingBar;
    public Slider blockingBar;
    public Slider stealingBar;
    public Slider trickinessBar;
    public Text overallText;

    // Selected teams
    private List<PlayerStats> _team0 = new List<PlayerStats>();
    private List<PlayerStats> _team1 = new List<PlayerStats>();
    private int _selectingTeam = 0; // 0 = selecting for team 0, 1 = for team 1

    void Start()
    {
        if (startGameButton != null)
        {
            startGameButton.onClick.AddListener(StartGame);
            startGameButton.interactable = false;
        }

        if (backButton != null)
            backButton.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));

        PopulatePlayerList();
        UpdateTeamDisplay();
    }

    void PopulatePlayerList()
    {
        if (playerListContainer == null || playerCardPrefab == null) return;

        foreach (var stats in availablePlayers)
        {
            GameObject card = Instantiate(playerCardPrefab, playerListContainer);
            Text nameText = card.GetComponentInChildren<Text>();
            if (nameText != null) nameText.text = stats.playerName;

            Button btn = card.GetComponent<Button>();
            if (btn != null)
            {
                PlayerStats capturedStats = stats;
                btn.onClick.AddListener(() => SelectPlayer(capturedStats));
            }
        }
    }

    void SelectPlayer(PlayerStats stats)
    {
        // Show stats
        ShowPlayerStats(stats);

        // Add to current team
        if (_selectingTeam == 0 && _team0.Count < 3 && !_team0.Contains(stats) && !_team1.Contains(stats))
        {
            _team0.Add(stats);
            if (_team0.Count >= 3) _selectingTeam = 1;
        }
        else if (_selectingTeam == 1 && _team1.Count < 3 && !_team0.Contains(stats) && !_team1.Contains(stats))
        {
            _team1.Add(stats);
        }

        UpdateTeamDisplay();

        if (startGameButton != null)
            startGameButton.interactable = _team0.Count >= 3 && _team1.Count >= 3;
    }

    void ShowPlayerStats(PlayerStats stats)
    {
        if (selectedNameText != null) selectedNameText.text = stats.playerName;
        if (speedBar != null) { speedBar.maxValue = 10; speedBar.value = stats.speed; }
        if (handlingBar != null) { handlingBar.maxValue = 10; handlingBar.value = stats.handling; }
        if (shootingBar != null) { shootingBar.maxValue = 10; shootingBar.value = stats.shooting; }
        if (dunkingBar != null) { dunkingBar.maxValue = 10; dunkingBar.value = stats.dunking; }
        if (blockingBar != null) { blockingBar.maxValue = 10; blockingBar.value = stats.blocking; }
        if (stealingBar != null) { stealingBar.maxValue = 10; stealingBar.value = stats.stealing; }
        if (trickinessBar != null) { trickinessBar.maxValue = 10; trickinessBar.value = stats.trickiness; }
        if (overallText != null) overallText.text = $"OVR: {stats.Overall:F1}";
    }

    void UpdateTeamDisplay()
    {
        if (team0NamesText != null)
        {
            string names = "TEAM BLUE:\n";
            foreach (var p in _team0) names += p.playerName + "\n";
            if (_team0.Count < 3) names += $"(pick {3 - _team0.Count} more)";
            team0NamesText.text = names;
        }

        if (team1NamesText != null)
        {
            string names = "TEAM RED:\n";
            foreach (var p in _team1) names += p.playerName + "\n";
            if (_selectingTeam == 1 && _team1.Count < 3)
                names += $"(pick {3 - _team1.Count} more)";
            team1NamesText.text = names;
        }
    }

    void StartGame()
    {
        // Store selections for GameManager to read
        GameSettings.Team0Roster = new List<PlayerStats>(_team0);
        GameSettings.Team1Roster = new List<PlayerStats>(_team1);
        SceneManager.LoadScene("MainCourt");
    }
}

/// <summary>
/// Static class to pass settings between scenes.
/// </summary>
public static class GameSettings
{
    public static List<PlayerStats> Team0Roster;
    public static List<PlayerStats> Team1Roster;
    public static AIDifficulty Difficulty = AIDifficulty.Medium;
    public static bool PracticeMode;
}
