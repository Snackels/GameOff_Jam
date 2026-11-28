using UnityEngine;

public class DeathPuff : MonoBehaviour {
    const string ResourceName = "FX_Death_Particle";
    const float Life = 0.7f;
    const float Rise = 0.5f;
    const float PixelsPerUnit = 320f;

    static Sprite _sprite;
    SpriteRenderer _sr;
    Color _color;
    float _t;
    Vector3 _start;

    public static void Spawn(Vector3 pos, Color color) {
        if (_sprite == null) {
            var tex = Resources.Load<Texture2D>(ResourceName);
            if (tex == null) return;
            _sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        }
        var go = new GameObject("DeathPuff");
        go.transform.position = pos;
        var puff = go.AddComponent<DeathPuff>();
        puff._sr = go.AddComponent<SpriteRenderer>();
        puff._sr.sprite = _sprite;
        puff._sr.sortingOrder = 50;
        puff._color = color;
        puff._sr.color = color;
        puff._start = pos;
    }

    void Update() {
        _t += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(_t / Life);
        transform.position = _start + Vector3.up * (Rise * (1f - (1f - k) * (1f - k)));
        transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.2f, k);
        Color c = _color;
        c.a *= 1f - k * k;
        _sr.color = c;
        if (k >= 1f) Destroy(gameObject);
    }
}
