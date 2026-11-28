using System.Collections.Generic;
using UnityEngine;

public class EnemyBoss : EnemyBase {
    [SerializeField] BossSpriteAnimator _anim;

    [Header("Moving")]
    [SerializeField] float _moveSpeed = 1.8f;
    [Tooltip("Notices you inside this distance.")]
    [SerializeField] float _aggroRange = 10f;
    [SerializeField] bool _waitForGate;
    [Header("Punish window (stands still after an attack so you can hit back)")]
    [SerializeField] float _comboRecover = 1.5f;
    [SerializeField] float _slamRecover = 1.1f;
    [SerializeField] float _castRecover = 0.9f;
    [SerializeField] float _swingRecover = 0.6f;

    [Header("Roaming between attacks")]
    [Tooltip("Between attacks he circles you inside this distance band (min, max).")]
    [SerializeField] Vector2 _roamBand = new Vector2(3f, 5.5f);
    [SerializeField] float _roamSpeed = 1.1f;
    [Tooltip("He switches circling direction every X to Y seconds.")]
    [SerializeField] Vector2 _strafeFlipTime = new Vector2(1.2f, 2.5f);
    [Header("Picking the next attack")]
    [Tooltip("Chance weights when several attacks are ready (higher = picked more often).")]
    [SerializeField] float _castWeight = 1f;
    [SerializeField] float _slamWeight = 1.2f;
    [SerializeField] float _swingWeight = 1f;
    [Tooltip("The attack he just did gets its weight multiplied by this, so he mixes it up (0 = never repeats).")]
    [Range(0, 1)][SerializeField] float _repeatPenalty = 0.3f;
    [Tooltip("After the combo he can't cast for at least this long, so parrying the combo isn't always rewarded with a free cast.")]
    [SerializeField] float _castLockAfterCombo = 3f;
    [Tooltip("He roams at least this long after an attack before starting the next one.")]
    [SerializeField] float _minRoamTime = 0.8f;
    [Tooltip("After the combo or a slam chain he backs off to this distance, which opens room for the cast and the arrows.")]
    [SerializeField] float _retreatDistance = 3.5f;
    [SerializeField] float _retreatSpeed = 3f;
    [Tooltip("Stops backing off after this long even if he isn't far enough yet (walls).")]
    [SerializeField] float _retreatMaxTime = 1.2f;
    [Tooltip("He may walk off screen while roaming. After this many seconds off screen he comes back in.")]
    [SerializeField] float _offscreenComeBack = 0.5f;
    [Tooltip("When coming back, he keeps walking in until he's this far inside the screen edge (0.1 = 10% of the screen).")]
    [SerializeField] float _comeBackMargin = 0.1f;
    [Tooltip("When he wants to attack but has to wait his turn, he stands still (Idle) for up to this long instead of running on the spot.")]
    [SerializeField] float _maxPlantedWait = 0.6f;
    [Tooltip("Only turns around once you're this far to its other side (stops it flipping when you're right above/below it).")]
    [SerializeField] float _turnDeadZone = 0.15f;

    [Header("Swing (Attack clip)")]
    [Tooltip("Only swings the '>' arrows when you're farther than this.")]
    [SerializeField] float _swingMinRange = 4.5f;
    [Tooltip("Seconds between swings.")]
    [SerializeField] float _swingCooldown = 1.6f;
    [Tooltip("Attack clip frame where he winds up. The warning lasts exactly as long as this frame is held.")]
    [SerializeField] int _swingTellFrame = 1;
    [Tooltip("Attack clip frame where the sword comes through: the '>' burst starts here.")]
    [SerializeField] int _swingFireFrame = 2;
    [SerializeField] Color _swingTellColor = Color.white;
    [Tooltip("Length of the aim line during the wind-up.")]
    [SerializeField] float _swingAimLength = 4f;

    [Header("'>' projectiles")]
    [SerializeField] Projectile _arrowPrefab;
    [Tooltip("He swings this many times in a row (random between min and max), one homing arrow per swing.")]
    [SerializeField] Vector2Int _swingsPerAttack = new Vector2Int(2, 4);
    [Tooltip("Animation speed of the follow-up swings after the first (the first uses the normal timing).")]
    [SerializeField] float _repeatSwingSpeed = 1.25f;
    [Tooltip("Arrows leave this many degrees off to the left / right (they alternate sides and curve in from that side).")]
    [SerializeField] float _arrowSpread = 25f;
    [Tooltip("Where the arrows come out, from his feet, facing right (the sword tip on the strike frame).")]
    [SerializeField] Vector2 _muzzle = new Vector2(0.62f, 1f);
    [SerializeField] Color _arrowTint = Color.white;

    [Header("Cast (lightning-rod swipe)")]
    [SerializeField] Projectile _castWavePrefab;
    [Tooltip("Only casts when you're at least this far away.")]
    [SerializeField] float _castMinRange = 2.5f;
    [Tooltip("Seconds between casts.")]
    [SerializeField] float _castCooldown = 7f;
    [Tooltip("Seconds into the fight before the first cast.")]
    [SerializeField] float _firstCastDelay = 3f;
    [Tooltip("Cast clip frame where he holds the sword up like a lightning rod. The warning lasts as long as this frame is held.")]
    [SerializeField] int _castTellFrame = 1;
    [Tooltip("Cast clip frame where the sword slams down and the wave is thrown.")]
    [SerializeField] int _castFireFrame = 2;
    [Tooltip("Red = Shift-parry or dodge only.")]
    [SerializeField] Color _castColor = new Color(1f, 0.2f, 0.15f);
    [Tooltip("Where the wave starts, from his feet, facing right.")]
    [SerializeField] Vector2 _castMuzzle = new Vector2(0.6f, 0.9f);
    [Tooltip("Width of the slash mark shown during the warning. Match it to the wave's height.")]
    [SerializeField] float _castMarkWidth = 1.9f;
    [Tooltip("Sparks from the sword tip while charging.")]
    [SerializeField] Vector2 _rodTip = new Vector2(0.21f, 1.7f);
    [SerializeField] float _sparkEvery = 0.12f;
    [Tooltip("The aim stops following you this many seconds before the wave is thrown, so a late sidestep works.")]
    [SerializeField] float _castAimLock = 0.3f;

