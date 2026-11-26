using UnityEngine;

// Placeholder RECTANGLE: keeps its distance and throws a big slow swipe wave.
// Normal parry can't stop it: dodge-roll through it, or Shift-parry it (then slash it back).
public class EnemySwiper : EnemyBase {
    [SerializeField] Projectile _swipePrefab;
    [SerializeField] float _moveSpeed = 1.2f;
    [SerializeField] float _aggroRange = 10f;
    [SerializeField] Vector2 _preferredDistance = new Vector2(3.5f, 6f);   // backs off / closes in outside this

    [Header("Attack")]
    [SerializeField] float _windup = 0.8f;
    [SerializeField] Color _windupColor = new Color(0.7f, 0.4f, 1f);
    [SerializeField] float _cooldown = 2.5f;
    [SerializeField] float _muzzleDistance = 0.6f;

    enum State { Move, Windup, Cooldown }
    State _state = State.Cooldown;
    float _timer = 1.5f;
    Vector3 _baseScale;

    protected override void Awake() {
        base.Awake();
        _baseScale = _body != null ? _body.transform.localScale : Vector3.one;
    }

    protected override void Tick() {
        _timer -= Time.deltaTime;
        Vector2 to = ToPlayer;
        float d = to.magnitude;

        switch (_state) {
            case State.Cooldown:
            case State.Move:
                if (d > _aggroRange) { Move(Vector2.zero); break; }
                if (d < _preferredDistance.x) Move(-to.normalized * _moveSpeed);
                else if (d > _preferredDistance.y) Move(to.normalized * _moveSpeed);
                else Move(Vector2.zero);
                if (_timer <= 0) {
                    _state = State.Windup; _timer = _windup;
                    if (Flash != null) Flash.Blink(_windupColor, 3, _windup / 3f, 0.8f);
                }
                break;

            case State.Windup:
                Move(Vector2.zero);
                float k = 1f - Mathf.Clamp01(_timer / _windup);
                if (_body != null) _body.transform.localScale = new Vector3(_baseScale.x * (1f + 0.3f * k), _baseScale.y * (1f - 0.15f * k), 1f);
                if (_timer <= 0) {
                    Fire(to.normalized);
                    ResetScale();
                    _state = State.Cooldown; _timer = _cooldown;
                }
                break;
        }
    }

    void Fire(Vector2 dir) {
        if (_swipePrefab == null) return;
        Projectile p = Instantiate(_swipePrefab, Pos + dir * _muzzleDistance, Quaternion.identity);
        p.Init(dir);
    }

    void ResetScale() { if (_body != null) _body.transform.localScale = _baseScale; }

    protected override void OnInterrupted() {
        ResetScale();
        _state = State.Cooldown;
        _timer = _cooldown;
        Move(Vector2.zero);
    }
}
