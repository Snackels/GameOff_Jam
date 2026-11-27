using UnityEngine;

public class EnemyShooter : EnemyBase {
    [SerializeField] Projectile _bulletPrefab;
    [SerializeField] float _aggroRange = 9f;

    [Header("Pattern")]
    [SerializeField] float _tellTime = 0.4f;
    [SerializeField] Color _tellColor = new Color(1f, 0.6f, 0.2f);
    [SerializeField] int _shotsPerBurst = 3;
    [SerializeField] float _shotInterval = 0.25f;
    [SerializeField] float _burstCooldown = 1.6f;
    [SerializeField] float _muzzleDistance = 0.45f;

    [Header("Losing interest")]
    [SerializeField] float _loseInterestRange = 12f;

    [Header("Warning")]
    [Tooltip("Length of the aim line shown during the warning.")]
    [SerializeField] float _aimLineLength = 3f;

    [Header("Line of fire")]
    [Tooltip("If another enemy is between it and you, it slides sideways at this speed until it has a clear shot.")]
    [SerializeField] float _sidestepSpeed = 1.2f;

    public override AttackKind Kind => AttackKind.Ranged;

    HState _idle, _engaged, _wait, _turn, _tell, _fire;
    int _shotsLeft;
    float _nextShot;

    protected override void Awake() {
        base.Awake();
        Fsm = new HStateMachine();
        _idle = new HState("Idle") {
            Tick = () => { if (ToPlayer.magnitude < _aggroRange) Fsm.Go(_engaged); }
        };
        _engaged = new HState("Engaged") {
            Tick = () => { if (ToPlayer.magnitude > _loseInterestRange) Fsm.Go(_idle); }
        };
        _wait = new HState("Wait", _engaged) {
            Tick = () => {
                Move(Separation() * 0.5f + MakeWay() + SidestepForClearShot(_sidestepSpeed));
                if (_wait.Time >= _burstCooldown && AskForTurn()) Fsm.Go(_turn);
            }
        };
        _turn = new HState("Turn", _engaged) {
            Exit = () => EndTurn()
        };
        _tell = new HState("Tell", _turn) {
            Enter = () => {
                if (Flash != null) Flash.Blink(_tellColor, 2, _tellTime / 2f, 0.7f);
                if (Tele != null) Tele.Aim(_tellTime, _tellColor, _aimLineLength, () => ToPlayer);
            },
            Tick = () => { if (_tell.Time >= _tellTime) Fsm.Go(_fire); }
        };
        _fire = new HState("Fire", _turn) {
            Enter = () => { _shotsLeft = _shotsPerBurst; _nextShot = 0f; },
            Tick = () => {
                if (_fire.Time < _nextShot) return;
                Shoot();
                _shotsLeft--;
                _nextShot += _shotInterval;
                if (_shotsLeft <= 0) Fsm.Go(_wait);
            }
        };
        Fsm.Go(_idle);
    }

    protected override void Tick() {
        Move(Vector2.zero);
        Fsm.Tick(Time.deltaTime);
    }

    void Shoot() {
        if (_bulletPrefab == null || _player == null) return;
        Vector2 dir = ToPlayer.normalized;
        Projectile p = Instantiate(_bulletPrefab, Pos + dir * _muzzleDistance, Quaternion.identity);
        p.Init(dir);
    }

    protected override void OnInterrupted() {
        if (Fsm != null && Fsm.IsIn(_engaged)) Fsm.Go(_wait);
    }
}
