using System;
using UnityEngine;

public class Stamina : MonoBehaviour {
    [SerializeField] int _pips = 4;
    [Tooltip("Seconds after spending before refill starts.")]
    [SerializeField] float _regenDelay = 0.6f;
    [Tooltip("Seconds to refill ONE pip.")]
    [SerializeField] float _secondsPerPip = 1.2f;

    float _current;
    float _lastSpendTime = -999f;

    public int Pips => _pips;
    public float Current => _current;
    public event Action Changed;
    public event Action Spent;
    public event Action Empty;

    void Awake() {
        _current = _pips;
    }

    void Update() {
        if (_current >= _pips) return;
        if (Time.time - _lastSpendTime < _regenDelay) return;
        _current = Mathf.Min(_pips, _current + Time.deltaTime / Mathf.Max(0.01f, _secondsPerPip));
        Changed?.Invoke();
    }

    public bool CanSpend(float cost) => _current >= cost;

    public bool TrySpend(float cost) {
        if (!CanSpend(cost)) return false;
        _current -= cost;
        _lastSpendTime = Time.time;
        Spent?.Invoke();
        Changed?.Invoke();
        return true;
    }

    public void NotifyEmpty() => Empty?.Invoke();

    public void Refill() {
        _current = _pips;
        Changed?.Invoke();
    }
}