    [Header("Jump slam (chains up to Max Slams)")]
    [SerializeField] Projectile _slamWavePrefab;
    [Tooltip("Starts a jump slam when you're within this distance.")]
    [SerializeField] float _slamRange = 7f;
    [SerializeField] float _slamCooldown = 4f;
    [Tooltip("Jumps in one chain if you keep dodging. A parry or a hit turns it into the combo instead.")]
    [SerializeField] int _maxSlams = 3;
    [Tooltip("After a slam hits or is parried, he waits this long (from the hit) before starting the combo.")]
    [SerializeField] float _comboBreath = 0.35f;
    [Tooltip("Longest single jump.")]
    [SerializeField] float _leapMaxDistance = 3f;
    [Tooltip("How fast the landing spot follows you while he's in the air. 0 = he lands where you stood when he took off.")]
    [SerializeField] float _slamTracking = 0f;
    [Tooltip("The landing spot stops following you this many seconds before he lands (only matters if Slam Tracking is above 0).")]
    [SerializeField] float _slamLock = 0.2f;
    [Tooltip("Where he lands relative to where you stood (x = how far in front of you, y = how far below you). He lands beside you, never on you; the drawn slash reaches you.")]
    [SerializeField] Vector2 _slamLandOffset = new Vector2(0.8f, 0.32f);
    [SerializeField] int _slamTellFrame = 1;
    [Tooltip("He leaves the ground on this frame and lands on Slam Frame.")]
    [SerializeField] int _leapStartFrame = 2;
    [SerializeField] int _slamFrame = 7;
    [Tooltip("Frame where he decides: next jump, combo, or recover. The frame before it is the landing pause between slams.")]
    [SerializeField] int _landFrame = 9;
    [Tooltip("Chained jumps restart the clip from this frame (2 = straight into the lift-off, no crouch).")]
    [SerializeField] int _chainFromFrame = 2;
    [SerializeField] Color _slamColor = Color.white;
    [Tooltip("He flashes white this long before the slam and before each combo strike lands: that flash = parry now.")]
    [SerializeField] float _preHitFlash = 0.12f;
    [Tooltip("Where the travelling slash starts, from his feet, facing right. It runs along the ground the way he faces.")]
    [SerializeField] Vector2 _slamWaveOffset = new Vector2(0.6f, 0.3f);
    [SerializeField] Color _slamWaveTint = Color.white;
    [Tooltip("Only the last slam of a chain sends the travelling slash (off = every slam does).")]
    [SerializeField] bool _slamWaveOnLastOnly = true;

    [Header("Combo (after you parry or get hit by a slam)")]
    [Tooltip("Frames where he steps in and flashes before a strike.")]
    [SerializeField] int[] _comboTellFrames = { 2, 4, 13 };
    [Tooltip("Strike frames (their hitboxes are in the list below).")]
    [SerializeField] int[] _comboStrikeFrames = { 3, 5, 14 };
    [SerializeField] float _comboStepSpeed = 7f;
    [Tooltip("He never stands closer than this beside you (centre to centre), so his body never overlaps you.")]
    [SerializeField] float _minBodyGap = 0.8f;
    [Tooltip("Height of your chest above your feet. He lines up so the middle of each slash is at your chest.")]
    [SerializeField] float _playerChest = 0.32f;
    [Tooltip("Small step forward on each strike frame, only while you're farther than that strike's stand distance (so he never walks into you).")]
    [SerializeField] float _comboLunge = 3f;
    [SerializeField] Color _comboTellColor = Color.white;
    [Tooltip("Child sprite that shows the slash drawing on strike frames.")]
    [SerializeField] SpriteRenderer _slashFx;
    [Tooltip("Slash drawing per strike (same order as Strike Frames). Empty = the frame already has it drawn.")]
    [SerializeField] Sprite[] _slashFxSprites = new Sprite[3];
    [SerializeField] float _slashFxTime = 0.18f;
    [Tooltip("Slash drawings are pushed this far out in front of him (like the player's slash).")]
    [SerializeField] float _slashFxOffset = 0.9f;
    [Tooltip("Size of the slash drawings (1 = as drawn). The hitboxes in the list are already sized for this.")]
    [SerializeField] float _slashFxScale = 1.4f;

    [Header("Phase 2 (same moves, harder)")]
    [Tooltip("Phase 2 starts when his HP drops to this fraction (0.5 = half).")]
    [Range(0, 1)][SerializeField] float _phase2At = 0.5f;
    [SerializeField] int _p2MaxSlams = 4;
    [Tooltip("Animation speed of the combo in phase 2 (1.2 = 20% faster).")]
    [SerializeField] float _p2ComboSpeed = 1.2f;
    [Tooltip("Animation speed of the cast in phase 2.")]
    [SerializeField] float _p2CastSpeed = 1.25f;
    [Tooltip("Chance that he skips the punish window after an attack and goes straight into another one (any attack in range, repeats allowed).")]
    [Range(0, 1)][SerializeField] float _p2SkipRecoverChance = 0.25f;
    [Tooltip("Roam, chase and back-off speed multiplier in phase 2.")]
    [SerializeField] float _p2MoveSpeed = 1.5f;
    [Tooltip("Most attacks he can chain like that before he has to take a punish window.")]
    [SerializeField] int _p2MaxChain = 1;
    [Tooltip("Fast straight arrows fired in a fan at the first swing, before the homing ones.")]
    [SerializeField] Projectile _p2FastArrowPrefab;
    [SerializeField] int _p2FastArrows = 3;
    [Tooltip("Degrees between the fast arrows of the fan.")]
    [SerializeField] float _p2FastSpread = 15f;

