using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour {
    #region Config
    [Header("InputAction")]
    [SerializeField] InputActionReference _move;
    [SerializeField] InputActionReference _dive;
    [SerializeField] InputActionReference _dash;
    [SerializeField] InputActionReference _attack;
    [SerializeField] InputActionReference _parry;

    [Header("Sprite")]
    [SerializeField] Animator _animator;
    [SerializeField] SpriteRenderer _spriteRenderer;

    [Header("Move Config")]
    [SerializeField] float _moveSpeed = 1.5f;

    [Header("Dive Config")]
    [SerializeField] float _diveDistance = 2f;
    [SerializeField] float _diveCoolDown = .15f;
    [SerializeField] float _iFrameTime = .4f;
    [SerializeField] AnimationClip _diveClip;
    float _lastDivePressTime = -999f;
    float _diveReadyTime = -999f;

    [Header("Dash Config")]
    [SerializeField] float _dashDistance = 1.8f;
    [SerializeField] float _dashTime = .12f;
    [SerializeField] Stamina _stamina;
    [SerializeField] float _dashCost = 1f;
    float _lastDashPressTime = -999f;

    [Header("After Image Config")]
    [SerializeField] Sprite _idleDownSprite;
    [SerializeField] Sprite _idleUpSprite;
    [SerializeField] Sprite _idleSideSprite;
    [SerializeField] Sprite _runSideSprite;
    [SerializeField] Sprite _dash0Sprite;
    [SerializeField] Sprite _dash1Sprite;
    [SerializeField] AfterimageSpawner _afterImages;
    List<TrailFrame> _dashSeq = new();

    [Header("Combat")]
    [SerializeField] PlayerCombat _combat;
    float _lastAttackPressTime = -999f;

    [SerializeField] Health _health;

    [Header("Flinch (full hit)")]
    [SerializeField] float _flinchTime = 0.4f;
    [SerializeField] float _flinchDistance = 0.6f;
    [SerializeField] float _flinchHeight = 0.25f;
    [SerializeField] float _flinchLandTime = 0.12f;
    [SerializeField] float _flinchHitStop = 0.06f;
    [SerializeField] float _flinchShake = 0.15f;
    [SerializeField] Color _flinchFlashColor = new Color(1f, 0.25f, 0.25f);
    Vector2 _flinchDir;
    Vector3 _bodyBasePos;

    [Header("Inner damage (imperfect parry)")]
    [SerializeField] Color _innerBlinkColor = new Color(1f, 0.2f, 0.2f);
    [SerializeField] int _innerBlinks = 3;
    [SerializeField] float _innerBlinkInterval = 0.08f;
    [SerializeField] float _innerShake = 0.07f;

    [Header("Parry success effects")]
    [SerializeField] Color _perfectSparkColor = new Color(1f, 0.95f, 0.7f);
    [SerializeField] Color _imperfectSparkColor = new Color(1f, 0.6f, 0.5f);
    [SerializeField] Color _freezeSparkColor = new Color(0.75f, 0.95f, 1f);
    [SerializeField] float _perfectSparkScale = 1f;
    [SerializeField] float _imperfectSparkScale = 0.8f;
    [SerializeField] int _perfectSparkCount = 10;
    [SerializeField] int _imperfectSparkCount = 5;
    [SerializeField] int _freezeSparkCount = 14;
    [SerializeField] float _perfectHitStop = 0.05f;
    [SerializeField] float _perfectShake = 0.05f;
    [SerializeField] float _sparkDistance = 0.35f;
    [SerializeField] Vector2 _chestOffset = new Vector2(0f, 0.35f);
    [Tooltip("Ring blast on a successful parry (perfect = full size, imperfect = Imperfect Ring Scale of it).")]
    [SerializeField] float _parryRingRadius = 1.3f;
    [SerializeField] float _parryRingTime = 0.25f;
    [SerializeField] float _parryRingWidth = 0.08f;
    [SerializeField] float _imperfectRingScale = 0.7f;

    [Header("Player Config")]
    [SerializeField] float _inputBufferTime = .2f;
    Vector2 _actionDir;

    float _stateTimer;

    struct TrailFrame {
        public Sprite Sprite;
        public bool FlipX;

        public TrailFrame(Sprite sprite, bool flipX) {
            Sprite = sprite;
            FlipX = flipX;
        }
    }

    enum PlayerState {
        Idle,
        Run,
        Dive,
        Dash,
        Attack,
        Parry,
        ShiftParry,
        ShiftRelease,
        Flinch
    }

    enum PlayerFacing {
        Up,
        Down,
        Side
    }

    Rigidbody2D _rb;
    Vector2 _moveInput;
    Vector2 _velocity;
    string _currentAnim;

    PlayerState _currentState = PlayerState.Idle;
    PlayerFacing _currentFacing = PlayerFacing.Down;

    bool HasMoveInput => _moveInput.sqrMagnitude > 0.01f;
    bool DiveBuffered => Time.time - _lastDivePressTime <= _inputBufferTime;
    bool DashBuffered => Time.time - _lastDashPressTime <= _inputBufferTime;
    bool CanDive => Time.time >= _diveReadyTime;
    bool CanDash => _stamina == null || _stamina.CanSpend(_dashCost);
    public bool AttackBuffered => Time.time - _lastAttackPressTime <= _inputBufferTime;
    public void ConsumeAttack() => _lastAttackPressTime = -999f;
    public bool IsInvincible => (_currentState == PlayerState.Dive && _stateTimer > _diveClip.length - _iFrameTime)
                                || _currentState == PlayerState.Flinch;
    public bool ParryHeld => _parry.action.IsPressed();
    public bool IsGuarding => _currentState == PlayerState.Parry || _currentState == PlayerState.ShiftParry || _currentState == PlayerState.ShiftRelease;
    public bool IsShiftCharged => _currentState == PlayerState.ShiftParry || _currentState == PlayerState.ShiftRelease;
    public bool ParryPressedThisFrame => _parry.action.WasPressedThisFrame();
    public bool IsAttacking => _currentState == PlayerState.Attack;

    #endregion

    #region Update
    SpriteFlash _flash;

    void Awake() {
        _flash = _spriteRenderer.GetComponent<SpriteFlash>();
        if (_flash == null) _flash = _spriteRenderer.gameObject.AddComponent<SpriteFlash>();
        _rb = GetComponent<Rigidbody2D>();
        if (_stamina == null) _stamina = GetComponent<Stamina>();
        if (_health == null) _health = GetComponent<Health>();
        _bodyBasePos = _spriteRenderer.transform.localPosition;
    }

    void OnEnable() {
        _move.action.Enable();
        _dive.action.Enable();
        _dash.action.Enable();
        _attack.action.Enable();
        _parry.action.Enable();
    }

    void OnDisable() {
        _move.action.Disable();
        _dive.action.Disable();
        _dash.action.Disable();
        _attack.action.Disable();
        _parry.action.Disable();
    }

    void Start() {
        ChangeState(PlayerState.Idle);
    }

    void Update() {
        ReadInput();

        bool diveIFrames = IsInvincible && _currentState != PlayerState.Flinch;
        _spriteRenderer.color = diveIFrames ? new Color(1, 1, 1, 0.5f) : Color.white;

        if (_currentState == PlayerState.ShiftParry) _flash.SetAmount(_combat.ShiftFlashAmount);

        switch (_currentState) {
            case PlayerState.Idle: UpdateIdle(); break;
            case PlayerState.Run: UpdateRun(); break;
            case PlayerState.Dive: UpdateDive(); break;
            case PlayerState.Dash: UpdateDash(); break;
            case PlayerState.Attack: UpdateAttack(); break;
            case PlayerState.Parry: UpdateParry(); break;
            case PlayerState.ShiftParry: UpdateShiftParry(); break;
            case PlayerState.ShiftRelease: UpdateShiftRelease(); break;
            case PlayerState.Flinch: UpdateFlinch(); break;
        }
    }

    void ReadInput() {
        bool divePressed = _dive.action.WasPressedThisFrame();
        bool dashPressed = _dash.action.WasPressedThisFrame();
        bool attackPressed = _attack.action.WasPressedThisFrame();
        _moveInput = _move.action.ReadValue<Vector2>();

        if (divePressed) _lastDivePressTime = Time.time;
        if (dashPressed) {
            _lastDashPressTime = Time.time;
            if (_stamina != null && !_stamina.CanSpend(_dashCost)) _stamina.NotifyEmpty();
        }
        if (attackPressed) _lastAttackPressTime = Time.time;
    }

    void FixedUpdate() {
        _rb.linearVelocity = _velocity;
    }

    #endregion
    #region States

    void ChangeState(PlayerState next) {
        ExitState(_currentState);
        _currentState = next;

        switch (next) {
            case PlayerState.Idle:
                _velocity = Vector2.zero;
                PlayAnim("Idle_" + _currentFacing);
                break;
            case PlayerState.Run:
                UpdateFacing();
                _velocity = _moveSpeed * _moveInput;
                PlayAnim("Run_" + _currentFacing);
                break;
            case PlayerState.Dive:
                UpdateFacing();
                ChooseActionDir();

                _lastDivePressTime = -999f;

                float diveSpeed = _diveDistance / _diveClip.length;

                _velocity = _actionDir * diveSpeed;
                _stateTimer = _diveClip.length;
                string diveFacing = _currentFacing == PlayerFacing.Side ? "Down" : _currentFacing.ToString();

                PlayAnim("Dive_" + diveFacing, true);
                break;
            case PlayerState.Dash:
                ChooseActionDir();
                BuildDashTrail();
                UpdateFacing();

                _lastDashPressTime = -999f;
                if (_stamina != null) _stamina.TrySpend(_dashCost);
                Sfx.Play("Dash");

                float dashSpeed = _dashDistance / _dashTime;

                _velocity = _actionDir * dashSpeed;
                _stateTimer = _dashTime;

                _animator.enabled = false;
                _currentAnim = null;
                _spriteRenderer.sprite = _dashSeq[0].Sprite;
                _spriteRenderer.flipX = _dashSeq[0].FlipX;
                _afterImages.Begin(_dashTime);
                break;
            case PlayerState.Attack:
                _combat.BeginAttack();
                break;
            case PlayerState.Parry:
                _velocity = Vector2.zero;
                _combat.BeginParry();
                break;
            case PlayerState.ShiftParry:
                _velocity = Vector2.zero;
                _combat.BeginShiftParry();
                break;
            case PlayerState.ShiftRelease:
                _velocity = Vector2.zero;
                _combat.BeginShiftRelease();
                break;
            case PlayerState.Flinch:
                _stateTimer = 0;

                Vector2 toAttacker = -_flinchDir;
                _currentFacing = toAttacker.y > 0 ? PlayerFacing.Up : PlayerFacing.Down;
                if (Mathf.Abs(toAttacker.x) > 0.01f) _spriteRenderer.flipX = toAttacker.x < 0;
                PlayAnim(toAttacker.y > 0 ? "Flinch_Up" : "Flinch_Down", true);
                break;
        }
    }

    void ExitState(PlayerState old) {
        switch (old) {
            case PlayerState.Idle:
                break;
            case PlayerState.Run:
                break;
            case PlayerState.Dive:
                _diveReadyTime = Time.time + _diveCoolDown;
                break;
            case PlayerState.Dash:
                _animator.enabled = true;
                _afterImages.Stop();
                break;
            case PlayerState.Attack:
                break;
            case PlayerState.Parry:
                break;
            case PlayerState.ShiftParry:
                break;
            case PlayerState.Flinch:
                _spriteRenderer.transform.localPosition = _bodyBasePos;
                break;
        }
    }

    #endregion
    #region Update State

    void UpdateIdle() {
        if (TryStartDive()) return;
        if (TryStartDash()) return;
        if (TryStartAttack()) return;
        if (TryStartParry()) return;

        if (HasMoveInput) {
            ChangeState(PlayerState.Run);
            return;
        }
    }

    void UpdateRun() {
        if (TryStartDive()) return;
        if (TryStartDash()) return;
        if (TryStartAttack()) return;
        if (TryStartParry()) return;

        if (!HasMoveInput) {
            ChangeState(PlayerState.Idle);
            return;
        }

        UpdateFacing();
        _velocity = _moveSpeed * _moveInput;
        PlayAnim("Run_" + _currentFacing);
    }

    void UpdateDive() {
        _stateTimer -= Time.deltaTime;
        if (_stateTimer <= 0) {
            ChangeState(HasMoveInput ? PlayerState.Run : PlayerState.Idle);
        }
    }

    void UpdateDash() {
        _stateTimer -= Time.deltaTime;
        if (_stateTimer > 0) {
            float progress = 1f - _stateTimer / _dashTime;
            int i = Mathf.Min(Mathf.FloorToInt(progress * _dashSeq.Count), _dashSeq.Count - 1);
            _spriteRenderer.sprite = _dashSeq[i].Sprite;
            _spriteRenderer.flipX = _dashSeq[i].FlipX;
            return;
        }

        if (TryStartDash()) return;
        if (TryStartDive()) return;
        ChangeState(HasMoveInput ? PlayerState.Run : PlayerState.Idle);
    }

    void UpdateAttack() {
        if (TryStartDive() || TryStartDash() || TryStartParry()) {
            _combat.CancelCombo();
            return;
        }
        if (_combat.TickAttack()) {
            ChangeState(HasMoveInput ? PlayerState.Run : PlayerState.Idle);
        }
    }

    void UpdateParry() {
        if (TryStartDive() || TryStartDash() || TryStartShiftParry()) return;
        if (_combat.TickParry()) {
            ChangeState(HasMoveInput ? PlayerState.Run : PlayerState.Idle);
        }
    }

    void UpdateShiftParry() {
        if (TryStartDive() || TryStartDash()) return;
        if (_combat.TickShiftParry()) {
            if (_combat.InShiftWindow) ChangeState(PlayerState.ShiftRelease);
            else ChangeState(HasMoveInput ? PlayerState.Run : PlayerState.Idle);
        }
    }

    void UpdateShiftRelease() {
        if (TryStartDive() || TryStartDash()) return;
        if (_combat.TickShiftRelease()) {
            ChangeState(HasMoveInput ? PlayerState.Run : PlayerState.Idle);
        }
    }

    #endregion
    #region Try Start State

    bool TryStartDive() {
        if (DiveBuffered && CanDive) {
            ChangeState(PlayerState.Dive);
            return true;
        }
        return false;
    }

    bool TryStartDash() {
        if (DashBuffered && CanDash) {
            ChangeState(PlayerState.Dash);
            return true;
        }
        return false;
    }

    bool TryStartAttack() {
        if (AttackBuffered && _combat.CanAttack) {
            ChangeState(PlayerState.Attack);
            return true;
        }
        return false;
    }

    bool TryStartParry() {
        if (ParryPressedThisFrame || (ParryHeld && _combat.CanAutoParry)) {
            ChangeState(PlayerState.Parry);
            return true;
        }
        return false;
    }

    void UpdateFlinch() {
        _stateTimer += Time.deltaTime;
        float t = _stateTimer;
        if (t < _flinchTime) {
            float k = t / _flinchTime;
            _velocity = _flinchDir * (_flinchDistance / _flinchTime) * 2f * (1f - k);
            float h = _flinchHeight * Mathf.Sin(k * Mathf.PI);
            _spriteRenderer.transform.localPosition = _bodyBasePos + new Vector3(0, h, 0);
        }
        else {
            _velocity = Vector2.zero;
            _spriteRenderer.transform.localPosition = _bodyBasePos;
            if (t >= _flinchTime + _flinchLandTime) ChangeState(HasMoveInput ? PlayerState.Run : PlayerState.Idle);
        }
    }

    bool TryStartShiftParry() {
        if (_combat.CanShiftParry) {
            ChangeState(PlayerState.ShiftParry);
            return true;
        }
        return false;
    }

    #endregion
    #region Face Direction

    void ChooseActionDir() {
        _actionDir = HasMoveInput ? _moveInput.normalized : FacingVector();
    }

    Vector2 FacingVector() => _currentFacing switch {
        PlayerFacing.Up => new(0, 1),
        PlayerFacing.Down => new(0, -1),
        _ => _spriteRenderer.flipX ? new(-1, 0) : new(1, 0)
    };

    public void FaceDirection(Vector2 dir) {
        if (Mathf.Abs(dir.x) >= Mathf.Abs(dir.y)) {
            _currentFacing = PlayerFacing.Side;
            _spriteRenderer.flipX = dir.x < 0;
        }
        else {
            _currentFacing = dir.y < 0 ? PlayerFacing.Down : PlayerFacing.Up;
        }
    }

    void UpdateFacing() {
        if (!HasMoveInput) return;
        FaceDirection(_moveInput);
    }

    TrailFrame FrameForDir(int d) => d switch {
        0 => new TrailFrame(_idleSideSprite, false),
        1 => new TrailFrame(_idleUpSprite, _spriteRenderer.flipX),
        2 => new TrailFrame(_idleSideSprite, true),
        _ => new TrailFrame(_idleDownSprite, _spriteRenderer.flipX),
    };

    int DirFromVector(Vector2 v) {
        if (Mathf.Abs(v.x) >= Mathf.Abs(v.y)) {
            return v.x < 0 ? 2 : 0;
        }
        else {
            return v.y < 0 ? 3 : 1;
        }
    }

    #endregion

    void BuildDashTrail() {
        _dashSeq.Clear();
        int start = DirFromVector(FacingVector());
        int target = DirFromVector(_actionDir);

        _dashSeq.Add(new TrailFrame(_spriteRenderer.sprite, _spriteRenderer.flipX));

        int diff = (target - start + 4) % 4;
        int step = diff == 3 ? -1 : 1;
        if (diff == 2 && start == 0) step = -1;

        int d = start;

        while (d != target) {
            d = (d + step + 4) % 4;
            _dashSeq.Add(FrameForDir(d));
        }

        bool flip = Mathf.Abs(_actionDir.x) < 0.01f ? _spriteRenderer.flipX : _actionDir.x < 0;
        _dashSeq.Add(new TrailFrame(_runSideSprite, flip));
        _dashSeq.Add(new TrailFrame(_dash0Sprite, flip));
        _dashSeq.Add(new TrailFrame(_dash1Sprite, flip));
    }

    public void PlayAnim(string animName, bool restart = false) {
        if (restart) {
            _currentAnim = animName;
            _animator.Play(animName, 0, 0f);
            return;
        }

        if (_currentAnim == animName) return;
        _currentAnim = animName;
        _animator.Play(animName);
    }

    public void SetVelocity(Vector2 velocity) {
        _velocity = velocity;
    }

    public void SetFlipX(bool flip) => _spriteRenderer.flipX = flip;

    public HitResult ReceiveHit(GameObject attacker) {
        Vector2 from = attacker != null ? (Vector2)attacker.transform.position : (Vector2)transform.position;
        return ReceiveHit(attacker, from);
    }

    public HitResult ReceiveHit(GameObject attacker, Vector2 hitOrigin, float damage = 10f, bool shiftOnly = false) {
        if (IsInvincible) return HitResult.Ignored;
        Vector2 from = hitOrigin;
        HitResult result;

        if (shiftOnly && _currentState != PlayerState.ShiftRelease) {
            result = HitResult.Full;
        }
        else if (_currentState == PlayerState.Parry) {
            result = _combat.ResolveParryHit(from);
        }
        else if (_currentState == PlayerState.ShiftParry) {

            result = _combat.ResolveParryHit(from);

            if (result != HitResult.Full) _currentState = PlayerState.Parry;
        }
        else if (_currentState == PlayerState.ShiftRelease) {
            result = _combat.ResolveShiftParryHit(from);
        }
        else if ((_currentState == PlayerState.Idle || _currentState == PlayerState.Run) && _combat.InEarlyReleaseGrace) {

            result = _combat.ResolveParryHit(from, true);
            if (result != HitResult.Full) {
                _velocity = Vector2.zero;
                _currentState = PlayerState.Parry;
            }
        }
        else {
            result = HitResult.Full;
        }

        if (_health != null) _health.ApplyHit(result, damage);
        PlayHitFeedback(result, from);
        return result;
    }

    void PlayHitFeedback(HitResult result, Vector2 from) {
        Vector3 chest = transform.position + (Vector3)_chestOffset;
        Vector2 toAttacker = from - (Vector2)chest;
        Vector2 dir = toAttacker.sqrMagnitude > 0.0001f ? toAttacker.normalized : FacingVector();
        Vector3 contact = chest + (Vector3)(dir * _sparkDistance);

        switch (result) {
            case HitResult.Full:
                _flinchDir = -dir;
                Sfx.Play("PlayerHurt");
                GameFeel.HitStop(_flinchHitStop);
                GameFeel.Shake(_flinchShake, 0.25f);
                _flash.Pulse(0.9f, 0.2f, _flinchFlashColor);
                ChangeState(PlayerState.Flinch);
                break;
            case HitResult.Imperfect:
                GameFeel.Spark(contact, dir, _imperfectSparkColor, _imperfectSparkScale, _imperfectSparkCount);
                GameFeel.Ring(contact, _imperfectSparkColor, _parryRingRadius * _imperfectRingScale, _parryRingTime, _parryRingWidth);
                GameFeel.Shake(_innerShake, 0.15f);
                Sfx.Play("ParryImperfect");
                _flash.Blink(_innerBlinkColor, _innerBlinks, _innerBlinkInterval);
                break;
            case HitResult.Perfect:
                GameFeel.Spark(contact, dir, _perfectSparkColor, _perfectSparkScale, _perfectSparkCount);
                GameFeel.Ring(contact, _perfectSparkColor, _parryRingRadius, _parryRingTime, _parryRingWidth);
                GameFeel.HitStop(_perfectHitStop);
                Sfx.Play("ParryPerfect");
                GameFeel.Shake(_perfectShake, 0.12f);
                _flash.Pulse(0.6f, 0.12f);
                break;
            case HitResult.Freeze:
                GameFeel.Spark(contact, dir, _freezeSparkColor, _perfectSparkScale * 1.2f, _freezeSparkCount);
                Sfx.Play("ShiftFreeze");
                break;
        }
    }
}
