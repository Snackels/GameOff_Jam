using UnityEngine;

public class EnemyMelee : EnemyBase {
    [SerializeField] float _moveSpeed = 1.6f;
    [SerializeField] float _aggroRange = 8f;
    [SerializeField] float _attackRange = 1.1f;

    [Header("Combo")]
    [SerializeField] float _windup = 0.5f;
    [SerializeField] Color _windupColor = new Color(1f, 0.5f, 0.2f);
    [Tooltip("Gap before each strike. Length = number of strikes. First is after the wind-up.")]
    [SerializeField] float[] _strikeGaps = { 0.15f, 0.4f, 0.4f, 0.7f };
    [SerializeField] float _tellTime = 0.12f;
    [SerializeField] float _strikeReach = 1.3f;
    [SerializeField] float _strikeArc = 70f;
    [SerializeField] float _strikeLunge = 2f;
    [SerializeField] float _damage = 12f;
    [SerializeField] float _recovery = 0.9f;
    [Header("Stay on the player between strikes")]
    [Tooltip("Before each strike it steps back in to this distance, so every strike reaches you (parry knockback can't make it whiff).")]
    [SerializeField] float _comboDistance = 0.8f;
    [Tooltip("How fast it closes the gap between strikes.")]
    [SerializeField] float _comboStepSpeed = 5f;

    [Header("Strike visual")]
    [SerializeField] SpriteRenderer _strikeFx;
    [Tooltip("Slash VFX frames, played in order over Strike Fx Time.")]
    [SerializeField] Sprite[] _strikeFxFrames;
    [SerializeField] float _strikeFxTime = 0.24f;
    [Tooltip("Size of the slash VFX.")]
    [SerializeField] float _strikeFxScale = 0.8f;
    [Tooltip("How far in front of it the slash VFX appears.")]
    [SerializeField] float _strikeFxForward = 0.7f;
    [Tooltip("Raises the slash VFX to chest height.")]
    [SerializeField] float _strikeFxHeight = 0.5f;

    [Header("Animation")]
    [SerializeField] string _attackClip = "Attack";
    [Tooltip("Attack frame held while it winds up (arm pulled back before the slap).")]
    [SerializeField] int _windupFrame = 1;
    [Tooltip("Attack frame the strike plays from.")]
    [SerializeField] int _strikeFrame = 2;

    [Header("Losing interest")]
    [Tooltip("Gives up and goes back to Idle when you get this far away (bigger than Aggro Range so it doesn't flicker).")]
    [SerializeField] float _loseInterestRange = 12f;

    [Header("Waiting for its turn")]
    [Tooltip("Radius of the waiting ring: while another enemy has the turn, it stalks around you at this distance.")]
    [SerializeField] float _waitDistance = 2.4f;
    [Tooltip("Walk speed while keeping that distance (slower than Move Speed looks calmer).")]
    [SerializeField] float _waitMoveSpeed = 1.1f;
    [Tooltip("During the breath window the waiting ring grows by this much, so they visibly back off.")]
    [SerializeField] float _breathBackOff = 0.8f;
    [Tooltip("If it has the turn but can't reach you in this many seconds, it gives the turn back.")]
    [SerializeField] float _giveUpApproachAfter = 3f;

    [Header("Low health: flee + sneaky hit")]
    [Tooltip("Below this fraction of its HP it stops fighting fair: runs off, then waits for an opening (0.3 = 30%).")]
    [Range(0, 1)][SerializeField] float _fleeBelow = 0.3f;
    [Tooltip("How far from you it runs to. Keep it on screen (your camera shows about 5 units up/down).")]
    [SerializeField] float _fleeDistance = 4f;
    [SerializeField] float _fleeSpeed = 2.4f;
    [Tooltip("It waits for an opening (you're mid-combo on someone). After this many seconds it goes anyway.")]
    [SerializeField] float _lurkPatience = 4f;
    [Tooltip("Speed of the dash back in for the sneaky hit.")]
    [SerializeField] float _sneakSpeed = 4.5f;
    [Tooltip("Short warning flash before the sneaky hit (shorter than the normal wind-up, but never zero).")]
    [SerializeField] float _sneakTell = 0.25f;
    [SerializeField] float _sneakDamage = 10f;
    [Tooltip("Open for punishment after the sneaky hit, then it runs off again.")]
    [SerializeField] float _sneakRecovery = 0.6f;

    public override AttackKind Kind => AttackKind.Melee;

    HState _idle, _engaged, _wait, _turn, _approach, _telegraph, _attack, _stepIn, _tell, _recover;
    HState _fleeing, _retreat, _lurk, _sneak, _dart, _sneakTellState, _sneakRecover;
    bool LowHealth => _health.Current <= _health.Max * _fleeBelow;
    int _strike;
    float _stepInTime;
    Vector2 _swingDir = Vector2.right;
    float _fxTimer;

