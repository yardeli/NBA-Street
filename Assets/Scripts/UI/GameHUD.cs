using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// In-game HUD — scoreboard, shot clock, gamebreaker meters, trick popups,
/// player indicators, turbo meter. Urban/street art aesthetic.
/// </summary>
public class GameHUD : MonoBehaviour
{
    [Header("Scoreboard")]
    public Text team0ScoreText;
    public Text team1ScoreText;
    public Text gameInfoText;     // "First to 21"

    [Header("Shot Clock")]
    public Text shotClockText;

    [Header("Gamebreaker Meters")]
    public Slider team0GBSlider;
    public Slider team1GBSlider;
    public Image team0GBFill;
    public Image team1GBFill;
    public Text team0GBLabel;
    public Text team1GBLabel;

    [Header("Turbo Meter")]
    public Slider turboSlider;
    public Image turboFill;

    [Header("Trick Popup")]
    public GameObject trickPopupPrefab;
    public Canvas worldCanvas;     // world-space canvas for floating text

    [Header("Game Over")]
    public GameObject gameOverPanel;
    public Text winnerText;
    public Text finalScoreText;
    public Button restartButton;
    public Button menuButton;

    [Header("Pause Menu")]
    public GameObject pausePanel;
    public Button resumeButton;
    public Button pauseRestartButton;
    public Button pauseMenuButton;

    [Header("Player Indicators")]
    public GameObject playerIndicatorPrefab;

    [Header("Colors")]
    public Color team0Color = new Color(0.2f, 0.4f, 0.9f);
    public Color team1Color = new Color(0.9f, 0.2f, 0.2f);
    public Color turboColor = new Color(0f, 0.9f, 0.4f);
    public Color gbReadyColor = new Color(1f, 0.85f, 0f);
    public Color gbActiveColor = new Color(1f, 0.5f, 0f);

    private ScoringManager _scoring;
    private GameManager _gameManager;
    private GamebreakerMeter _gbMeter;
    private bool _isPaused;

    // Active popups for pooling
    private List<TrickPopup> _activePopups = new List<TrickPopup>();

    void Start()
    {
        _scoring = FindAnyObjectByType<ScoringManager>();
        _gameManager = FindAnyObjectByType<GameManager>();
        _gbMeter = FindAnyObjectByType<GamebreakerMeter>();

        // Subscribe to events
        if (_scoring != null)
        {
            _scoring.OnScoreChanged.AddListener(OnScoreChanged);
            _scoring.OnGameWon.AddListener(OnGameWon);
        }

        if (_gbMeter != null)
        {
            _gbMeter.OnMeterUpdated.AddListener(OnGBMeterUpdated);
            _gbMeter.OnGamebreakerReady.AddListener(OnGBReady);
            _gbMeter.OnGamebreakerActivated.AddListener(OnGBActivated);
        }

        // Button listeners
        if (restartButton != null) restartButton.onClick.AddListener(() => _gameManager?.RestartGame());
        if (menuButton != null) menuButton.onClick.AddListener(() => _gameManager?.ReturnToMenu());
        if (resumeButton != null) resumeButton.onClick.AddListener(TogglePause);
        if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(() => { Time.timeScale = 1; _gameManager?.RestartGame(); });
        if (pauseMenuButton != null) pauseMenuButton.onClick.AddListener(() => { Time.timeScale = 1; _gameManager?.ReturnToMenu(); });

        // Hide panels
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);

