using System.Collections;
using UnityEngine;

/// <summary>
/// Visual effects manager — trail effects, particle bursts, slow-mo,
/// screen shake, speed lines, color grading shifts, ankle breaker freeze frames.
/// </summary>
public class VFXManager : MonoBehaviour
{
    [Header("Particle Prefabs")]
    public ParticleSystem scoreParticlesPrefab;
    public ParticleSystem dunkParticlesPrefab;
    public ParticleSystem gamebreakerParticlesPrefab;
    public ParticleSystem ankleBreakParticlesPrefab;

    [Header("Slow Motion")]
    public float slowMoTimeScale = 0.25f;    // slower for more drama
    public float slowMoDuration = 1f;

    [Header("Freeze Frame")]
    public float freezeDuration = 0.18f;     // slightly longer freeze for impact

    [Header("Speed Lines")]
    public GameObject speedLinesObject; // a particle system or UI overlay for speed lines

    // State
    private bool _isSlowMo;
    private float _slowMoTimer;
    private float _originalTimeScale = 1f;
    private bool _isFrozen;

    void Update()
    {
        // Slow-mo timer
        if (_isSlowMo)
        {
            _slowMoTimer -= Time.unscaledDeltaTime;
            if (_slowMoTimer <= 0)
            {
                EndSlowMo();
            }
        }
    }

    // ─── SCORE EFFECTS ───

    public void TriggerScoreEffects(Vector3 position, bool isGamebreaker)
    {
        // Particle burst
        SpawnParticles(isGamebreaker ? gamebreakerParticlesPrefab : scoreParticlesPrefab, position);

        // Slow-mo on gamebreaker scores
        if (isGamebreaker)
        {
            TriggerSlowMo(1.5f);

            // Duck music
            var audio = AudioManager.Instance;
            if (audio != null) audio.DuckMusic();
            StartCoroutine(UnduckAfterDelay(2f));
        }
        else
        {
            // Brief slow-mo on normal scores
            TriggerSlowMo(0.5f);
        }
    }

    // ─── DUNK EFFECTS ───

    public void TriggerDunkEffects(Vector3 position)
    {
        SpawnParticles(dunkParticlesPrefab, position);
        TriggerSlowMo(0.8f);
    }

    // ─── ANKLE BREAKER ───

    public void TriggerAnkleBreaker(Vector3 position)
    {
        SpawnParticles(ankleBreakParticlesPrefab, position);

        // NBA Street signature: freeze frame + slow-mo + zoom for maximum humiliation
        StartCoroutine(AnkleBreakSequence(position));
    }

    System.Collections.IEnumerator AnkleBreakSequence(Vector3 position)
    {
        // First: freeze frame for impact
        yield return StartCoroutine(FreezeFrame());

        // Then: brief slow-mo for dramatic effect
        TriggerSlowMo(0.6f);

        var cam = FindAnyObjectByType<StreetCamera>();
        if (cam != null)
        {
            cam.TriggerTrickZoom();
            cam.Shake(0.35f);
        }

        // Crowd reaction
        var audio = AudioManager.Instance;
        if (audio != null) audio.PlaySFX("crowd_ooh");
    }

    // ─── GAMEBREAKER ACTIVATION ───

    public void TriggerGamebreakerActivation(int team, int level)
    {
        // Screen-wide color shift
        StartCoroutine(GamebreakerColorShift(team, level));

        // Particles on the player
        var gm = GameManager.Instance;
        if (gm != null)
        {
            var players = team == 0 ? gm.Team0Players : gm.Team1Players;
            foreach (var p in players)
            {
                if (p.hasBall)
                {
                    SpawnParticles(gamebreakerParticlesPrefab, p.transform.position);
                    // Start trail on player
                    StartCoroutine(GamebreakerTrail(p, level));
                    break;
                }
            }
        }

        TriggerSlowMo(1f);

        // Duck music for dramatic effect
        var audio = AudioManager.Instance;
        if (audio != null) audio.DuckMusic();
        StartCoroutine(UnduckAfterDelay(3f));
    }

