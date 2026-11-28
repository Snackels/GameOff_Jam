using UnityEngine;

public class GameFeel : MonoBehaviour {
    public static GameFeel I { get; private set; }

    [Header("Impact frame")]
    [SerializeField] SpriteRenderer _screenDim;
    [SerializeField] Color _dimColor = new Color(0, 0, 0, 0.85f);
    [SerializeField] int _dimSortingOrder = 1000;

    [Header("Screen shake")]
    [Tooltip("Multiplies every screen shake in the game. 0 = no shake.")]
    [SerializeField] float _shakeScale = 1f;
    [Tooltip("Biggest shake allowed, in world units.")]
    [SerializeField] float _shakeMax = 0.3f;
    [Tooltip("How fast the shake wobbles. Lower = smoother, less jittery.")]
    [SerializeField] float _shakeFrequency = 22f;

    [Header("Hit sparks (child particle system, your Hit_Spark sheet)")]
    [SerializeField] ParticleSystem _sparks;

    [Header("Ring bursts (pool, children)")]
    [SerializeField] RingBurst[] _rings;

    float _hitStopEnd;
    float _slowEnd, _slowScale = 1f;
    float _impactEnd;
    float _shakeAmp, _shakeTime, _shakeDuration;
    Vector3 _lastShake;
    Transform _cam;
    int _nextRing;

    public static bool ImpactActive => I != null && Time.unscaledTime < I._impactEnd;
    public static int ImpactSortingOrder => I != null ? I._dimSortingOrder : 1000;
    public static Vector3 ShakeOffset => I != null ? I._lastShake : Vector3.zero;

    void Awake() {
        I = this;
        if (Camera.main != null) _cam = Camera.main.transform;
        if (_rings == null || _rings.Length == 0) _rings = GetComponentsInChildren<RingBurst>(true);
        if (_screenDim != null) _screenDim.enabled = false;
    }

    void OnDestroy() {
        if (I == this) I = null;
        Time.timeScale = 1f;
    }

    public static void HitStop(float duration) {
        if (I == null || duration <= 0) return;
        I._hitStopEnd = Mathf.Max(I._hitStopEnd, Time.unscaledTime + duration);
        Time.timeScale = 0f;
    }

    public static void SlowMo(float scale, float duration) {
        if (I == null || duration <= 0) return;
        I._slowScale = scale;
        I._slowEnd = Mathf.Max(I._slowEnd, Time.unscaledTime + duration);
        if (Time.timeScale != 0f) Time.timeScale = scale;
    }

    public static void Shake(float amplitude, float duration) {
        if (I == null) return;
        amplitude = Mathf.Min(amplitude * I._shakeScale, I._shakeMax);
        if (amplitude <= 0f) return;
        if (amplitude < I._shakeAmp * (1f - I._shakeTime / Mathf.Max(0.001f, I._shakeDuration))) return;
        I._shakeAmp = amplitude;
        I._shakeDuration = duration;
        I._shakeTime = 0;
    }

    public static void ImpactFrame(float duration) {
        if (I == null) return;
        I._impactEnd = Mathf.Max(I._impactEnd, Time.unscaledTime + duration);
    }

    public static void Ring(Vector3 pos, Color color, float radius, float duration, float width) {
        if (I == null || I._rings.Length == 0) return;
        RingBurst r = I._rings[I._nextRing];
        I._nextRing = (I._nextRing + 1) % I._rings.Length;
        r.Play(pos, color, radius, duration, width);
    }

    [Header("Spark particles (metal-on-metal)")]
    [SerializeField] Vector2 _sparkSpeed = new Vector2(4f, 10f);
    [SerializeField] Vector2 _sparkSize = new Vector2(0.06f, 0.16f);
    [SerializeField] Vector2 _sparkLife = new Vector2(0.08f, 0.22f);
    [SerializeField] float _sparkSpread = 65f;

    public static void Spark(Vector3 pos, Vector2 dir, Color color, float scale, int count) {
        if (I == null || I._sparks == null) return;
        float ang = dir.sqrMagnitude > 0.0001f ? Mathf.Atan2(dir.y, dir.x) : 0f;
        var p = new ParticleSystem.EmitParams { position = pos, startColor = color, applyShapeToPosition = false };
        for (int i = 0; i < count; i++) {
            float a = ang + Random.Range(-I._sparkSpread, I._sparkSpread) * Mathf.Deg2Rad;
            p.velocity = new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(I._sparkSpeed.x, I._sparkSpeed.y);
            p.startSize = Random.Range(I._sparkSize.x, I._sparkSize.y) * scale;
            p.startLifetime = Random.Range(I._sparkLife.x, I._sparkLife.y);
            p.rotation = Random.Range(0f, 360f);
            I._sparks.Emit(p, 1);
        }
    }

    void Update() {
        if (PauseMenu.IsPaused) return;
        bool slow = Time.unscaledTime < _slowEnd;
        if (Time.timeScale == 0f) {
            if (Time.unscaledTime >= _hitStopEnd) Time.timeScale = slow ? _slowScale : 1f;
        }
        else if (!slow && _slowEnd > 0f) {
            _slowEnd = 0f;
            Time.timeScale = 1f;
        }
    }

    void LateUpdate() {

        if (_screenDim != null) {
            bool on = ImpactActive;
            _screenDim.enabled = on;
            if (on && _cam != null) {
                Camera c = Camera.main;
                float h = c.orthographicSize * 2f + 1f;
                _screenDim.transform.position = new Vector3(_cam.position.x, _cam.position.y, 0f);
                _screenDim.transform.localScale = new Vector3(h * c.aspect + 1f, h, 1f);
                _screenDim.color = _dimColor;
                _screenDim.sortingOrder = _dimSortingOrder;
            }
        }

        if (_cam == null) return;
        _cam.position -= _lastShake;
        _lastShake = Vector3.zero;
        if (_shakeTime < _shakeDuration) {
            _shakeTime += Time.unscaledDeltaTime;
            float k = 1f - Mathf.Clamp01(_shakeTime / _shakeDuration);
            float t = Time.unscaledTime * _shakeFrequency;
            Vector2 o = new Vector2(Mathf.PerlinNoise(t, 0.3f) * 2f - 1f, Mathf.PerlinNoise(0.7f, t) * 2f - 1f) * _shakeAmp * k * k;
            _lastShake = new Vector3(o.x, o.y, 0f);
            _cam.position += _lastShake;
        }
    }
}
