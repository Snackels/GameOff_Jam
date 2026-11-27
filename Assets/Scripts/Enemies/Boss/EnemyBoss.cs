using UnityEngine;

public class EnemyBoss : EnemyBase {
    [SerializeField] BossSpriteAnimator _anim;

    [Header("Moving")]
    [SerializeField] float _moveSpeed = 1.8f;
    [Tooltip("Notices you inside this distance.")]
    [SerializeField] float _aggroRange = 10f;
    [Tooltip("Stops walking in when this close.")]
    [SerializeField] float _holdDistance = 2.2f;
    [Tooltip("Starts walking again only once you're this much past Hold Distance (stops it stutter-stepping).")]
    [SerializeField] float _holdSlack = 0.4f;
    [Tooltip("Only turns around once you're this far to its other side (stops it flipping when you're right above/below it).")]
    [SerializeField] float _turnDeadZone = 0.15f;

    public override AttackKind Kind => AttackKind.Heavy;

    HState _idle, _engaged, _chase, _hold;

    protected override void Awake() {
        base.Awake();
        if (_anim == null) _anim = GetComponentInChildren<BossSpriteAnimator>();

        Fsm = new HStateMachine();
        _idle = new HState("Idle") {
            Enter = () => { Move(Vector2.zero); Anim("Idle"); },
            Tick = () => { if (ToPlayer.magnitude <= _aggroRange) Fsm.Go(_engaged); }
        };
        _engaged = new HState("Engaged") {
            Tick = () => Face(ToPlayer)
        };
        _chase = new HState("Chase", _engaged) {
            Enter = () => Anim("Run"),
            Tick = () => {
                if (ToPlayer.magnitude <= _holdDistance) { Fsm.Go(_hold); return; }
                Move(PathDirection(_player.position, true) * _moveSpeed + Separation() * 0.3f);
            }
        };
        _hold = new HState("Hold", _engaged) {
            Enter = () => { Move(Vector2.zero); Anim("Idle"); },
            Tick = () => {
                Move(Vector2.zero);
                if (ToPlayer.magnitude > _holdDistance + _holdSlack) Fsm.Go(_chase);
            }
        };
        Fsm.Go(_idle);
    }

    protected override void Tick() {
        Fsm.Tick(Time.deltaTime);
    }

    void Anim(string state) {
        if (_anim != null) _anim.PlayState(state);
    }

    void Face(Vector2 dir) {
        if (_body == null) return;
        if (dir.x > _turnDeadZone) _body.flipX = false;
        else if (dir.x < -_turnDeadZone) _body.flipX = true;
    }

    protected override void OnInterrupted() {
        Move(Vector2.zero);
        Anim("Idle");
        if (Fsm != null && Fsm.IsIn(_engaged)) Fsm.Go(_hold);
    }
}
