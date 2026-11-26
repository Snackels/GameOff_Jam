using System;
using UnityEngine;

public class Health : MonoBehaviour {
    [SerializeField] float _maxHealth = 100f;

    [Header("Inner Damage")]
    [Tooltip("Imperfect parry: this fraction of the hit's damage becomes inner damage.")]
    [SerializeField] float _innerRatio = 0.5f;
    [Tooltip("Seconds without being hit before inner damage starts healing back.")]
    [SerializeField] float _innerRecoverDelay = 2f;
    [Tooltip("Inner damage healed per second once recovery starts.")]
    [SerializeField] float _innerRecoverRate = 15f;

    [Header("Debug")]
    [Tooltip("Until the death sequence exists: refill this many seconds after dying (0 = stay dead).")]
    [SerializeField] float _debugReviveAfter = 0f;
    [Tooltip("Take no real damage (inner damage still shows).")]
    [SerializeField] bool _debugGodMode;
    float _deathTime;

    float _hp;
    float _inner;
    float _lastHitTime = -999f;

    public float Max => _maxHealth;
    public float Current => _hp;
    public float Inner => _inner;
    public bool IsDead => _hp <= 0;

    public event Action Changed;
    public event Action<float> Damaged;
    public event Action Died;

    void Awake() {
        _hp = _maxHealth;
    }

    void Update() {
        if (IsDead && _debugReviveAfter > 0 && Time.time - _deathTime >= _debugReviveAfter) ResetFull();
        if (IsDead || _inner <= 0) return;
        if (Time.time - _lastHitTime < _innerRecoverDelay) return;

        _inner = Mathf.Max(0, _inner - _innerRecoverRate * Time.deltaTime);
        Changed?.Invoke();
    }


    public void ApplyHit(HitResult result, float damage) {
        switch (result) {
            case HitResult.Full: TakeDamage(damage); break;
            case HitResult.Imperfect: TakeInnerDamage(damage * _innerRatio); break;

        }
    }

    public void TakeDamage(float amount) {
        if (IsDead) return;
        _lastHitTime = Time.time;


        float total = amount + _inner;
        _inner = 0;
        if (!_debugGodMode) _hp = Mathf.Max(0, _hp - total);
        if (IsDead) _deathTime = Time.time;

        Changed?.Invoke();
        Damaged?.Invoke(total);
        if (IsDead) Died?.Invoke();
    }

    public void TakeInnerDamage(float amount) {
        if (IsDead) return;
        _lastHitTime = Time.time;

        _inner = Mathf.Clamp(_inner + amount, 0, Mathf.Max(0, _hp - 1f));
        Changed?.Invoke();
    }

    public void Heal(float amount) {
        if (IsDead) return;
        _hp = Mathf.Min(_maxHealth, _hp + amount);
        _inner = Mathf.Min(_inner, _hp);
        Changed?.Invoke();
    }

    public void ResetFull() {
        _hp = _maxHealth;
        _inner = 0;
        Changed?.Invoke();
    }
}
