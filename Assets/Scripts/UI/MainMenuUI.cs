using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Main menu screen — Play, Team Select, Settings, Quit.
/// Urban/street art aesthetic with bold fonts and spray-paint accents.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    [Header("Buttons")]
    public Button playButton;
    public Button practiceButton;
    public Button settingsButton;
    public Button quitButton;

    [Header("Panels")]
    public GameObject settingsPanel;

    [Header("Settings")]
    public Slider shotClockToggle;
    public Slider difficultySlider;
    public Text difficultyLabel;

    void Start()
    {
        if (playButton != null)
            playButton.onClick.AddListener(OnPlay);
        if (practiceButton != null)
            practiceButton.onClick.AddListener(OnPractice);
        if (settingsButton != null)
            settingsButton.onClick.AddListener(ToggleSettings);
        if (quitButton != null)
            quitButton.onClick.AddListener(OnQuit);

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        if (difficultySlider != null)
        {
            difficultySlider.minValue = 0;
            difficultySlider.maxValue = 3;
            difficultySlider.wholeNumbers = true;
            difficultySlider.value = PlayerPrefs.GetInt("Difficulty", 1);
            difficultySlider.onValueChanged.AddListener(OnDifficultyChanged);
            UpdateDifficultyLabel((int)difficultySlider.value);
        }
    }

    void OnPlay()
    {
        GameSettings.PracticeMode = false;
        SceneManager.LoadScene("MainCourt");
    }

    void OnPractice()
    {
        GameSettings.PracticeMode = true;
        SceneManager.LoadScene("MainCourt");
    }

    void ToggleSettings()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(!settingsPanel.activeSelf);
    }

    void OnDifficultyChanged(float val)
    {
        int diff = (int)val;
        PlayerPrefs.SetInt("Difficulty", diff);
        UpdateDifficultyLabel(diff);
    }

    void UpdateDifficultyLabel(int diff)
    {
        if (difficultyLabel == null) return;
        difficultyLabel.text = diff switch
        {
            0 => "EASY",
            1 => "MEDIUM",
            2 => "HARD",
            3 => "LEGEND",
            _ => "MEDIUM"
        };
    }

    void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
