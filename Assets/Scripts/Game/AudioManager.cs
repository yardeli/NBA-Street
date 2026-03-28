using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Singleton audio manager — handles SFX and music with categories.
/// Generates placeholder tones so the game has audio from day one.
/// Real sounds can be dropped in later by assigning clips in the Inspector.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    public AudioSource sfxSource;
    public AudioSource musicSource;
    public AudioSource ambientSource;

    [Header("SFX Clips")]
    public AudioClip ballBounce;
    public AudioClip swish;
    public AudioClip rimHit;
    public AudioClip backboardHit;
    public AudioClip wallBounce;
    public AudioClip shoeSqueak;
    public AudioClip dunkGrunt;
    public AudioClip crowdOoh;
    public AudioClip crowdCheer;
    public AudioClip ankleBreak;
    public AudioClip whistle;
    public AudioClip buzzer;
    public AudioClip gamebreakerActivate;
    public AudioClip gamebreakerActivateL2;
    public AudioClip scoreCelebration;
    public AudioClip menuClick;
    public AudioClip menuHover;
    public AudioClip countdownBeep;
    public AudioClip trickDribble;
    public AudioClip steal;
    public AudioClip block;

    [Header("Music")]
    public AudioClip[] musicTracks;
    public float musicVolume = 0.3f;
    public float musicDuckVolume = 0.1f;
    public float duckTransitionTime = 0.5f;

    [Header("Settings")]
    [Range(0, 1)] public float masterVolume = 1f;
    [Range(0, 1)] public float sfxVolume = 0.8f;

    // Generated placeholder clips
    private Dictionary<string, AudioClip> _generatedClips = new Dictionary<string, AudioClip>();
    private float _musicTargetVolume;
    private bool _isDucking;
    private int _currentTrackIndex;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Create audio sources if not assigned
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
        }
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
        }
        if (ambientSource == null)
        {
            ambientSource = gameObject.AddComponent<AudioSource>();
            ambientSource.playOnAwake = false;
            ambientSource.loop = true;
        }

        GeneratePlaceholderClips();
        _musicTargetVolume = musicVolume;
    }

    void Start()
    {
        // Auto-load music from Audio/Music folder if no tracks assigned
        if (musicTracks == null || musicTracks.Length == 0)
        {
            var loaded = Resources.LoadAll<AudioClip>("Music");
            if (loaded != null && loaded.Length > 0)
            {
                musicTracks = loaded;
                Debug.Log($"Auto-loaded {loaded.Length} music track(s)");
            }
        }

        PlayNextTrack();
    }

    void Update()
    {
        // Smooth music volume transitions (ducking)
        if (musicSource != null && musicSource.isPlaying)
        {
            musicSource.volume = Mathf.MoveTowards(musicSource.volume, _musicTargetVolume, Time.deltaTime / duckTransitionTime);
        }

        // Auto-advance music tracks
        if (musicSource != null && !musicSource.isPlaying && musicTracks != null && musicTracks.Length > 0)
        {
            PlayNextTrack();
        }
    }

    /// <summary>
    /// Play a sound effect by name. Falls back to generated placeholder if no real clip assigned.
    /// </summary>
    public void PlaySFX(string sfxName)
    {
        AudioClip clip = GetClipByName(sfxName);
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip, sfxVolume * masterVolume);
        }
    }

    /// <summary>
    /// Play a sound effect at a world position (3D spatialized).
    /// </summary>
    public void PlaySFXAtPosition(string sfxName, Vector3 position)
    {
        AudioClip clip = GetClipByName(sfxName);
        if (clip != null)
        {
            AudioSource.PlayClipAtPoint(clip, position, sfxVolume * masterVolume);
        }
    }

    /// <summary>
    /// Duck the music volume (e.g., during gamebreaker).
    /// </summary>
    public void DuckMusic()
    {
        _musicTargetVolume = musicDuckVolume;
        _isDucking = true;
    }

    /// <summary>
    /// Restore music volume after ducking.
    /// </summary>
    public void UnduckMusic()
    {
        _musicTargetVolume = musicVolume;
        _isDucking = false;
    }

    void PlayNextTrack()
    {
        if (musicTracks == null || musicTracks.Length == 0) return;

        _currentTrackIndex = (_currentTrackIndex + 1) % musicTracks.Length;
        if (musicTracks[_currentTrackIndex] != null)
        {
            musicSource.clip = musicTracks[_currentTrackIndex];
            musicSource.volume = musicVolume;
            musicSource.Play();
        }
    }

    AudioClip GetClipByName(string name)
    {
        // Check assigned clips first
        AudioClip clip = name switch
        {
            "ball_bounce" => ballBounce,
            "swish" => swish,
            "rim_hit" => rimHit,
            "backboard_hit" => backboardHit,
            "wall_bounce" => wallBounce,
            "shoe_squeak" => shoeSqueak,
            "dunk_grunt" => dunkGrunt,
            "crowd_ooh" => crowdOoh,
            "crowd_cheer" => crowdCheer,
            "ankle_break" => ankleBreak,
            "whistle" => whistle,
            "buzzer" => buzzer,
            "gamebreaker_activate" => gamebreakerActivate,
            "gamebreaker_activate_l2" => gamebreakerActivateL2,
            "score_celebration" => scoreCelebration,
            "menu_click" => menuClick,
            "menu_hover" => menuHover,
            "countdown_beep" => countdownBeep,
            "trick_dribble" => trickDribble,
            "steal" => steal,
            "block" => block,
            _ => null
        };

        if (clip != null) return clip;

        // Fall back to generated placeholder
        if (_generatedClips.TryGetValue(name, out AudioClip generated))
            return generated;

        return null;
    }

    // ─── PLACEHOLDER SOUND GENERATION ───
    // These are simple procedural tones so the game has audio feedback immediately.

    void GeneratePlaceholderClips()
    {
        int sampleRate = 44100;

        _generatedClips["ball_bounce"] = GenerateTone(sampleRate, 0.08f, 200, 0.4f, ToneType.Noise);
        _generatedClips["swish"] = GenerateTone(sampleRate, 0.3f, 800, 0.3f, ToneType.Noise);
        _generatedClips["rim_hit"] = GenerateTone(sampleRate, 0.15f, 500, 0.5f, ToneType.Sine);
        _generatedClips["backboard_hit"] = GenerateTone(sampleRate, 0.1f, 300, 0.4f, ToneType.Sine);
        _generatedClips["wall_bounce"] = GenerateTone(sampleRate, 0.08f, 150, 0.3f, ToneType.Noise);
        _generatedClips["shoe_squeak"] = GenerateTone(sampleRate, 0.05f, 2000, 0.15f, ToneType.Sine);
        _generatedClips["dunk_grunt"] = GenerateTone(sampleRate, 0.2f, 120, 0.5f, ToneType.Sine);
        _generatedClips["crowd_ooh"] = GenerateTone(sampleRate, 0.5f, 400, 0.25f, ToneType.Noise);
        _generatedClips["crowd_cheer"] = GenerateTone(sampleRate, 0.8f, 600, 0.3f, ToneType.Noise);
        _generatedClips["ankle_break"] = GenerateTone(sampleRate, 0.15f, 1500, 0.3f, ToneType.Sine);
        _generatedClips["whistle"] = GenerateTone(sampleRate, 0.4f, 3000, 0.35f, ToneType.Sine);
        _generatedClips["buzzer"] = GenerateTone(sampleRate, 0.6f, 250, 0.6f, ToneType.Square);
        _generatedClips["gamebreaker_activate"] = GenerateSweep(sampleRate, 0.8f, 200, 1200, 0.5f);
        _generatedClips["gamebreaker_activate_l2"] = GenerateSweep(sampleRate, 1.2f, 150, 2000, 0.6f);
        _generatedClips["score_celebration"] = GenerateTone(sampleRate, 0.5f, 800, 0.3f, ToneType.Sine);
        _generatedClips["menu_click"] = GenerateTone(sampleRate, 0.05f, 1000, 0.2f, ToneType.Sine);
        _generatedClips["menu_hover"] = GenerateTone(sampleRate, 0.03f, 1200, 0.1f, ToneType.Sine);
        _generatedClips["countdown_beep"] = GenerateTone(sampleRate, 0.15f, 880, 0.4f, ToneType.Sine);
        _generatedClips["trick_dribble"] = GenerateTone(sampleRate, 0.1f, 350, 0.25f, ToneType.Noise);
        _generatedClips["steal"] = GenerateTone(sampleRate, 0.12f, 600, 0.3f, ToneType.Sine);
        _generatedClips["block"] = GenerateTone(sampleRate, 0.15f, 180, 0.5f, ToneType.Sine);
    }

    enum ToneType { Sine, Square, Noise }

    AudioClip GenerateTone(int sampleRate, float duration, float freq, float volume, ToneType type)
    {
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = 1f - (t / duration); // linear fade out

            float sample = type switch
            {
                ToneType.Sine => Mathf.Sin(2f * Mathf.PI * freq * t),
                ToneType.Square => Mathf.Sin(2f * Mathf.PI * freq * t) > 0 ? 1f : -1f,
                ToneType.Noise => Random.Range(-1f, 1f),
                _ => 0f
            };

            samples[i] = sample * volume * envelope;
        }

        AudioClip clip = AudioClip.Create("gen_" + freq, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip GenerateSweep(int sampleRate, float duration, float startFreq, float endFreq, float volume)
    {
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float progress = t / duration;
            float freq = Mathf.Lerp(startFreq, endFreq, progress);
            float envelope = Mathf.Sin(progress * Mathf.PI); // fade in and out

            samples[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * volume * envelope;
        }

        AudioClip clip = AudioClip.Create("gen_sweep", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
