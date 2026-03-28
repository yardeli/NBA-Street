using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Floating trick point text that pops up above players, bounces, then fades out.
/// Attached to instances of the TrickPopup prefab.
/// </summary>
public class TrickPopup : MonoBehaviour
{
    public float lifetime = 1.5f;
    public float riseSpeed = 2f;
    public float bounceAmplitude = 0.3f;
    public float bounceFrequency = 5f;
    public float startScale = 0.5f;
    public float popScale = 1.5f;

    private Text _text;
    private Vector3 _worldPos;
    private float _timer;
    private float _targetScale = 1f;
    private Camera _cam;

    public void Initialize(Vector3 worldPos, string text, int points)
    {
        _worldPos = worldPos;
        _cam = Camera.main;

        _text = GetComponentInChildren<Text>();
        if (_text == null)
        {
            _text = gameObject.AddComponent<Text>();
            _text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        _text.text = text;
        _text.fontSize = points >= 5000 ? 32 : (points >= 2000 ? 26 : 20);
        _text.alignment = TextAnchor.MiddleCenter;
        _text.horizontalOverflow = HorizontalWrapMode.Overflow;
        _text.verticalOverflow = VerticalWrapMode.Overflow;
        _text.raycastTarget = false;

        // Color based on points
        if (points >= 10000)
            _text.color = new Color(1f, 0.3f, 0f); // orange-red for huge tricks
        else if (points >= 5000)
            _text.color = new Color(1f, 0.85f, 0f); // gold
        else if (points >= 2000)
            _text.color = Color.yellow;
        else
            _text.color = Color.white;

        // Add outline
        Outline outline = gameObject.GetComponent<Outline>();
        if (outline == null) outline = gameObject.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2, -2);

        // Start with pop effect
        transform.localScale = Vector3.one * startScale;
    }

    void Update()
    {
        _timer += Time.deltaTime;

        // Rise upward
        _worldPos += Vector3.up * riseSpeed * Time.deltaTime;

        // Bounce
        float bounceY = Mathf.Sin(_timer * bounceFrequency) * bounceAmplitude * Mathf.Clamp01(1f - _timer / lifetime);
        Vector3 displayPos = _worldPos + Vector3.up * bounceY;

        // Convert world pos to screen pos
        if (_cam != null)
        {
            Vector3 screenPos = _cam.WorldToScreenPoint(displayPos);
            if (screenPos.z > 0)
                transform.position = screenPos;
        }

        // Scale: pop in then settle
        float scaleT = _timer * 5f;
        float scale;
        if (scaleT < 1f)
            scale = Mathf.Lerp(startScale, popScale, scaleT);
        else if (scaleT < 2f)
            scale = Mathf.Lerp(popScale, 1f, scaleT - 1f);
        else
            scale = 1f;
        transform.localScale = Vector3.one * scale;

        // Fade out
        if (_text != null)
        {
            float alpha = Mathf.Clamp01(1f - (_timer - lifetime * 0.6f) / (lifetime * 0.4f));
            Color c = _text.color;
            c.a = alpha;
            _text.color = c;
        }

        // Destroy when done
        if (_timer >= lifetime)
        {
            Destroy(gameObject);
        }
    }
}
