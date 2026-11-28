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
    [Tooltip("Raises the bullet spawn to gun height.")]
    [SerializeField] float _muzzleHeight = 0.5f;

    [Header("Muzzle flash")]
    [SerializeField] SpriteRenderer _muzzleFlash;
    [SerializeField] float _muzzleFlashTime = 0.06f;
    [SerializeField] float _muzzleFlashScale = 0.5f;

    [Header("Animation")]
    [SerializeField] string _shotClip = "Shot";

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
    float _muzzleOffAt;
    Collider2D _playerCol;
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
                LookHold(_shotClip, 0, ToPlayer);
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
        if (_muzzleFlash != null && _muzzleFlash.enabled && Time.time >= _muzzleOffAt) _muzzleFlash.enabled = false;
        Fsm.Tick(Time.deltaTime);
    }

    void Shoot() {
        if (_bulletPrefab == null || _player == null) return;
        Sfx.Play("EnemyShoot");
        Vector2 dir = ToPlayer.normalized;
        Vector2 muzzle = Pos + dir * (_muzzleDistance * Size) + Vector2.up * (_muzzleHeight * Size);
        Vector2 target = (Vector2)_player.position;
        if (_playerCol == null) _playerCol = _player.GetComponentInChildren<Collider2D>();
        if (_playerCol != null) target = _playerCol.bounds.center;
        dir = (target - muzzle).normalized;
        Projectile p = Instantiate(_bulletPrefab, muzzle, Quaternion.identity);
        p.Init(dir);
        LookPlay(_shotClip, 0, dir);
        ShowMuzzle(muzzle, dir);
    }

    void ShowMuzzle(Vector2 at, Vector2 dir) {
        if (_muzzleFlash == null) return;
        _muzzleFlash.enabled = true;
        _muzzleFlash.transform.position = at;
        _muzzleFlash.transform.right = dir;
        _muzzleFlash.transform.localScale = Vector3.one * _muzzleFlashScale;
        _muzzleOffAt = Time.time + _muzzleFlashTime;
    }

    protected override void OnInterrupted() {
        if (Fsm != null && Fsm.IsIn(_engaged)) Fsm.Go(_wait);
    }
}
