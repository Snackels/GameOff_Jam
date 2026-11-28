using UnityEngine;

public class EnemySwiper : EnemyBase {
    [SerializeField] Projectile _swipePrefab;
    [SerializeField] float _moveSpeed = 1.2f;
    [SerializeField] float _aggroRange = 10f;
    [SerializeField] Vector2 _preferredDistance = new Vector2(3.5f, 6f);

    [Header("Attack")]
    [SerializeField] float _windup = 0.8f;
    [SerializeField] Color _windupColor = new Color(0.7f, 0.4f, 1f);
    [SerializeField] float _cooldown = 2.5f;
    [SerializeField] float _muzzleDistance = 0.6f;

    [Header("Animation")]
    [SerializeField] string _attackClip = "Attack";
    [Tooltip("Attack frame held during the wind-up (sword raised).")]
    [SerializeField] int _windupFrame = 2;
    [Tooltip("Attack frame the swing plays from when the wave is thrown.")]
    [SerializeField] int _strikeFrame = 3;

    [Header("Losing interest")]
    [SerializeField] float _loseInterestRange = 13f;

    [Header("Warning")]
    [Tooltip("Width of the curved swipe mark shown during the wind-up (the wave is 1.6 wide).")]
    [SerializeField] float _swipeMarkWidth = 1.6f;
    [Tooltip("White flash this long before the wave is thrown: that flash = act now.")]
    [SerializeField] float _preHitFlash = 0.12f;

    public override AttackKind Kind => AttackKind.Heavy;

    HState _idle, _engaged, _reposition, _turn, _windupState;
    Vector3 _baseScale;
    bool _preHitFlashed;

    protected override void Awake() {
        base.Awake();
        _baseScale = _body != null ? _body.transform.localScale : Vector3.one;

        Fsm = new HStateMachine();
        _idle = new HState("Idle") {
            Tick = () => {
                Move(Vector2.zero);
                if (ToPlayer.magnitude < _aggroRange) Fsm.Go(_engaged);
            }
        };
        _engaged = new HState("Engaged") {
            Tick = () => { if (ToPlayer.magnitude > _loseInterestRange) Fsm.Go(_idle); }
        };
        _reposition = new HState("Reposition", _engaged) {
            Tick = () => {
                Vector2 to = ToPlayer;
                float d = to.magnitude;
                Vector2 v = Vector2.zero;
                if (d < _preferredDistance.x) v = -to.normalized * _moveSpeed;
                else if (d > _preferredDistance.y) v = PathDirection(_player.position, true) * _moveSpeed;
                v += SidestepForClearShot(_moveSpeed * 0.8f);
                Move(v + Separation() + MakeWay());
                if (_reposition.Time >= _cooldown && AskForTurn()) Fsm.Go(_turn);
            }
        };
        _turn = new HState("Turn", _engaged) {
            Exit = () => EndTurn()
        };
        _windupState = new HState("Windup", _turn) {
            Enter = () => {
                Move(Vector2.zero);
                _preHitFlashed = false;
                LookHold(_attackClip, _windupFrame, ToPlayer);
                if (Flash != null) Flash.Blink(_windupColor, 3, _windup / 3f, 0.8f);
                if (Tele != null) {
                    Tele.Swipe(_windup, _windupColor, () => ToPlayer, (_muzzleDistance * Size) + 0.3f, _swipeMarkWidth, 2f);
                }
            },
            Exit = ResetScale,
            Tick = () => {
                Move(Vector2.zero);
                float k = Mathf.Clamp01(_windupState.Time / _windup);
                if (_body != null) _body.transform.localScale = new Vector3(_baseScale.x * (1f + 0.3f * k), _baseScale.y * (1f - 0.15f * k), 1f);
                if (!_preHitFlashed && _windupState.Time >= _windup - _preHitFlash) {
                    _preHitFlashed = true;
                    if (Flash != null) Flash.Pulse(1f, _preHitFlash);
                }
                if (_windupState.Time >= _windup) {
                    LookPlay(_attackClip, _strikeFrame, ToPlayer);
                    Fire(ToPlayer.normalized);
                    Fsm.Go(_reposition);
                }
            }
        };
        Fsm.Go(_idle);
    }

    protected override void Tick() {
        Fsm.Tick(Time.deltaTime);
    }

    void Fire(Vector2 dir) {
        if (_swipePrefab == null) return;
        Sfx.Play("EnemySwipe");
        Projectile p = Instantiate(_swipePrefab, Pos + dir * (_muzzleDistance * Size), Quaternion.identity);
        p.Init(dir);
    }

    void ResetScale() { if (_body != null) _body.transform.localScale = _baseScale; }

    protected override void OnInterrupted() {
        ResetScale();
        Move(Vector2.zero);
        if (Fsm != null && Fsm.IsIn(_engaged)) Fsm.Go(_reposition);
    }
}
