using UnityEngine;

// Expanding, fading ring sprite (shockwave). Lives as a child of GameFeel; GameFeel.Ring() plays it.
// Sprite = white ring on transparent (tinted in code). Swap in your own drawn ring any time.
[RequireComponent(typeof(SpriteRenderer))]
public class RingBurst : MonoBehaviour {
    [SerializeField] int _sortingOrder = 1003;
    [Tooltip("Start size as a fraction of the final radius.")]
    [SerializeField] float _startScale = 0.1f;

    SpriteRenderer _sr;
    Color _color;
    float _radius, _duration, _t, _spriteRadius = 0.5f;
    bool _playing;

    void Awake() {
        _sr = GetComponent<SpriteRenderer>();
        _sr.sortingOrder = _sortingOrder;
        _sr.enabled = false;
        if (_sr.sprite != null) _spriteRadius = _sr.sprite.bounds.extents.x;   // world radius at scale 1
    }

    // width is unused now (the sprite carries its own thickness); kept so callers don't change
    public void Play(Vector3 center, Color color, float radius, float duration, float width = 0f) {
        transform.position = center;
        _color = color; _radius = radius; _duration = duration;
        _t = 0; _playing = true;
        _sr.enabled = true;
        transform.localRotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));   // hand-drawn rings don't look copy-pasted
        Draw(0f);
    }

    void Update() {
        if (!_playing) return;
        _t += Time.deltaTime;                  // scaled: the ring holds during hit-stop, then bursts
        float k = Mathf.Clamp01(_t / _duration);
        Draw(k);
        if (k >= 1f) { _playing = false; _sr.enabled = false; }
    }

    void Draw(float k) {
        float ease = 1f - (1f - k) * (1f - k) * (1f - k);   // fast out, slow end
        float r = Mathf.Lerp(_radius * _startScale, _radius, ease);
        transform.localScale = Vector3.one * (r / Mathf.Max(0.0001f, _spriteRadius));
        Color c = _color; c.a *= 1f - k * k;
        _sr.color = c;
    }
}