    [Header("Phase 2 scream")]
    [Tooltip("How long he screams (sword raised, the cast pose).")]
    [SerializeField] float _screamTime = 2f;
    [Tooltip("Cast clip frame he holds while screaming (sword up).")]
    [SerializeField] int _screamFrame = 1;
    [Tooltip("Camera size while focused on him (0.8 = zoom in 20%).")]
    [SerializeField] float _screamZoom = 0.8f;
    [Tooltip("Point on him the camera leans toward (from his feet).")]
    [SerializeField] Vector2 _screamFocusOffset = new Vector2(0f, 0.9f);
    [SerializeField] float _screamShake = 0.12f;
    [Tooltip("Impact frame when the phase 2 scream starts (real seconds, 0 = off).")]
    [SerializeField] float _screamImpactFrame = 0.1f;

    [Header("Death")]
    [Tooltip("Length of the Die clip; he greys out after it.")]
    [SerializeField] float _dieAnimTime = 0.9f;
    [SerializeField] float _greyFadeTime = 0.6f;
    [Tooltip("Colour the body fades to once he's lying dead.")]
    [SerializeField] Color _corpseColor = new Color(0.55f, 0.55f, 0.6f, 1f);
    [Tooltip("Black screen with white silhouettes on the killing blow (seconds, real time).")]
    [SerializeField] float _deathImpactFrame = 0.15f;
    [SerializeField] float _deathHitStop = 0.2f;
    [Tooltip("Slow motion while he falls: time scale and how long (real seconds).")]
    [SerializeField] float _deathSlowScale = 0.3f;
    [SerializeField] float _deathSlowTime = 1.4f;
    [SerializeField] float _deathShake = 0.3f;
    [Tooltip("Small shake when his body hits the ground.")]
    [SerializeField] float _landShake = 0.12f;
    [Tooltip("Camera zoom and vignette on him while he dies.")]
    [SerializeField] float _deathZoom = 0.75f;
    [SerializeField] float _deathFocusTime = 3f;

    [Header("Hitboxes (live only on their frame)")]
    [SerializeField] List<BossHitbox> _hitboxes = new List<BossHitbox> {
        new BossHitbox { clip = "Attack", frame = 2, center = new Vector2(0.62f, 0.92f), size = new Vector2(0.45f, 0.45f), damage = 15f },
        new BossHitbox { clip = "JumpAttack", frame = 7, center = new Vector2(0.57f, 0.64f), size = new Vector2(0.55f, 1.45f), damage = 25f },
        new BossHitbox { clip = "JumpAttack", frame = 7, center = new Vector2(0.15f, 1.51f), size = new Vector2(0.5f, 0.4f), damage = 25f },
        new BossHitbox { clip = "Combo", frame = 3, center = new Vector2(1.74f, 0.92f), size = new Vector2(0.56f, 1.82f), damage = 15f },
        new BossHitbox { clip = "Combo", frame = 3, center = new Vector2(0.94f, 1.67f), size = new Vector2(1.05f, 0.49f), damage = 15f },
        new BossHitbox { clip = "Combo", frame = 5, center = new Vector2(1.36f, 0.85f), size = new Vector2(0.49f, 1.54f), damage = 15f },
        new BossHitbox { clip = "Combo", frame = 5, center = new Vector2(0.76f, 1.48f), size = new Vector2(0.7f, 0.28f), damage = 15f },
        new BossHitbox { clip = "Combo", frame = 14, center = new Vector2(0.57f, 0.64f), size = new Vector2(0.55f, 1.45f), damage = 25f },
        new BossHitbox { clip = "Combo", frame = 14, center = new Vector2(0.15f, 1.51f), size = new Vector2(0.5f, 0.4f), damage = 25f },
    };
    [Tooltip("Hits count as coming from his side at your height (+ this), so guarding toward his side parries them. If you are completely inside the hitbox, a parry in any direction works.")]
    [SerializeField] float _hitOriginHeight = 0f;
    [Tooltip("The player's layer(s) the hitboxes look for.")]
    [SerializeField] LayerMask _playerMask = ~0;

    public override AttackKind Kind => AttackKind.Heavy;
    public bool IsEngaged => Fsm != null && Fsm.IsIn(_engaged);

    public void Engage() {
        _waitForGate = false;
        if (Fsm != null && Fsm.IsIn(_idle)) Fsm.Go(_engaged);
    }
    public bool InPhase2 => _phase2;
    int MaxSlams => _phase2 ? _p2MaxSlams : _maxSlams;
    float MoveMult => _phase2 ? _p2MoveSpeed : 1f;

    HState _idle, _engaged, _chase, _roam, _retreat, _recover, _scream, _turn, _swing, _cast, _slam, _combo, _comboWait;
    readonly List<BossHitbox> _live = new List<BossHitbox>();
    readonly HashSet<BossHitbox> _alreadyHit = new HashSet<BossHitbox>();
    static readonly Collider2D[] _hits = new Collider2D[8];
    Vector2 _aim = Vector2.right;
    int _swingsLeft;
    int _swingIndex;
    int _chainedSkips;
    float _cooldownLeft;
    float _castCooldownLeft;
    float _nextSpark;
    bool _charging;
    float _chargeLeft;
    float _waitingForTurn;
    HState _lastAttack, _pendingPick, _afterRecover;
    float _recoverFor;
    bool _phase2;
    float _sinceAttack = 99f;
    float _nextStrafeFlip;
    float _strafeSide = 1f;
    float _slamCooldownLeft;
    int _slamCount;
    bool _toCombo;
    float _toComboAt;
    float _flashAt = -1f;
    float _offscreenFor;
    bool _leaping;
    Vector2 _leapFrom, _landTarget;
    float _leapT, _leapDur;
    float _fxTimer;
    float _slamSide = 1f;
    Collider2D _myCol;