    protected override void Awake() {
        base.Awake();
        BuildStates();
    }

    void BuildStates() {
        Fsm = new HStateMachine();

        _idle = new HState("Idle") {
            Tick = () => {
                Move(Vector2.zero);
                if (ToPlayer.magnitude <= _aggroRange) Fsm.Go(_engaged);
            }
        };

        _engaged = new HState("Engaged") {
            Tick = () => {
                if (ToPlayer.magnitude > _loseInterestRange) Fsm.Go(_idle);
                else if (LowHealth && !Fsm.IsIn(_turn)) Fsm.Go(_fleeing);
            }
        };

        _wait = new HState("Wait", _engaged) {
            Tick = () => {
                Vector2 pp = _player != null ? (Vector2)_player.position : Pos;
                float radius = _waitDistance + (CombatDirector.InBreath ? _breathBackOff : 0f);
                Vector2 spot = CombatDirector.WaitSpot(this, pp, radius);
                Vector2 toSpot = spot - Pos;
                Vector2 v = toSpot.magnitude > 0.1f
                    ? PathDirection(spot, false) * Mathf.Min(_waitMoveSpeed, toSpot.magnitude * 3f)
                    : Vector2.zero;
                Move(v + Separation() + MakeWay());
                if (ToPlayer.magnitude <= radius + 1f && AskForTurn()) Fsm.Go(_turn);
            }
        };

        _turn = new HState("Turn", _engaged) {
            Exit = () => EndTurn()
        };

        _approach = new HState("Approach", _turn) {
            Tick = () => {
                if (_approach.Time > _giveUpApproachAfter) { Fsm.Go(_wait); return; }
                Vector2 to = ToPlayer;
                if (to.magnitude > (_attackRange * Size)) Move(PathDirection(_player.position, true) * _moveSpeed + Separation() * 0.3f);
                else Fsm.Go(_telegraph);
            }
        };

        _telegraph = new HState("Telegraph", _turn) {
            Enter = () => {
                Move(Vector2.zero);
                LookHold(_attackClip, _windupFrame, ToPlayer);
                if (Flash != null) Flash.Blink(_windupColor, 3, _windup / 3f, 0.8f);
            },
            Tick = () => { if (_telegraph.Time >= _windup) Fsm.Go(_attack); }
        };

        _attack = new HState("Attack", _turn) {
            Enter = () => _strike = 0
        };

        _stepIn = new HState("StepIn", _attack) {
            Enter = () => _stepInTime = Mathf.Max(_strikeGaps[_strike], _tellTime + 0.01f) - _tellTime,
            Tick = () => {
                Vector2 to = ToPlayer;
                if (to.magnitude > (_comboDistance * Size))
                    Move(to.normalized * Mathf.Min(_comboStepSpeed, (to.magnitude - (_comboDistance * Size)) / Mathf.Max(0.01f, Time.deltaTime)));
                else Move(Vector2.zero);
                if (_stepIn.Time >= _stepInTime) Fsm.Go(_tell);
            }
        };

        _tell = new HState("Tell", _attack) {
            Enter = () => {
                Move(Vector2.zero);
                Vector2 to = ToPlayer;
                _swingDir = to.sqrMagnitude > 0.0001f ? to.normalized : _swingDir;
                LookHold(_attackClip, _windupFrame, _swingDir);
                if (Flash != null) Flash.Pulse(0.9f, _tellTime);
                if (Tele != null) {
                    Tele.Aim(_tellTime, Color.white, (_strikeReach * Size), () => _swingDir, 1.5f);
                }
            },
            Tick = () => {
                Move(Vector2.zero);
                if (_tell.Time < _tellTime) return;
                Strike(_damage);
                _strike++;
                Fsm.Go(_strike >= _strikeGaps.Length ? _recover : _stepIn);
            }
        };

        _recover = new HState("Recover", _engaged) {
            Enter = () => Move(Vector2.zero),
            Tick = () => {
                Move(Vector2.zero);
                if (_recover.Time >= _recovery) Fsm.Go(_wait);
            }
        };

        BuildFleeStates();
        Fsm.Go(_idle);
    }

