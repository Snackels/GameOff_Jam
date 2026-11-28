using UnityEngine;

public class HealthSfx : MonoBehaviour {
    [SerializeField] string _hitKey = "EnemyHit";
    [SerializeField] string _dieKey = "EnemyDie";
    [SerializeField] float _minDamage = 0.01f;

    Health _health;

    void Awake() {
        _health = GetComponent<Health>();
    }

    void OnEnable() {
        if (_health == null) return;
        _health.Damaged += OnDamaged;
        _health.Died += OnDied;
    }

    void OnDisable() {
        if (_health == null) return;
        _health.Damaged -= OnDamaged;
        _health.Died -= OnDied;
    }

    void OnDamaged(float amount) {
        if (amount >= _minDamage && !_health.IsDead && !string.IsNullOrEmpty(_hitKey)) Sfx.Play(_hitKey);
    }

    void OnDied() {
        if (!string.IsNullOrEmpty(_dieKey)) Sfx.Play(_dieKey);
    }
}