    bool FacingLeft => _body != null && _body.flipX;

    protected override void Awake() {
        base.Awake();
        if (_anim == null) _anim = GetComponentInChildren<BossSpriteAnimator>();
        if (_anim != null) _anim.FrameEntered += OnFrame;
        _myCol = GetComponent<Collider2D>();
        if (_slashFx != null) _slashFx.enabled = false;

        Fsm = new HStateMachine();
        _idle = new HState("Idle") {
            Enter = () => { Move(Vector2.zero); Anim("Idle"); },
            Tick = () => { if (!_waitForGate && ToPlayer.magnitude <= _aggroRange) Fsm.Go(_engaged); }
        };
        _engaged = new HState("Engaged") {
            Enter = () => _castCooldownLeft = Mathf.Max(_castCooldownLeft, _firstCastDelay),
            Tick = () => {
                _cooldownLeft -= Time.deltaTime;
                _castCooldownLeft -= Time.deltaTime;
                _slamCooldownLeft -= Time.deltaTime;
                if (!Fsm.IsIn(_turn)) Face(ToPlayer);
                if (!_phase2 && !Fsm.IsIn(_turn) && _health.Current <= _health.Max * _phase2At) Fsm.Go(_scream);
            }
        };
        _scream = new HState("Phase2Scream", _engaged) {
            Enter = () => {
                _phase2 = true;
                Sfx.Play("BossScream");
                Move(Vector2.zero);
                Face(ToPlayer);
                if (_anim != null) _anim.ShowStill("Cast", _screamFrame);
                ScreenVignette.Show(_screamTime);
                GameFeel.ImpactFrame(_screamImpactFrame);
                GameFeel.Shake(_screamShake, _screamTime);
                CameraFollow.Focus(transform, _screamFocusOffset, _screamZoom, _screamTime);
            },
            Tick = () => {
                Move(Vector2.zero);
                if (_scream.Time >= _screamTime) {
                    _sinceAttack = 0f;
                    Fsm.Go(_roam);
                }
            }
        };
        _chase = new HState("Chase", _engaged) {
            Tick = () => {
                _sinceAttack += Time.deltaTime;
                if (TryAttack()) return;
                if (ToPlayer.magnitude <= _roamBand.y - 0.3f && OnScreen(_comeBackMargin)) { Fsm.Go(_roam); return; }
                Anim("Run");
                Move(PathDirection(_player.position, true) * _moveSpeed * MoveMult + Separation() * 0.3f);
            }
        };
        _engaged.Initial = _chase;
        _roam = new HState("Roam", _engaged) {
            Enter = () => _nextStrafeFlip = Random.Range(_strafeFlipTime.x, _strafeFlipTime.y),
            Tick = () => {
                _sinceAttack += Time.deltaTime;
                if (TryAttack()) return;
                Vector2 to = ToPlayer;
                float d = to.magnitude;
                if (d > _roamBand.y || TooLongOffscreen()) { Fsm.Go(_chase); return; }
                _nextStrafeFlip -= Time.deltaTime;
                if (_nextStrafeFlip <= 0f) {
                    _strafeSide = -_strafeSide;
                    _nextStrafeFlip = Random.Range(_strafeFlipTime.x, _strafeFlipTime.y);
                }
                Vector2 dir = d > 0.001f ? to / d : Vector2.right;
                Vector2 v = Vector2.Perpendicular(dir) * _strafeSide * _roamSpeed * MoveMult;
                if (d < _roamBand.x) v -= dir * _roamSpeed * MoveMult;
                if (!HasClearPath(Pos + v.normalized, false, out _, 1f)) { _strafeSide = -_strafeSide; v = -v; }
                Move(v + Separation() + MakeWay());
                Anim(v.sqrMagnitude > 0.01f ? "Run" : "Idle");
            }
        };
        _recover = new HState("Recover", _engaged) {
            Enter = () => { Move(Vector2.zero); Anim("Idle"); },
            Tick = () => {
                Move(Vector2.zero);
                if (_recover.Time >= _recoverFor) Fsm.Go(_afterRecover ?? _roam);
            }
        };
        _retreat = new HState("Retreat", _engaged) {
            Tick = () => {
                _sinceAttack += Time.deltaTime;
                Vector2 to = ToPlayer;
                Vector2 away = to.sqrMagnitude > 0.001f ? -to.normalized : Vector2.left;
                if (TooLongOffscreen()) { Fsm.Go(_chase); return; }
                if (to.magnitude >= _retreatDistance || _retreat.Time >= _retreatMaxTime) { Fsm.Go(_roam); return; }
                Move(away * _retreatSpeed * MoveMult + Separation());
                Face(away);
                Anim("Run");
            }
        };
        _turn = new HState("Turn", _engaged) {
            Exit = () => { _flashAt = -1f; _sinceAttack = 0f; EndTurn(); ClearHitboxes(); _charging = false; StopLeap(); }
        };
        _slam = new HState("JumpSlam", _turn) {
            Enter = () => {
                _slamCount = 0;
                _toCombo = false;
                StartJump(0);
            },
            Tick = () => {
                if (_flashAt > 0f && Time.time >= _flashAt) {
                    _flashAt = -1f;
                    if (Flash != null) Flash.Pulse(1f, _preHitFlash, _slamColor);
                }
                if (_leaping) TickLeap();
                else Move(Vector2.zero);
                TickHitboxes();
                if (_anim.Done) {
                    _slamCooldownLeft = _slamCooldown;
                    Recover(_slamRecover, _retreat);
                }
            }
        };
        _comboWait = new HState("ComboBreath", _turn) {
            Enter = () => { Move(Vector2.zero); Anim("Idle"); },
            Tick = () => {
                Move(Vector2.zero);
                if (Time.time >= _toComboAt) Fsm.Go(_combo);
            }
        };
        _combo = new HState("Combo", _turn) {
            Enter = () => {
                Face(ToPlayer);
                SetIgnorePlayer(true);
                PlayFrames("Combo");
            },
            Tick = () => {
                if (_flashAt > 0f && Time.time >= _flashAt) {
                    _flashAt = -1f;
                    if (Flash != null) Flash.Pulse(1f, _preHitFlash, _comboTellColor);
                }
                TickHitboxes();
                int strikeNow = System.Array.IndexOf(_comboStrikeFrames, _anim.Frame);
                if (strikeNow >= 0) {
                    bool roomToLunge = Mathf.Abs(ToPlayer.x) > StandFor(strikeNow).x + 0.05f;
                    Move(roomToLunge ? (FacingLeft ? Vector2.left : Vector2.right) * _comboLunge : Vector2.zero);
                }
                else if (_player != null) {
                    Face(ToPlayer);
                    Vector2 stand = StandFor(NextComboStrike(_anim.Frame));
                    float side = FacingLeft ? -1f : 1f;
                    Vector2 to = (Vector2)_player.position - new Vector2(side * stand.x, stand.y) - Pos;
                    float step = Mathf.Min(_comboStepSpeed, to.magnitude / Mathf.Max(Time.deltaTime, 0.001f));
                    Move(to.magnitude > 0.05f ? to.normalized * step : Vector2.zero);
                }
                else Move(Vector2.zero);
                if (_anim.Done) {
                    _slamCooldownLeft = _slamCooldown;
                    _cooldownLeft = 0f;
                    _castCooldownLeft = Mathf.Max(_castCooldownLeft, _castLockAfterCombo);
                    Recover(_comboRecover, _retreat);
                }
            }
        };
        _cast = new HState("Cast", _turn) {
            Enter = () => {
                Move(Vector2.zero);
                _aim = AimAtPlayer(_castMuzzle);
                Face(_aim);
                PlayFrames("Cast");
            },
            Tick = () => {
                Move(Vector2.zero);
                TickHitboxes();
                if (_charging) {
                    _chargeLeft -= Time.deltaTime;
                    if (_chargeLeft > _castAimLock) _aim = AimAtPlayer(_castMuzzle);
                    _nextSpark -= Time.deltaTime;
                    if (_nextSpark <= 0f) {
                        _nextSpark = _sparkEvery;
                        GameFeel.Spark(Local(_rodTip), Random.insideUnitCircle.normalized, _castColor, 0.7f, 4);
                    }
                }
                if (_anim.Done) {
                    _castCooldownLeft = _castCooldown;
                    _cooldownLeft = Mathf.Max(_cooldownLeft, _swingCooldown * 0.5f);
                    Recover(_castRecover, _roam);
                }
            }
        };
        _swing = new HState("Swing", _turn) {
            Enter = () => {
                Move(Vector2.zero);
                _aim = AimAtPlayer(_muzzle);
                Face(_aim);
                _swingsLeft = Random.Range(_swingsPerAttack.x, _swingsPerAttack.y + 1);
                _swingIndex = 0;
                PlayFrames("Attack");
            },
            Tick = () => {
                Move(Vector2.zero);
                if (_flashAt > 0f && Time.time >= _flashAt) {
                    _flashAt = -1f;
                    if (Flash != null) Flash.Pulse(1f, _preHitFlash, _swingTellColor);
                }
                TickHitboxes();
                if (_anim.Done) {
                    _swingsLeft--;
                    _swingIndex++;
                    if (_swingsLeft > 0) {
                        if (_anim != null) _anim.PlayFrames("Attack", true, 0, _repeatSwingSpeed);
                        return;
                    }
                    _cooldownLeft = _swingCooldown;
                    Recover(_swingRecover, _roam);
                }
            }
        };
        Fsm.Go(_idle);
    }

