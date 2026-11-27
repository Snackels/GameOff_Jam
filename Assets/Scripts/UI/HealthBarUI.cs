using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour {
    [SerializeField] Health _health;
    [SerializeField] Image _fill;
    [SerializeField] Image _inner;
    [SerializeField] Image _trail;

    [Header("Trail")]
    [SerializeField] float _trailHold = 0.3f;
    [SerializeField] float _trailSpeed = 0.5f;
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
            if (snap || Map(hp) >= _trail.fillAmount) _trail.fillAmount = Map(hp);
            else _trailHoldEnd = Time.time + _trailHold;
        }
    }

    void Update() {
        if (_trail == null || Time.time < _trailHoldEnd) return;
        float target = Map(_health.Current / _health.Max);
        _trail.fillAmount = Mathf.MoveTowards(_trail.fillAmount, target, _trailSpeed * Time.deltaTime);
    }
}
