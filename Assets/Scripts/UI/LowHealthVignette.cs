using UnityEngine;
using UnityEngine.UI;

// Red screen-edge vignette. Fades in below Low Health Threshold and pulses faster the lower you are.
// Also flashes briefly on any real damage. Full-screen Image under HUD (vignette sprite, red).
[RequireComponent(typeof(Image))]
public class LowHealthVignette : MonoBehaviour {
    [SerializeField] Health _health;
    [Tooltip("Health fraction (0-1) where the vignette starts showing.")]
    [Range(0, 1)] [SerializeField] float _lowHealthThreshold = 0.3f;
    [Tooltip("Strongest alpha, at almost 0 HP.")]
    [Range(0, 1)] [SerializeField] float _maxAlpha = 0.75f;
    [SerializeField] float _pulseSlow = 1.2f;     // pulses per second at the threshold
    [SerializeField] float _pulseFast = 3f;       // pulses per second near death
    [Range(0, 1)] [SerializeField] float _pulseDepth = 0.35f;

    [Header("Damage flash")]
    [Range(0, 1)] [SerializeField] float _hitFlashAlpha = 0.4f;
    [SerializeField] float _hitFlashTime = 0.3f;

    Image _img;
    float _phase, _flash;

    void Awake() {
        _img = GetComponent<Image>();
        if (_health == null) {
            var p = GameObject.Find("Player");
            if (p != null) _health = p.GetComponent<Health>();
        }
    }

    void OnEnable() { if (_health != null) _health.Damaged += OnDamaged; }
    void OnDisable() { if (_health != null) _health.Damaged -= OnDamaged; }
    void OnDamaged(float amount) => _flash = _hitFlashAlpha;

    void Update() {
        if (_health == null) return;
        float dt = Time.unscaledDeltaTime;
        float frac = _health.Current / _health.Max;
        float low = frac > 0 && frac < _lowHealthThreshold ? 1f - frac / _lowHealthThreshold : 0f;   // 0 at threshold -> 1 at 0 HP

        float a = 0;
        if (low > 0) {
            _phase += Mathf.Lerp(_pulseSlow, _pulseFast, low) * dt;
            float pulse = 1f - _pulseDepth * (0.5f + 0.5f * Mathf.Cos(_phase * Mathf.PI * 2f));
            a = Mathf.Lerp(0.25f, 1f, low) * _maxAlpha * pulse;
        }
        _flash = Mathf.Max(0, _flash - dt * _hitFlashAlpha / Mathf.Max(0.01f, _hitFlashTime));
        a = Mathf.Max(a, _flash);

        Color c = _img.color; c.a = a; _img.color = c;
        _img.enabled = a > 0.001f;
    }
}
