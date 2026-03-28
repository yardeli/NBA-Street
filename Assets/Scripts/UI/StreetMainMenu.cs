using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// NBA Street V3-style main menu. W/S or Up/Down to navigate, Enter/Space to select.
/// Only two options: PLAY and PRACTICE.
/// </summary>
public class StreetMainMenu : MonoBehaviour
{
    [Header("Menu Items")]
    public Text[] menuLabels;           // text components for each option
    public Image[] selectorIcons;       // green "A" circles for each option
    public Image headerBar;

    [Header("Colors")]
    public Color selectedColor = Color.white;
    public Color unselectedColor = new Color(0.5f, 0.5f, 0.5f);
    public Color selectorGreen = new Color(0.2f, 0.8f, 0.2f);

    [Header("Audio")]
    public AudioSource menuAudio;

    private int _selectedIndex = 0;
    private int _itemCount;
    private float _inputCooldown;

    void Start()
    {
        _itemCount = menuLabels != null ? menuLabels.Length : 0;
        UpdateVisuals();

        // Create audio source if not assigned
        if (menuAudio == null)
        {
            menuAudio = gameObject.AddComponent<AudioSource>();
            menuAudio.playOnAwake = false;
        }
    }

    void Update()
    {
        _inputCooldown -= Time.unscaledDeltaTime;
        if (_inputCooldown > 0) return;

        // Navigate with W/S or Up/Down arrows
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
        {
            _selectedIndex = (_selectedIndex - 1 + _itemCount) % _itemCount;
            _inputCooldown = 0.15f;
            PlayNavSound();
            UpdateVisuals();
        }
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
        {
            _selectedIndex = (_selectedIndex + 1) % _itemCount;
            _inputCooldown = 0.15f;
            PlayNavSound();
            UpdateVisuals();
        }

        // Select with Enter or Space
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
        {
            PlaySelectSound();
            SelectCurrentItem();
        }
    }

    void UpdateVisuals()
    {
        for (int i = 0; i < _itemCount; i++)
        {
            if (menuLabels[i] != null)
                menuLabels[i].color = i == _selectedIndex ? selectedColor : unselectedColor;

            if (selectorIcons != null && i < selectorIcons.Length && selectorIcons[i] != null)
                selectorIcons[i].gameObject.SetActive(i == _selectedIndex);
        }
    }

    void SelectCurrentItem()
    {
        switch (_selectedIndex)
        {
            case 0: // PLAY
                GameSettings.PracticeMode = false;
                SceneManager.LoadScene("MainCourt");
                break;
            case 1: // PRACTICE
                GameSettings.PracticeMode = true;
                SceneManager.LoadScene("MainCourt");
                break;
        }
    }

    void PlayNavSound()
    {
        if (menuAudio == null) return;
        // Procedural blip
        var clip = AudioClip.Create("nav", 4410, 1, 44100, false);
        float[] samples = new float[4410];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / 44100f;
            float env = Mathf.Max(0, 1f - t * 12f);
            samples[i] = Mathf.Sin(2f * Mathf.PI * 600f * t) * env * 0.08f;
        }
        clip.SetData(samples, 0);
        menuAudio.PlayOneShot(clip);
    }

    void PlaySelectSound()
    {
        if (menuAudio == null) return;
        var clip = AudioClip.Create("sel", 6615, 1, 44100, false);
        float[] samples = new float[6615];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / 44100f;
            float env = Mathf.Max(0, 1f - t * 7f);
            samples[i] = Mathf.Sin(2f * Mathf.PI * 900f * t) * env * 0.12f;
        }
        clip.SetData(samples, 0);
        menuAudio.PlayOneShot(clip);
    }
}
