using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour {
    [Header("InputAction")]
    [SerializeField] InputActionReference _move;
    [SerializeField] InputActionReference _dive;
    [SerializeField] InputActionReference _dash;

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
        Dash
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
    bool CanDash => true;
    public bool IsInvincible => _currentState == PlayerState.Dive && _stateTimer > _diveClip.length - _iFrameTime;

    void Awake() {
        _rb = GetComponent<Rigidbody2D>();
    }

    void OnEnable() {
        _move.action.Enable();
        _dive.action.Enable();
        _dash.action.Enable();
    }

    void OnDisable() {
        _move.action.Disable();
        _dive.action.Disable();
        _dash.action.Disable();
    }

    void Start() {
        ChangeState(PlayerState.Idle);
    }

    void Update() {
        ReadInput();

        _spriteRenderer.color = IsInvincible ? new Color(1, 1, 1, 0.5f) : Color.white;

        switch (_currentState) {
            case PlayerState.Idle: UpdateIdle(); break;
            case PlayerState.Run: UpdateRun(); break;
            case PlayerState.Dive: UpdateDive(); break;
            case PlayerState.Dash: UpdateDash(); break;
        }
    }

    void ReadInput() {
        bool divePressed = _dive.action.WasPressedThisFrame();
        bool dashPressed = _dash.action.WasPressedThisFrame();
        _moveInput = _move.action.ReadValue<Vector2>();

        if (divePressed) _lastDivePressTime = Time.time;
        if (dashPressed) _lastDashPressTime = Time.time;
    }

    void FixedUpdate() {
        _rb.linearVelocity = _velocity;
    }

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
                // Debug.Log(_diveClip.length);
                PlayAnim("Dive_" + diveFacing, true);
                break;
            case PlayerState.Dash:
                ChooseActionDir();
                BuildDashTrail();
                UpdateFacing();

                _lastDashPressTime = -999f;

                float dashSpeed = _dashDistance / _dashTime;

                _velocity = _actionDir * dashSpeed;
                _stateTimer = _dashTime;

                _animator.enabled = false;
                _currentAnim = null;
                _spriteRenderer.sprite = _dashSeq[0].Sprite;
                _spriteRenderer.flipX = _dashSeq[0].FlipX;
                _afterImages.Begin(_dashTime);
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
        }
    }

    void ChooseActionDir() {
        _actionDir = HasMoveInput ? _moveInput.normalized : FacingVector();
    }

    Vector2 FacingVector() => _currentFacing switch {
        PlayerFacing.Up => new(0, 1),
        PlayerFacing.Down => new(0, -1),
        _ => _spriteRenderer.flipX ? new(-1, 0) : new(1, 0)
    };

    void UpdateIdle() {
        if (TryStartDive()) return;
        if (TryStartDash()) return;

        if (HasMoveInput) {
            ChangeState(PlayerState.Run);
            return;
        }
    }

    void UpdateRun() {
        if (TryStartDive()) return;
        if (TryStartDash()) return;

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

    void UpdateFacing() {
        if (!HasMoveInput) return;

        if (Mathf.Abs(_moveInput.x) >= Mathf.Abs(_moveInput.y)) {
            _currentFacing = PlayerFacing.Side;
            _spriteRenderer.flipX = _moveInput.x < 0;
        }
        else {
            _currentFacing = _moveInput.y < 0 ? PlayerFacing.Down : PlayerFacing.Up;
        }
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

    void PlayAnim(string animName, bool restart = false) {
        if (restart) {
            _currentAnim = animName;
            _animator.Play(animName, 0, 0f);
            return;
        }

        if (_currentAnim == animName) return;
        _currentAnim = animName;
        _animator.Play(animName);
    }
}