    void BuildFleeStates() {
        _fleeing = new HState("Fleeing") {
            Tick = () => { if (ToPlayer.magnitude > _loseInterestRange) Fsm.Go(_idle); }
        };

        _retreat = new HState("Retreat", _fleeing) {
            Tick = () => {
                Vector2 pp = _player != null ? (Vector2)_player.position : Pos;
                Vector2 away = Pos - pp;
                Vector2 spot = pp + (away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.right) * _fleeDistance;
                Move(PathDirection(spot, false) * _fleeSpeed + Separation());
                if (away.magnitude >= _fleeDistance - 0.3f || _retreat.Time > 3f) Fsm.Go(_lurk);
            }
        };

        _lurk = new HState("Lurk", _fleeing) {
            Tick = () => {
                Vector2 to = ToPlayer;
                float d = to.magnitude;
                Vector2 dir = d > 0.001f ? to / d : Vector2.right;
                float side = Mathf.Repeat(_lurk.Time, 4f) < 2f ? 1f : -1f;
                Vector2 v = Vector2.Perpendicular(dir) * side * 0.6f;
                if (d < _fleeDistance - 0.5f) v -= dir * _fleeSpeed * 0.5f;
                else if (d > _fleeDistance + 0.5f) v += dir * _waitMoveSpeed;
                Move(v + Separation() + MakeWay());

                bool opening = (_pc != null && _pc.IsAttacking) || _lurk.Time >= _lurkPatience;
                if (_lurk.Time > 0.8f && opening && AskForTurn()) Fsm.Go(_sneak);
            }
        };

        _sneak = new HState("Sneak", _fleeing) {
            Exit = () => EndTurn()
        };

        _dart = new HState("Dart", _sneak) {
            Tick = () => {
                if (_dart.Time > 2f) { Fsm.Go(_retreat); return; }
                if (ToPlayer.magnitude > (_attackRange * Size)) Move(PathDirection(_player.position, true) * _sneakSpeed);
                else Fsm.Go(_sneakTellState);
            }
        };

        _sneakTellState = new HState("SneakTell", _sneak) {
            Enter = () => {
                Move(Vector2.zero);
                Vector2 to = ToPlayer;
                _swingDir = to.sqrMagnitude > 0.0001f ? to.normalized : _swingDir;
                LookHold(_attackClip, _windupFrame, _swingDir);
                if (Flash != null) Flash.Blink(_windupColor, 1, _sneakTell, 0.9f);
                if (Tele != null) {
                    Tele.Aim(_sneakTell, _windupColor, (_strikeReach * Size), () => _swingDir, 1.5f);
                }
            },
            Tick = () => {
                Move(Vector2.zero);
                if (_sneakTellState.Time < _sneakTell) return;
                Strike(_sneakDamage);
                Fsm.Go(_sneakRecover);
            }
        };

        _sneakRecover = new HState("SneakRecover", _fleeing) {
            Enter = () => Move(Vector2.zero),
            Tick = () => {
                Move(Vector2.zero);
                if (_sneakRecover.Time >= _sneakRecovery) Fsm.Go(_retreat);
            }
        };
    }

    public override void CancelTurnIfNotStarted() {
        if (Fsm == null) return;
        if (Fsm.IsIn(_approach)) Fsm.Go(_wait);
        else if (Fsm.IsIn(_dart)) Fsm.Go(_lurk);
    }

    protected override void Tick() {
        UpdateFx();
        Fsm.Tick(Time.deltaTime);
    }

    void Strike(float damage) {
        Move(_swingDir * (_strikeLunge * Size));
        LookPlay(_attackClip, _strikeFrame, _swingDir);
        ShowFx();
        Sfx.Play("EnemySwing");
        Vector2 to = ToPlayer;
        if (to.magnitude <= (_strikeReach * Size) && Vector2.Angle(_swingDir, to) <= _strikeArc) {
            StrikePlayer(Pos, damage);
        }
    }

    void ShowFx() {
        if (_strikeFx == null) return;
        _fxTimer = _strikeFxTime;
        _strikeFx.enabled = true;
        float side = _swingDir.x < 0f ? -1f : 1f;
        _strikeFx.transform.position = Pos + new Vector2(side * _strikeFxForward * Size, _strikeFxHeight * Size);
        _strikeFx.transform.rotation = Quaternion.identity;
        _strikeFx.flipX = side < 0f;
        _strikeFx.flipY = false;
        Color c = _strikeFx.color; c.a = 1f; _strikeFx.color = c;
        SetFxFrame();
        _strikeFx.transform.localScale = Vector3.one * _strikeFxScale;
    }

    void UpdateFx() {
        if (_strikeFx == null) return;
        _fxTimer -= Time.deltaTime;
        _strikeFx.enabled = _fxTimer > 0;
        if (_strikeFx.enabled) SetFxFrame();
    }

    void SetFxFrame() {
        if (_strikeFxFrames == null || _strikeFxFrames.Length == 0) return;
        float k = 1f - Mathf.Clamp01(_fxTimer / Mathf.Max(0.01f, _strikeFxTime));
        _strikeFx.sprite = _strikeFxFrames[Mathf.Min(_strikeFxFrames.Length - 1, (int)(k * _strikeFxFrames.Length))];
    }

    protected override void OnInterrupted() {
        if (Fsm != null) Fsm.Go(Fsm.IsIn(_fleeing) ? _sneakRecover : _recover);
        Move(Vector2.zero);
        if (_strikeFx != null) _strikeFx.enabled = false;
    }
}
