using UnityEngine;
using UnityEngine.UI;

// Drives the layered health bar. Order in the Canvas, bottom to top:
// Back / Trail (Chip copy, optional) / Inner (Chip) / Fill / Frame
// Fill  = real health minus inner damage
// Inner = pale part right of Fill = inner damage (heals back)
// Trail = delayed "damage taken" sliver that catches up after a short hold
public class HealthBarUI : MonoBehaviour {
    [SerializeField] Health _health;
    [SerializeField] Image _fill;     // Health_Fill: Image Type Filled, Horizontal, Origin Left
    [SerializeField] Image _inner;    // Health_Chip: Filled, same settings
    [SerializeField] Image _trail;    // optional: 2nd Health_Chip copy, tinted (e.g. orange)

    [Header("Trail")]
    [SerializeField] float _trailHold = 0.3f;
    [SerializeField] float _trailSpeed = 0.5f;   // fill amount per second
    float _trailHoldEnd;

    [Header("Heart")]
    [Tooltip("The heart is the left part of the fill. Keep this much visible until HP hits 0 (e.g. 0.12).")]
    [SerializeField] float _minVisibleFill = 0f;

    void OnEnable() {
        if (_health != null) _health.Changed += OnChanged;
    }

    void OnDisable() {
        if (_health != null) _health.Changed -= OnChanged;
    }

    void Start() => Refresh(true);

    void OnChanged() => Refresh(false);

    float Map(float v) => v <= 0 ? 0 : Mathf.Lerp(_minVisibleFill, 1f, v);

    void Refresh(bool snap) {
        float hp = _health.Current / _health.Max;
        float solid = (_health.Current - _health.Inner) / _health.Max;

        _fill.fillAmount = Map(solid);
        if (_inner != null) _inner.fillAmount = Map(hp);

        if (_trail != null) {
            if (snap || Map(hp) >= _trail.fillAmount) _trail.fillAmount = Map(hp);   // heal/recover: snap
            else _trailHoldEnd = Time.time + _trailHold;                               // took damage: hold, then drain
        }
    }

    void Update() {
        if (_trail == null || Time.time < _trailHoldEnd) return;
        float target = Map(_health.Current / _health.Max);
        _trail.fillAmount = Mathf.MoveTowards(_trail.fillAmount, target, _trailSpeed * Time.deltaTime);
    }
}
