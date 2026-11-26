using UnityEngine;

// Placeholder CIRCLE: stands still, flashes as a warning, then fires a burst of bullets at you.
// Parry them, or Shift-parry one and slash it back.
public class EnemyShooter : EnemyBase {
    [SerializeField] Projectile _bulletPrefab;
    [SerializeField] float _aggroRange = 9f;

    [Header("Pattern")]
    [SerializeField] float _tellTime = 0.4f;            // warning flash before a burst
    [SerializeField] Color _tellColor = new Color(1f, 0.6f, 0.2f);
    [SerializeField] int _shotsPerBurst = 3;
    [SerializeField] float _shotInterval = 0.25f;
    [SerializeField] float _burstCooldown = 1.6f;
    [SerializeField] float _muzzleDistance = 0.45f;

    enum State { Wait, Tell, Fire }
    State _state = State.Wait;
    float _timer = 1f;
    int _shotsLeft;

    protected override void Tick() {
        Move(Vector2.zero);
        _timer -= Time.deltaTime;
        switch (_state) {
            case State.Wait:
                if (_timer <= 0 && ToPlayer.magnitude < _aggroRange) {
                    _state = State.Tell; _timer = _tellTime;
                    if (Flash != null) Flash.Blink(_tellColor, 2, _tellTime / 2f, 0.7f);
                }
                break;
            case State.Tell:
                if (_timer <= 0) { _state = State.Fire; _shotsLeft = _shotsPerBurst; _timer = 0; }
                break;
            case State.Fire:
                if (_timer <= 0) {
                    Shoot();
                    _shotsLeft--;
                    _timer = _shotInterval;
                    if (_shotsLeft <= 0) { _state = State.Wait; _timer = _burstCooldown; }
                }
                break;
        }
    }

    void Shoot() {
        if (_bulletPrefab == null || _player == null) return;
        Vector2 dir = ToPlayer.normalized;
        Projectile p = Instantiate(_bulletPrefab, Pos + dir * _muzzleDistance, Quaternion.identity);
        p.Init(dir);
    }

    protected override void OnInterrupted() {
        _state = State.Wait;
        _timer = _burstCooldown;
    }
}