        UpdateScoreDisplay(0, 0);
    }

    void Update()
    {
        // Shot clock
        if (_scoring != null && shotClockText != null)
        {
            float clock = _scoring.ShotClock;
            shotClockText.text = Mathf.CeilToInt(clock).ToString();
            shotClockText.color = clock < 5f ? Color.red : Color.white;
        }

        // Turbo meter
        if (_gameManager != null && _gameManager.HumanPlayer != null && turboSlider != null)
        {
            turboSlider.value = _gameManager.HumanPlayer.TurboPercent;
            if (turboFill != null)
            {
                turboFill.color = _gameManager.HumanPlayer.TurboPercent > 0.2f
                    ? turboColor
                    : Color.red;
            }
        }

        // Gamebreaker meter continuous update
        if (_gbMeter != null)
        {
            UpdateGBSlider(team0GBSlider, team0GBFill, 0);
            UpdateGBSlider(team1GBSlider, team1GBFill, 1);
        }

        // Pause
        if (Input.GetKeyDown(KeyCode.Escape))
            TogglePause();

        // Update popups
        UpdatePopups();
    }

    void UpdateGBSlider(Slider slider, Image fill, int team)
    {
        if (slider == null || _gbMeter == null) return;
        float percent = _gbMeter.GetFillPercent(team);
        slider.maxValue = 2f;
        slider.value = Mathf.Clamp(percent, 0f, 2f);

        if (fill != null)
        {
            int level = _gbMeter.GetActiveLevel(team);
            if (level > 0)
                fill.color = Color.Lerp(gbActiveColor, Color.white, Mathf.PingPong(Time.time * 3f, 0.5f));
            else if (percent >= 1f)
                fill.color = Color.Lerp(gbReadyColor, Color.white, Mathf.PingPong(Time.time * 2f, 0.3f));
            else
                fill.color = team == 0 ? team0Color : team1Color;
        }
    }

    // ─── EVENT HANDLERS ───

    void OnScoreChanged(int team, int newScore)
    {
        int score0 = _scoring.Team0Score;
        int score1 = _scoring.Team1Score;
        UpdateScoreDisplay(score0, score1);

        // Flash effect
        StartCoroutine(ScoreFlash(team));
    }

    void UpdateScoreDisplay(int score0, int score1)
    {
        if (team0ScoreText != null) team0ScoreText.text = score0.ToString();
        if (team1ScoreText != null) team1ScoreText.text = score1.ToString();
        if (gameInfoText != null) gameInfoText.text = "FIRST TO 21";
    }

    void OnGameWon(int winningTeam)
    {
        if (_gameManager != null)
            _gameManager.EndGame(winningTeam);
    }

    void OnGBMeterUpdated(int team, float percent)
    {
        // Slider updated in Update()
    }

    void OnGBReady(int team, int level)
    {
        Text label = team == 0 ? team0GBLabel : team1GBLabel;
        if (label != null)
        {
            label.text = level == 2 ? "GB LV2!" : "GB READY!";
            StartCoroutine(PulseText(label));
        }
    }

    void OnGBActivated(int team)
    {
        // Full screen flash
        StartCoroutine(ScreenFlash(team == 0 ? team0Color : team1Color));
    }

    // ─── PUBLIC API ───

    /// <summary>
    /// Show floating trick point text in world space.
    /// </summary>
    public void ShowTrickPopup(Vector3 worldPos, string text, int points)
    {
        if (trickPopupPrefab == null || worldCanvas == null) return;

        GameObject popup = Instantiate(trickPopupPrefab, worldCanvas.transform);
        TrickPopup tp = popup.GetComponent<TrickPopup>();
        if (tp == null) tp = popup.AddComponent<TrickPopup>();

        tp.Initialize(worldPos, text, points);
        _activePopups.Add(tp);
    }

    /// <summary>
    /// Show game over screen.
    /// </summary>
    public void ShowGameOver(string winner, int score0, int score1)
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            if (winnerText != null) winnerText.text = winner + " WINS!";
            if (finalScoreText != null) finalScoreText.text = $"{score0} - {score1}";
        }
    }

    void TogglePause()
    {
        _isPaused = !_isPaused;
        Time.timeScale = _isPaused ? 0f : 1f;
        if (pausePanel != null) pausePanel.SetActive(_isPaused);
    }

    // ─── EFFECTS ───

    void UpdatePopups()
    {
        _activePopups.RemoveAll(p => p == null);
    }

    IEnumerator ScoreFlash(int team)
    {
        Color flashColor = team == 0 ? team0Color : team1Color;
        Text scoreText = team == 0 ? team0ScoreText : team1ScoreText;

        if (scoreText != null)
        {
            Color origColor = scoreText.color;
            float origSize = scoreText.fontSize;

            scoreText.color = Color.white;
            scoreText.fontSize = (int)(origSize * 1.5f);

            yield return new WaitForSeconds(0.3f);

            float t = 0;
            while (t < 0.3f)
            {
                t += Time.deltaTime;
                scoreText.color = Color.Lerp(Color.white, origColor, t / 0.3f);
                scoreText.fontSize = (int)Mathf.Lerp(origSize * 1.5f, origSize, t / 0.3f);
                yield return null;
            }

            scoreText.color = origColor;
            scoreText.fontSize = (int)origSize;
        }
    }

    IEnumerator ScreenFlash(Color color)
    {
        // Create a temporary full-screen flash image
        GameObject flashObj = new GameObject("ScreenFlash");
        flashObj.transform.SetParent(transform, false);
        Image flash = flashObj.AddComponent<Image>();

        RectTransform rt = flashObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Color flashColor = color;
        flashColor.a = 0.5f;
        flash.color = flashColor;

        float t = 0;
        while (t < 0.5f)
        {
            t += Time.unscaledDeltaTime;
            flashColor.a = Mathf.Lerp(0.5f, 0f, t / 0.5f);
            flash.color = flashColor;
            yield return null;
        }

        Destroy(flashObj);
    }

    IEnumerator PulseText(Text text)
    {
        if (text == null) yield break;
        int origSize = text.fontSize;
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime;
            float scale = 1f + Mathf.Sin(t * Mathf.PI * 4f) * 0.3f;
            text.fontSize = (int)(origSize * scale);
            yield return null;
        }
        text.fontSize = origSize;
    }
}