    protected override void OnDisable() {
        base.OnDisable();
        if (_anim != null) _anim.FrameEntered -= OnFrame;
    }

    protected override void Tick() {
        UpdateSlashFx();
        if (Fsm != null) Fsm.Tick(Time.deltaTime);
    }

    void OnFrame(string clip, int frame) {
        ClearHitboxes();
        foreach (var h in _hitboxes)
            if (h.clip == clip && h.frame == frame) _live.Add(h);
        TickHitboxes();

        if (clip == "Attack" && Fsm.IsIn(_swing)) {
            if (frame == _swingTellFrame) SwingTell();
            if (frame == _swingFireFrame) {
                if (_swingIndex == 0 && _phase2 && _p2FastArrowPrefab != null) FireFastFan();
                int side = _swingIndex % 2 == 0 ? 1 : -1;
                FireArrow(Quaternion.Euler(0f, 0f, side * _arrowSpread) * _aim, side);
            }
        }
        if (clip == "JumpAttack" && Fsm.IsIn(_slam)) {
            if (frame == _slamTellFrame) SlamTell(_slamTellFrame);
            if (frame == _leapStartFrame) StartLeap();
            if (frame == _slamFrame) SlamImpact();
            if (frame == _landFrame) {
                if (_toCombo) Fsm.Go(_comboWait);
                else if (++_slamCount < MaxSlams && ToPlayer.magnitude <= _slamRange) {
                    SlamTell(_chainFromFrame);
                    StartJump(_chainFromFrame);
                }
            }
        }
        if (clip == "Combo" && Fsm.IsIn(_combo)) {
            if (System.Array.IndexOf(_comboTellFrames, frame) >= 0) _flashAt = Time.time + Mathf.Max(0f, FrameTime("Combo", frame) - _preHitFlash);
            int strike = System.Array.IndexOf(_comboStrikeFrames, frame);
            if (strike >= 0) {
                ShowSlashFx(strike);
            }
        }
        if (clip == "Cast" && Fsm.IsIn(_cast)) {
            if (frame == _castTellFrame) CastTell();
            if (frame == _castFireFrame) { _charging = false; FireCast(); }
        }
    }

