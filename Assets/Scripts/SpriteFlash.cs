using UnityEngine;

// White (or any color) silhouette flash on top of a SpriteRenderer.
// A tinted sprite can't get WHITER than its art, so this draws a solid-color copy of the
// current frame on top (child renderer, "GUI/Text Shader" = alpha-only silhouette) and fades it.
// Lives on Body; child "Flash" (SpriteRenderer + FlashOverlay.mat) holds the overlay.
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFlash : MonoBehaviour {
    [SerializeField] Color _flashColor = Color.white;
    [SerializeField] int _sortingOffset = 1;

    [Header("Debug")]
    [Range(0, 1)] [SerializeField] float _debugAmount;   // preview without playing the move

    SpriteRenderer _src;
    SpriteRenderer _overlay;
    float _amount;          // set every frame by gameplay code
    float _pulse;           // one-shot flash that fades out (hits)
    float _pulseFade;
    Color _pulseColor = Color.white;
    // blink: on/off flashes of a color (damage)
    Color _blinkColor;
    float _blinkEnd, _blinkInterval, _blinkStrength;

    void Awake() {
        _src = GetComponent<SpriteRenderer>();
        // use the "Flash" child placed in the hierarchy; only build one if it's missing
        Transform t = transform.Find("Flash");
        if (t == null) {
            t = new GameObject("Flash").transform;
            t.SetParent(transform, false);
        }
        _overlay = t.GetComponent<SpriteRenderer>();
        if (_overlay == null) _overlay = t.gameObject.AddComponent<SpriteRenderer>();
        if (_overlay.sharedMaterial == null || _overlay.sharedMaterial.shader.name != "GUI/Text Shader") {
            Shader sh = Shader.Find("GUI/Text Shader");
            if (sh != null) _overlay.sharedMaterial = new Material(sh);
        }
        _overlay.enabled = false;
    }

    // continuous amount (0..1), call every frame you want it; resets each frame
    public void SetAmount(float a) => _amount = Mathf.Max(_amount, Mathf.Clamp01(a));

    // quick flash that fades over `duration` seconds
    public void Pulse(float strength, float duration) => Pulse(strength, duration, _flashColor);

    public void Pulse(float strength, float duration, Color color) {
        _pulse = Mathf.Max(_pulse, strength);
        _pulseFade = strength / Mathf.Max(0.01f, duration);
        _pulseColor = color;
    }

    // flash `color` on and off `times` times, each on/off taking `interval` seconds
    public void Blink(Color color, int times, float interval, float strength = 0.8f) {
        _blinkColor = color;
        _blinkInterval = Mathf.Max(0.01f, interval);
        _blinkEnd = Time.time + times * _blinkInterval;
        _blinkStrength = strength;
    }

    void LateUpdate() {
        float a = Mathf.Max(_amount, _debugAmount);
        Color col = _flashColor;
        if (_pulse > a) { a = _pulse; col = _pulseColor; }
        if (Time.time < _blinkEnd) {
            bool on = Mathf.Repeat((_blinkEnd - Time.time) / _blinkInterval, 1f) > 0.5f;
            if (on && _blinkStrength >= a) { a = _blinkStrength; col = _blinkColor; }
        }
        bool impact = GameFeel.ImpactActive;
        if (impact) col = _flashColor;
        if (impact) a = 1f;   // full white silhouette over the darkened screen
        _amount = 0;
        _pulse = Mathf.Max(0, _pulse - _pulseFade * Time.deltaTime);

        _overlay.enabled = a > 0.001f && _src.enabled;
        if (!_overlay.enabled) return;

        _overlay.sprite = _src.sprite;
        _overlay.flipX = _src.flipX;
        _overlay.flipY = _src.flipY;
        _overlay.sortingLayerID = _src.sortingLayerID;
        _overlay.sortingOrder = impact ? GameFeel.ImpactSortingOrder + 1 : _src.sortingOrder + _sortingOffset;
        Color c = col;
        c.a = a * _src.color.a;
        _overlay.color = c;
    }
}
