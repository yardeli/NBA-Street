using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Helper to wire the Team Select button on the main menu to load the TeamSelect scene,
/// and close the settings panel.
/// </summary>
public class TeamSelectNavigation : MonoBehaviour
{
    public Button teamSelectButton;
    public Button closeSettingsButton;

    void Start()
    {
        if (teamSelectButton != null)
            teamSelectButton.onClick.AddListener(() => SceneManager.LoadScene("TeamSelect"));

        if (closeSettingsButton != null)
        {
            closeSettingsButton.onClick.AddListener(() =>
            {
                // Find settings panel and hide it
                var menuUI = GetComponent<MainMenuUI>();
                if (menuUI != null && menuUI.settingsPanel != null)
                    menuUI.settingsPanel.SetActive(false);
            });
        }
    }
}