    bool OnScreen(float margin) {
        Camera cam = Camera.main;
        if (cam == null) return true;
        Vector3 v = cam.WorldToViewportPoint(Pos + Vector2.up * 0.6f);
        return v.x > margin && v.x < 1f - margin && v.y > margin && v.y < 1f - margin;
    }

    bool TooLongOffscreen() {
        _offscreenFor = OnScreen(0f) ? 0f : _offscreenFor + Time.deltaTime;
        return _offscreenFor >= _offscreenComeBack;
    }

    bool TryAttack() {
        if (_sinceAttack < _minRoamTime) return false;
        float d = ToPlayer.magnitude;
        bool castOk = _castCooldownLeft <= 0f && d >= _castMinRange && _castWavePrefab != null;
        bool slamOk = _slamCooldownLeft <= 0f && d <= _slamRange;
        bool swingOk = _cooldownLeft <= 0f && d >= _swingMinRange && _arrowPrefab != null;
        if ((_pendingPick == _cast && !castOk) || (_pendingPick == _slam && !slamOk) || (_pendingPick == _swing && !swingOk)) _pendingPick = null;
        if (_pendingPick == null) {
            float wc = castOk ? _castWeight * (_lastAttack == _cast ? _repeatPenalty : 1f) : 0f;
            float wj = slamOk ? _slamWeight * (_lastAttack == _slam ? _repeatPenalty : 1f) : 0f;
            float ws = swingOk ? _swingWeight * (_lastAttack == _swing ? _repeatPenalty : 1f) : 0f;
            float roll = Random.value * (wc + wj + ws);
            if (wc + wj + ws <= 0f) _pendingPick = null;
            else if (roll < wc) _pendingPick = _cast;
            else if (roll < wc + wj) _pendingPick = _slam;
            else _pendingPick = _swing;
        }
        HState pick = _pendingPick;

        if (pick == null) {
            _waitingForTurn = 0f;
            if (CombatDirector.IsAttacking(this)) EndTurn();
            return false;
        }
        if (AskForTurn()) {
            _waitingForTurn = 0f;
            _lastAttack = pick;
            _pendingPick = null;
            Fsm.Go(pick);
            return true;
        }
        _waitingForTurn += Time.deltaTime;
        if (_waitingForTurn > _maxPlantedWait) return false;
        Move(Vector2.zero);
        Anim("Idle");
        return true;
    }

    Vector2 StandFor(int strike) {
        BossHitbox main = null;
        if (strike >= 0 && strike < _comboStrikeFrames.Length)
            foreach (var h in _hitboxes)
                if (h.clip == "Combo" && h.frame == _comboStrikeFrames[strike] && (main == null || h.size.x * h.size.y > main.size.x * main.size.y)) main = h;
        if (main == null) return new Vector2(_minBodyGap, _playerChest);
        return new Vector2(Mathf.Max(main.center.x, _minBodyGap), main.center.y - _playerChest);
    }

    void Recover(float seconds, HState next) {
        if (_phase2 && _chainedSkips < _p2MaxChain && Random.value < _p2SkipRecoverChance) {
            HState chain = PickAnyAttack();
            if (chain != null) {
                _chainedSkips++;
                _lastAttack = chain;
                Fsm.Go(chain);
                return;
            }
        }
        _chainedSkips = 0;
        _recoverFor = seconds;
        _afterRecover = next;
        Fsm.Go(_recover);
    }

    HState PickAnyAttack() {
        float d = ToPlayer.magnitude;
        var pool = new List<HState>();
        if (d >= _castMinRange && _castWavePrefab != null) pool.Add(_cast);
        if (d <= _slamRange) pool.Add(_slam);
        if (d >= _swingMinRange && _arrowPrefab != null) pool.Add(_swing);
        if (pool.Count == 0) return null;
        return pool[Random.Range(0, pool.Count)];
    }

    int NextComboStrike(int frame) {
        for (int i = 0; i < _comboStrikeFrames.Length; i++) if (_comboStrikeFrames[i] > frame) return i;
        return _comboStrikeFrames.Length - 1;
    }

    void StartJump(int fromFrame) {
        Face(ToPlayer);
        if (_anim != null) _anim.PlayFrames("JumpAttack", true, fromFrame);
    }

    void SlamTell(int fromFrame) {
        Face(ToPlayer);
        float untilSlam = _anim.FrameSeconds("JumpAttack", fromFrame, _slamFrame - 1);
        _flashAt = Time.time + Mathf.Max(0f, untilSlam - _preHitFlash);
    }

    Vector2 DesiredLanding() {
        if (_player == null) return Pos;
        Vector2 target = _player.position;
        Vector2 land = target - new Vector2(_slamSide * _slamLandOffset.x, _slamLandOffset.y);
        Vector2 jump = land - _leapFrom;
        if (jump.magnitude > _leapMaxDistance) land = _leapFrom + jump.normalized * _leapMaxDistance;
        return land;
    }