    // ─── FAST BREAK SPEED LINES ───

    public void ShowSpeedLines(bool show)
    {
        if (speedLinesObject != null)
            speedLinesObject.SetActive(show);
    }

    // ─── SLOW MOTION ───

    public void TriggerSlowMo(float duration)
    {
        if (_isFrozen) return; // don't override freeze frame

        _originalTimeScale = _isSlowMo ? _originalTimeScale : Time.timeScale;
        Time.timeScale = slowMoTimeScale;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;
        _isSlowMo = true;
        _slowMoTimer = duration;
    }

    void EndSlowMo()
    {
        Time.timeScale = _originalTimeScale;
        Time.fixedDeltaTime = 0.02f;
        _isSlowMo = false;

        var audio = AudioManager.Instance;
        if (audio != null) audio.UnduckMusic();
    }

    // ─── HELPERS ───

    void SpawnParticles(ParticleSystem prefab, Vector3 position)
    {
        if (prefab == null)
        {
            // Create a simple default particle burst
            SpawnDefaultParticles(position);
            return;
        }

        var ps = Instantiate(prefab, position, Quaternion.identity);
        ps.Play();
        Destroy(ps.gameObject, ps.main.duration + ps.main.startLifetime.constantMax);
    }

    void SpawnDefaultParticles(Vector3 position)
    {
        // Programmatic particle burst when no prefab is assigned
        GameObject go = new GameObject("ParticleBurst");
        go.transform.position = position;

        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 1.2f;
        main.startSpeed = 7f;           // faster burst
        main.startSize = 0.2f;          // bigger particles
        main.startColor = new Color(1f, 0.7f, 0f); // orange-gold particles
        main.maxParticles = 80;         // more particles
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.duration = 0.3f;
        main.loop = false;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[] {
            new ParticleSystem.Burst(0f, 50)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.3f;

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(1f, 0.5f, 0f), 1) },
            new GradientAlphaKey[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }
        );
        colorOverLifetime.color = grad;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Particles/Standard Unlit"));

        ps.Play();
        Destroy(go, 2f);
    }

    IEnumerator FreezeFrame()
    {
        _isFrozen = true;
        float prevTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(freezeDuration);
        Time.timeScale = prevTimeScale;
        _isFrozen = false;
    }

    IEnumerator GamebreakerColorShift(int team, int level)
    {
        // Simulate color grading by adjusting ambient light
        Color originalAmbient = RenderSettings.ambientLight;
        Color targetColor = level == 1
            ? new Color(1f, 0.9f, 0.5f)   // golden tint for L1
            : new Color(1f, 0.4f, 0.2f);  // fiery red for L2

        float duration = level == 1 ? 5f : 8f;
        float t = 0;

        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float pulse = Mathf.Sin(t * 3f) * 0.2f + 0.8f;
            RenderSettings.ambientLight = Color.Lerp(originalAmbient, targetColor * pulse, Mathf.Clamp01(1f - t / duration));
            yield return null;
        }

        RenderSettings.ambientLight = originalAmbient;
    }

    IEnumerator GamebreakerTrail(PlayerController player, int level)
    {
        // Add a temporary trail renderer to the player
        TrailRenderer trail = player.gameObject.AddComponent<TrailRenderer>();
        trail.time = 0.5f;
        trail.startWidth = 0.3f;
        trail.endWidth = 0f;
        trail.material = new Material(Shader.Find("Particles/Standard Unlit"));

        Color trailColor = level == 1 ? new Color(1f, 0.85f, 0f) : new Color(1f, 0.3f, 0f);
        trail.startColor = trailColor;
        trail.endColor = new Color(trailColor.r, trailColor.g, trailColor.b, 0f);

        float duration = 10f;
        yield return new WaitForSeconds(duration);

        if (trail != null)
            Destroy(trail);
    }

    IEnumerator UnduckAfterDelay(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        var audio = AudioManager.Instance;
        if (audio != null) audio.UnduckMusic();
    }
}
