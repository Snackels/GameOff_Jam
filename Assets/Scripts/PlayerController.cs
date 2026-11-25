using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour {
    [Header("InputAction")]
    [SerializeField] InputActionReference _move;

    [Header("Sprite")]
    [SerializeField] Animator _animator;
    [SerializeField] SpriteRenderer _spriteRenderer;

    [Header("Move Config")]
    [SerializeField] float _moveSpeed = 1.5f;

    // [Header("Dive Config")]
    // [SerializeField] float _diveSpeed = 1f;
    // [SerializeField] float _diveTime

    enum PlayerState {
        Idle,
        Run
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

    void Awake() {
        _rb = GetComponent<Rigidbody2D>();
    }

    void OnEnable() {
        _move.action.Enable();
    }

    void OnDisable() {
        _move.action.Disable();
    }

    void Start() {
        ChangeState(PlayerState.Idle);
    }

    void Update() {
        _moveInput = _move.action.ReadValue<Vector2>();

        switch (_currentState) {
            case PlayerState.Idle: UpdateIdle(); break;
            case PlayerState.Run: UpdateRun(); break;
        }
    }

    void FixedUpdate() {
        _rb.linearVelocity = _velocity;
    }

    void ChangeState(PlayerState next) {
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
        }
    }

    void UpdateIdle() {
        if (HasMoveInput) {
            ChangeState(PlayerState.Run);
        }
    }

    void UpdateRun() {
        if (!HasMoveInput) {
            ChangeState(PlayerState.Idle);
            return;
        }

        UpdateFacing();
        _velocity = _moveSpeed * _moveInput;
        PlayAnim("Run_" + _currentFacing);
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