    void StartLeap() {
        _leapFrom = Pos;
        _leapT = 0f;
        _leapDur = Mathf.Max(0.05f, _anim.FrameSeconds("JumpAttack", _leapStartFrame, _slamFrame - 1));
        _slamSide = _player != null && _player.position.x < Pos.x ? -1f : 1f;
        if (_body != null) _body.flipX = _slamSide < 0f;
        _landTarget = DesiredLanding();
        _leaping = true;
        SetIgnorePlayer(true);
    }

    void TickLeap() {
        _leapT += Time.deltaTime;
        if (_leapDur - _leapT > _slamLock) _landTarget = Vector2.MoveTowards(_landTarget, DesiredLanding(), _slamTracking * Time.deltaTime);
        Vector2 jump = _landTarget - _leapFrom;
        if (jump.magnitude > _leapMaxDistance) _landTarget = _leapFrom + jump.normalized * _leapMaxDistance;
        float left = Mathf.Max(_leapDur - _leapT, Time.deltaTime);
        Move(Vector2.ClampMagnitude((_landTarget - Pos) / left, 30f));
    }

    void StopLeap() {
        _leaping = false;
        SetIgnorePlayer(false);
    }

    void SetIgnorePlayer(bool ignore) {
        if (_myCol == null || _pc == null) return;
        foreach (var c in _pc.GetComponentsInChildren<Collider2D>()) Physics2D.IgnoreCollision(_myCol, c, ignore);
    }

    void SlamImpact() {
        StopLeap();
        Move(Vector2.zero);
        Vector2 from = Local(_slamWaveOffset);
        GameFeel.Shake(0.08f, 0.15f);
        Sfx.Play("BossSlam");
        if (_slamWavePrefab == null) return;
        if (_slamWaveOnLastOnly && !_phase2 && _slamCount < MaxSlams - 1) return;
        Vector2 dir = AimAtPlayer(_slamWaveOffset);
        Projectile p = Instantiate(_slamWavePrefab, from, Quaternion.identity);
        var sr = p.GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = _slamWaveTint;
        p.Init(dir);
    }


    void ShowSlashFx(int strike) {
        if (_slashFx == null || _slashFxSprites == null || strike >= _slashFxSprites.Length || _slashFxSprites[strike] == null) return;
        _slashFx.sprite = _slashFxSprites[strike];
        _slashFx.flipX = FacingLeft;
        _slashFx.transform.localPosition = new Vector3(FacingLeft ? -_slashFxOffset : _slashFxOffset, 0f, 0f);
        _slashFx.transform.localScale = new Vector3(_slashFxScale, _slashFxScale, 1f);
        _slashFx.enabled = true;
        Sfx.Play("BossSlash");
        _fxTimer = _slashFxTime;
        UpdateSlashFx();
    }

    void UpdateSlashFx() {
        if (_slashFx == null || !_slashFx.enabled) return;
        _fxTimer -= Time.deltaTime;
        if (_fxTimer <= 0f) { _slashFx.enabled = false; return; }
        Color c = _slashFx.color;
        c.a = Mathf.Clamp01(_fxTimer / _slashFxTime);
        _slashFx.color = c;
    }

    void OnStrikeResult(BossHitbox h, HitResult r) {
        if (h.clip == "JumpAttack" && Fsm.IsIn(_slam) && (r == HitResult.Full || r == HitResult.Imperfect || r == HitResult.Perfect))
            { _toCombo = true; _toComboAt = Time.time + _comboBreath; }
    }

    void CastTell() {
        _aim = AimAtPlayer(_castMuzzle);
        Face(_aim);
        float tell = FrameTime("Cast", _castTellFrame);
        _charging = true;
        _chargeLeft = tell;
        _nextSpark = 0f;
        if (Flash != null) Flash.Blink(_castColor, 4, tell / 4f, 0.9f);
        if (Tele != null) {
            Tele.Swipe(tell, _castColor, () => _aim, _castMuzzle.x + 0.4f, _castMarkWidth, 2.5f);
        }
    }

    void FireCast() {
        Vector2 from = Local(_castMuzzle);
        Projectile p = Instantiate(_castWavePrefab, from, Quaternion.identity);
        var sr = p.GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = _castColor;
        p.Init(_aim);
        Sfx.Play("BossCast");
        GameFeel.Spark(from, _aim, _castColor, 1.2f, 12);
        GameFeel.Shake(0.06f, 0.15f);
    }

    void SwingTell() {
        _aim = AimAtPlayer(_muzzle);
        Face(_aim);
        float tell = FrameTime("Attack", _swingTellFrame);
        _flashAt = Time.time + Mathf.Max(0f, tell - _preHitFlash);
        if (Tele != null) {
            Tele.Aim(tell, _swingTellColor, _swingAimLength, () => _aim, 1.5f);
        }
    }


    void FireFastFan() {
        Vector2 aim = AimAtPlayer(_muzzle);
        float mid = (_p2FastArrows - 1) * 0.5f;
        for (int i = 0; i < _p2FastArrows; i++) {
            Vector2 d = Quaternion.Euler(0f, 0f, (i - mid) * _p2FastSpread) * aim;
            Projectile p = Instantiate(_p2FastArrowPrefab, Local(_muzzle), Quaternion.identity);
            var sr = p.GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = _arrowTint;
            p.Init(d);
        }
    }

    void FireArrow(Vector2 dir, int side) {
        if (_arrowPrefab == null) return;
        Sfx.Play("BossArrow");
        Projectile p = Instantiate(_arrowPrefab, Local(_muzzle), Quaternion.identity);
        var sr = p.GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = _arrowTint;
        p.Init(dir, side);
    }

