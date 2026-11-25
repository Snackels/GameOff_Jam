using UnityEngine;
using UnityEngine.InputSystem;

[System.Serializable]
public class AttackStep {
    public AnimationClip clip;
    public float lungeDistance = 0.3f;
    public float lungeTime = 0.2f;
    public float recovery = 0.28f;
    public float commitTime = 0.1f;
}

public class PlayerCombat : MonoBehaviour {
    [SerializeField] PlayerController _player;
    [SerializeField] InputActionReference _mousePos;
    [SerializeField] AttackStep[] _steps;
    Camera _mainCamera;

    // Attack
    float _hitTimer;
    bool _queued;
    float _chainUntil;
    float _readyTime;
    int _comboIndex = 0;

    [Header("Parry Config")]
    [SerializeField] float _perfectParryWindow = .12f;
    [SerializeField] float _parryCooldown = 0.3f;
    [SerializeField] float _successPoseTime = 0.15f;
    float _parryTimer;
    bool _parryConsumed;
    float _cooldownEnd;
    string _parryDir;
    float _successEnd;

    [Header("Parry Direction")]
    [Tooltip("Half-angle of the guard cone. 90 = whole front half blocks.")]
    [SerializeField] float _guardAngle = 90f;
    Vector2 _parryAim;

    [Header("Parry Knockback")]
    [SerializeField] float _perfectKnockback = 0.12f;
    [SerializeField] float _imperfectKnockback = 0.3f;
    [SerializeField] float _knockbackTime = 0.1f;
    Vector2 _knockDir;
    float _knockDistance;
    float _knockTimer;


    public bool CanAttack => Time.time >= _readyTime;
    public bool CanAutoParry => Time.time >= _cooldownEnd;

    void OnEnable() {
        _mousePos.action.Enable();
    }

    void OnDisable() {
        _mousePos.action.Disable();
    }

    void Awake() {
        _mainCamera = Camera.main;
    }

    Vector3 GetMousePosition() {
        Vector2 screenPos = _mousePos.action.ReadValue<Vector2>();

        Vector3 worldPos = _mainCamera.ScreenToWorldPoint(screenPos);
        worldPos.z = 0f;

        return worldPos;
    }

    Vector2 AimAndFace(string animPrefix, string suffix, bool restart) {
        Vector2 aim = (GetMousePosition() - transform.position).normalized;
        _player.FaceDirection(aim);
        _player.SetFlipX(aim.x < 0);
        string dir = aim.y > 0 ? "Up" : "Down";
        _player.PlayAnim(animPrefix + dir + suffix, restart);
        return aim;
    }

    #region Attack
    public void BeginAttack() {
        if (Time.time > _chainUntil) _comboIndex = 0;
        StartHit();
    }

    void StartHit() {
        AttackStep step = _steps[_comboIndex];
        Vector2 aim = AimAndFace("Combo_", "_" + (_comboIndex + 1), true);

        _player.SetVelocity(aim * step.lungeDistance / step.lungeTime);
        _player.ConsumeAttack();
        _hitTimer = 0;
        _queued = false;
        _comboIndex++;
    }

    public bool TickAttack() {
        _hitTimer += Time.deltaTime;
        AttackStep step = _steps[_comboIndex - 1];

        if (_player.AttackBuffered) {
            _queued = true;
            _player.ConsumeAttack();
        }

        if (_hitTimer >= step.lungeTime) {
            _player.SetVelocity(Vector2.zero);
        }

        if (_hitTimer >= step.clip.length && _queued && _comboIndex < _steps.Length) {
            StartHit();
            return false;
        }

        if (_hitTimer >= step.clip.length + step.commitTime) {
            if (_comboIndex < _steps.Length) {
                _chainUntil = Time.time + step.recovery;
            }
            else {
                _chainUntil = 0;
                _readyTime = Time.time + step.recovery;
            }
            return true;
        }
        return false;
    }

    public void CancelCombo() {
        _chainUntil = 0;
    }

    #endregion
    #region Parry

    void EnterStance() {
        Vector2 aim = AimAndFace("Parry_", "_Guard", true);
        _parryAim = aim;
        _parryDir = aim.y > 0 ? "Up" : "Down";
        _parryTimer = 0;
        _parryConsumed = false;
        _knockTimer = 0;
        _player.SetVelocity(Vector2.zero);
    }

    public void BeginParry() => EnterStance();

    public bool TickParry() {
        _parryTimer += Time.deltaTime;

        if (_parryConsumed) {
            TickKnockback();
            if (_player.ParryPressedThisFrame) { EnterStance(); return false; }
            return Time.time >= _successEnd;
        }

        return !_player.ParryHeld;
    }

    void TickKnockback() {
        if (_knockTimer >= _knockbackTime) {
            _player.SetVelocity(Vector2.zero);
            return;
        }
        _knockTimer += Time.deltaTime;
        float t = Mathf.Clamp01(_knockTimer / _knockbackTime);
        float speed = 2f * _knockDistance / _knockbackTime * (1f - t);
        _player.SetVelocity(_knockDir * speed);
    }

    public HitResult ResolveParryHit(Vector2 attackerPos) {
        if (_parryConsumed) return HitResult.Full;

        Vector2 toAttacker = attackerPos - (Vector2)transform.position;
        if (toAttacker.sqrMagnitude > 0.0001f && Vector2.Angle(_parryAim, toAttacker) > _guardAngle) {
            return HitResult.Full;
        }

        HitResult r = _parryTimer <= _perfectParryWindow ? HitResult.Perfect : HitResult.Imperfect;
        _parryConsumed = true;
        _knockDir = toAttacker.sqrMagnitude > 0.0001f ? -toAttacker.normalized : -_parryAim;
        _knockDistance = r == HitResult.Perfect ? _perfectKnockback : _imperfectKnockback;
        _knockTimer = 0;
        _cooldownEnd = Time.time + _parryCooldown;
        _successEnd = Time.time + _successPoseTime;
        string variant = Random.value < 0.5f ? "A" : "B";
        string anim = "Parry_" + _parryDir + "_" + variant;
        _player.PlayAnim(anim, true);
        return r;
    }

    #endregion
}

