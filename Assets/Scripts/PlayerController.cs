using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour {
    [Header("InputAction")]
    [SerializeField] InputActionReference _move;
    [SerializeField] InputActionReference _dive;

    [Header("Sprite")]
    [SerializeField] Animator _animator;
    [SerializeField] SpriteRenderer _spriteRenderer;

    [Header("Move Config")]
    [SerializeField] float _moveSpeed = 1.5f;

    [Header("Dive Config")]
    [SerializeField] float _diveDistance = 2f;
    [SerializeField] float _diveBufferTime = .2f;
    [SerializeField] float _diveCoolDown = .15f;
    [SerializeField] float _iFrameTime = .4f;
    [SerializeField] AnimationClip _diveClip;
    float _lastDivePressTime = -999f;
    float _diveReadyTime = -999f;
    Vector2 _diveDir;

    float _stateTimer;

    enum PlayerState {
        Idle,
        Run,
        Dive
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
    bool DiveBuffered => Time.time - _lastDivePressTime <= _diveBufferTime;
    bool CanDive => Time.time >= _diveReadyTime;
    bool IsInvincible => _currentState == PlayerState.Dive && _stateTimer > _diveClip.length - _iFrameTime;

    void Awake() {
        _rb = GetComponent<Rigidbody2D>();
    }

    void OnEnable() {
        _move.action.Enable();
        _dive.action.Enable();
    }

    void OnDisable() {
        _move.action.Disable();
        _dive.action.Disable();
    }

    void Start() {
        ChangeState(PlayerState.Idle);
    }

    void Update() {
        bool divePressed = _dive.action.WasPressedThisFrame();
        _moveInput = _move.action.ReadValue<Vector2>();

        if (divePressed) _lastDivePressTime = Time.time;

        _spriteRenderer.color = IsInvincible ? new Color(1, 1, 1, 0.5f) : Color.white;

        switch (_currentState) {
            case PlayerState.Idle: UpdateIdle(); break;
            case PlayerState.Run: UpdateRun(); break;
            case PlayerState.Dive: UpdateDive(); break;
        }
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
                ChooseDiveDir();

                _lastDivePressTime = -999f;

                float diveSpeed = _diveDistance / _diveClip.length;

                _velocity = _diveDir * diveSpeed;
                _stateTimer = _diveClip.length;
                string diveFacing = _currentFacing == PlayerFacing.Side ? "Down" : _currentFacing.ToString();
                // Debug.Log(_diveClip.length);
                PlayAnim("Dive_" + diveFacing, true);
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
        }
    }

    void ChooseDiveDir() {
        if (HasMoveInput) {
            _diveDir = _moveInput.normalized;
        }
        else {
            switch (_currentFacing) {
                case PlayerFacing.Up:
                    _diveDir = new(0, 1);
                    break;

                case PlayerFacing.Down:
                    _diveDir = new(0, -1);
                    break;

                case PlayerFacing.Side:
                    _diveDir = _spriteRenderer.flipX ? new(-1, 0) : new(1, 0);
                    break;
            }
        }
    }


    void UpdateIdle() {
        if (HasMoveInput) {
            ChangeState(PlayerState.Run);
            return;
        }

        if (DiveBuffered && CanDive) {
            ChangeState(PlayerState.Dive);
            return;
        }
    }

    void UpdateRun() {
        if (!HasMoveInput) {
            ChangeState(PlayerState.Idle);
            return;
        }

        if (DiveBuffered && CanDive) {
            ChangeState(PlayerState.Dive);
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