    void TickHitboxes() {
        if (_live.Count == 0 || _pc == null) return;
        for (int k = 0; k < _live.Count; k++) {
            var h = _live[k];
            if (_alreadyHit.Contains(h)) continue;
            Vector2 c = Local(h.center);
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(_playerMask);
            int n = Physics2D.OverlapBox(c, h.size, 0f, filter, _hits);
            for (int i = 0; i < n; i++) {
                if (_hits[i].GetComponentInParent<PlayerController>() == null) continue;
                _alreadyHit.Add(h);
                foreach (var other in _live) _alreadyHit.Add(other);
                Vector2 origin = InsideBox(_hits[i].bounds, c, h.size)
                    ? (Vector2)_pc.transform.position
                    : new Vector2(Pos.x, _pc.transform.position.y + _hitOriginHeight);
                HitResult r = StrikePlayer(origin, h.damage, h.shiftOnly);
                OnStrikeResult(h, r);
                return;
            }
        }
    }

    static bool InsideBox(Bounds b, Vector2 center, Vector2 size) {
        Vector2 half = size * 0.5f;
        return b.min.x >= center.x - half.x && b.max.x <= center.x + half.x && b.min.y >= center.y - half.y && b.max.y <= center.y + half.y;
    }

    void ClearHitboxes() {
        _live.Clear();
        _alreadyHit.Clear();
    }

    Vector2 Local(Vector2 p) {
        if (FacingLeft) p.x = -p.x;
        return Pos + p;
    }

    Vector2 AimAtPlayer(Vector2 muzzle) {
        if (_player == null) return FacingLeft ? Vector2.left : Vector2.right;
        Vector2 d = (Vector2)_player.position + Vector2.up * 0.4f - Local(muzzle);
        return d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.right;
    }

    float FrameTime(string clip, int frame) {
        var c = _anim != null ? _anim.Get(clip) : null;
        if (c == null || c.frameMs == null || frame >= c.frameMs.Length) return 0.3f;
        float speed = _anim != null && _anim.Current == clip ? _anim.EffectiveSpeed : 1f;
        return c.frameMs[frame] / 1000f / speed;
    }

    void Anim(string state) {
        if (_anim != null) _anim.PlayState(state);
    }

    void PlayFrames(string clip) {
        if (_anim != null) _anim.PlayFrames(clip, true, 0, ClipSpeed(clip));
    }

    float ClipSpeed(string clip) {
        if (!_phase2) return 1f;
        if (clip == "Combo") return _p2ComboSpeed;
        if (clip == "Cast") return _p2CastSpeed;
        return 1f;
    }

    void Face(Vector2 dir) {
        if (_body == null) return;
        if (dir.x > _turnDeadZone) _body.flipX = false;
        else if (dir.x < -_turnDeadZone) _body.flipX = true;
    }

    protected override bool KeepCorpse => true;

    protected override void OnCorpse() {
        StopLeap();
        ClearHitboxes();
        if (_slashFx != null) _slashFx.enabled = false;
        if (_anim != null) _anim.PlayState("Die", true);
        GameFeel.ImpactFrame(_deathImpactFrame);
        GameFeel.HitStop(_deathHitStop);
        GameFeel.SlowMo(_deathSlowScale, _deathSlowTime);
        GameFeel.Shake(_deathShake, 0.6f);
        Vector3 chest = transform.position + Vector3.up * 0.8f;
        GameFeel.Spark(chest, Vector2.left, Color.white, 2f, 24);
        GameFeel.Spark(chest, Vector2.right, Color.white, 2f, 24);
        GameFeel.Spark(chest, Vector2.up, Color.white, 2f, 16);
        CameraFollow.Focus(transform, _screamFocusOffset, _deathZoom, _deathFocusTime);
        ScreenVignette.Show(_deathFocusTime);
        StartCoroutine(GreyOut());
    }

    System.Collections.IEnumerator GreyOut() {
        yield return new WaitForSeconds(_dieAnimTime);
        GameFeel.Shake(_landShake, 0.25f);
        GameFeel.Spark(transform.position + Vector3.up * 0.1f, Vector2.left, new Color(0.8f, 0.8f, 0.8f), 1.4f, 10);
        GameFeel.Spark(transform.position + Vector3.up * 0.1f, Vector2.right, new Color(0.8f, 0.8f, 0.8f), 1.4f, 10);
        Color from = _body != null ? _body.color : Color.white;
        float t = 0f;
        while (t < _greyFadeTime) {
            t += Time.deltaTime;
            if (_body != null) _body.color = Color.Lerp(from, _corpseColor, t / _greyFadeTime);
            yield return null;
        }
        if (_body != null) _body.color = _corpseColor;
        if (_body != null) _body.sortingOrder -= 1;
    }

    protected override void OnInterrupted() {
        Move(Vector2.zero);
        ClearHitboxes();
        _charging = false;
        StopLeap();
        if (_slashFx != null) _slashFx.enabled = false;
        _slamCooldownLeft = Mathf.Max(_slamCooldownLeft, _slamCooldown);
        Anim("Idle");
        if (Fsm != null && Fsm.IsIn(_engaged)) {
            _cooldownLeft = _swingCooldown;
            Fsm.Go(_roam);
        }
    }

    void OnDrawGizmosSelected() {
        if (_hitboxes == null) return;
        string clip = _anim != null ? _anim.Current : null;
        int frame = _anim != null ? _anim.Frame : -1;
        foreach (var h in _hitboxes) {
            bool live = Application.isPlaying && _live.Contains(h);
            bool onFrame = clip == h.clip && frame == h.frame;
            Gizmos.color = live ? new Color(1f, 0.1f, 0.1f, 0.9f) : onFrame ? new Color(1f, 0.6f, 0.1f, 0.8f) : new Color(1f, 1f, 1f, 0.25f);
            Gizmos.DrawWireCube(Local(h.center), h.size);
        }
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(Local(_muzzle), 0.06f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(Local(_castMuzzle), 0.08f);
        Gizmos.DrawWireSphere(Local(_rodTip), 0.05f);
    }
}
