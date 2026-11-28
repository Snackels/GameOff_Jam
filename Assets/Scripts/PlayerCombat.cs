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
    [SerializeField] SlashVfx _slash;
    Camera _mainCamera;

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

    [Tooltip("Released a tad too early? A hit within this time after letting go still counts as Imperfect.")]
    [SerializeField] float _earlyReleaseGrace = 0.1f;
    float _earlyReleaseEnd;
    public bool InEarlyReleaseGrace => Time.time < _earlyReleaseEnd;

    [Header("Parry Direction")]
    [Tooltip("Guard covers the quadrant you face (up/down/left/right). 45 = exactly that quadrant; a bit more forgives hits on the diagonal edge.")]
    [SerializeField] float _guardHalfAngle = 50f;
    Vector2 _parryAim;

    [Header("Parry Knockback")]
    [SerializeField] float _perfectKnockback = 0.12f;
    [SerializeField] float _imperfectKnockback = 0.3f;
    [SerializeField] float _knockbackTime = 0.1f;
    Vector2 _knockDir;
    float _knockDistance;
    float _knockTimer;

    [Header("Shift Parry")]
    [SerializeField] float _chargeTime = .75f;
    [SerializeField] float _stanceCountDown = .75f;
    [SerializeField] float _shiftParryWindow = .4f;
    [SerializeField] float _succesShiftPoseTime = .15f;
    float _shiftParryReadyTime;
    float _shiftParryExhaustTime;
    float _shiftWindowEnd;
    bool _shiftHit;
    [SerializeField] float _shiftKnockback = 0.15f;
    string _shiftVariant;

    [Header("Shift Parry Look")]
    [Tooltip("Part of the stance (0-1 of exhaust time) used to fade up to the steady glow.")]
    [SerializeField] float _fadeInPortion = 0.2f;
    [Tooltip("Steady soft white while the stance is safe.")]
    [SerializeField] float _steadyFlash = 0.35f;
    [Tooltip("From here (0-1) the stance starts blinking = warning that exhaust is near.")]
    [SerializeField] float _blinkStartPortion = 0.6f;
    [Tooltip("How white a blink 'on' is.")]
    [SerializeField] float _flashMax = 0.85f;
    [SerializeField] float _blinkSlowRate = 5f;
    [SerializeField] float _blinkFastRate = 18f;
    float _blinkPhase;

    [Header("Shift Ready Impact (charge reached)")]
    [SerializeField] float _readyHitStop = 0.06f;
    [SerializeField] float _readyShake = 0.04f;
    [SerializeField] Color _readyRingColor = new Color(0.75f, 0.95f, 1f, 0.9f);
    [SerializeField] float _readyRingRadius = 0.45f;

    [Header("Shift Freeze Impact (counter landed)")]
    [SerializeField] float _freezeHitStop = 0.12f;
    [SerializeField] float _freezeImpactFrame = 0.05f;
    [SerializeField] float _freezeShake = 0.12f;
    [SerializeField] Color _freezeRingColor = Color.white;
    [SerializeField] float _freezeRingRadius = 1.125f;

    [SerializeField] Vector2 _bodyCenter = new Vector2(0f, 0.35f);
    SpriteFlash _flashFx;

    public bool CanAttack => Time.time >= _readyTime;
    public Vector2 GuardDir => _parryAim;
    public float GuardHalfAngle => _guardHalfAngle;
    public bool CanAutoParry => Time.time >= _cooldownEnd;
    public bool CanShiftParry => !_parryConsumed && Time.time >= _shiftParryReadyTime;
    public bool InShiftWindow => Time.time < _shiftWindowEnd;
    public string GuardPose => _parryDir;
    float _shiftProgress;

    public float ShiftFlashAmount {
        get {
            if (_shiftProgress < _fadeInPortion) {
                float f = _shiftProgress / _fadeInPortion;
                return f * f * _steadyFlash;
            }
            if (_shiftProgress < _blinkStartPortion) return _steadyFlash;

            return Mathf.Repeat(_blinkPhase, 1f) < 0.5f ? _flashMax : _steadyFlash * 0.3f;
        }
    }

    void OnEnable() {
        _mousePos.action.Enable();
    }

    void OnDisable() {
        _mousePos.action.Disable();
    }

    void Awake() {
        _mainCamera = Camera.main;

        Transform root = _player != null ? _player.transform : transform;
        if (root.GetComponentInChildren<GuardIndicator>(true) == null) {
            var go = new GameObject("GuardIndicator (auto)");
            go.transform.SetParent(root, false);
            go.AddComponent<GuardIndicator>();
        }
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
        if (_slash != null) _slash.Play(aim, _comboIndex);
        Sfx.Play("Slash");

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
        if (_slash != null) _slash.Cancel();
    }

    #endregion
    #region Parry

    static Vector2 SnapToQuadrant(Vector2 v) {
        float x = v.x < 0 ? -1f : 1f;
        float y = v.y > 0 ? 1f : -1f;
        return new Vector2(x, y).normalized;
    }

    void EnterStance() {
        Vector2 aim = AimAndFace("Parry_", "_Guard", true);
        _parryAim = aim;
        _parryDir = aim.y > 0 ? "Up" : "Down";
        _parryTimer = 0;
        _parryConsumed = false;
        _knockTimer = 0;
        _player.SetVelocity(Vector2.zero);
        _cooldownEnd = 0;
        _earlyReleaseEnd = 0;

        _shiftParryReadyTime = Time.time + _chargeTime;
    }

    public void BeginParry() => EnterStance();

    void TrackGuardAim() {
        Vector2 aim = AimAndFace("Parry_", "_Guard", false);
        if (aim.sqrMagnitude > 0.0001f) _parryAim = aim;
        _parryDir = aim.y > 0 ? "Up" : "Down";
    }

    public bool TickParry() {
        _parryTimer += Time.deltaTime;

        if (_parryConsumed) {
            TickKnockback();
            if (_player.ParryPressedThisFrame) { EnterStance(); return false; }
            return Time.time >= _successEnd;
        }

        TrackGuardAim();
        if (!_player.ParryHeld) {
            _earlyReleaseEnd = Time.time + _earlyReleaseGrace;
            return true;
        }
        return false;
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

    public HitResult ResolveParryHit(Vector2 attackerPos, bool forceImperfect = false) {
        if (_parryConsumed) return HitResult.Full;

        Vector2 toAttacker = attackerPos - (Vector2)transform.position;
        if (toAttacker.sqrMagnitude > 0.0001f && Vector2.Angle(_parryAim, toAttacker) > _guardHalfAngle) {
            return HitResult.Full;
        }

        HitResult r = (!forceImperfect && _parryTimer <= _perfectParryWindow) ? HitResult.Perfect : HitResult.Imperfect;
        _parryConsumed = true;
        _earlyReleaseEnd = 0;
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

    public void BeginShiftParry() {
        _shiftParryExhaustTime = _stanceCountDown;
        _blinkPhase = 0;
        _shiftProgress = 0;

        Vector3 c = transform.position + (Vector3)_bodyCenter;
        GameFeel.HitStop(_readyHitStop);
        GameFeel.Shake(_readyShake, 0.1f);
        Sfx.Play("ShiftReady");
        GameFeel.Ring(c, _readyRingColor, _readyRingRadius, 0.25f, 0.06f);
        if (Flash != null) Flash.Pulse(1f, 0.15f);
    }

    SpriteFlash Flash {
        get {
            if (_flashFx == null) _flashFx = GetComponentInChildren<SpriteFlash>();
            return _flashFx;
        }
    }

    public bool TickShiftParry() {
        _shiftParryExhaustTime -= Time.deltaTime;
        TrackGuardAim();

        float t = 1f - Mathf.Clamp01(_shiftParryExhaustTime / _stanceCountDown);
        _shiftProgress = t;
        if (t >= _blinkStartPortion) {
            float bt = Mathf.InverseLerp(_blinkStartPortion, 1f, t);
            _blinkPhase += Mathf.Lerp(_blinkSlowRate, _blinkFastRate, bt * bt) * Time.deltaTime;
        }

        if (_shiftParryExhaustTime <= 0) {

            _cooldownEnd = Mathf.Infinity;
            return true;
        }

        if (!_player.ParryHeld) {

            _shiftWindowEnd = Time.time + _shiftParryWindow;
            return true;
        }
        return false;
    }

    public void BeginShiftRelease() {
        _shiftHit = false;

        _shiftVariant = Random.value < 0.5f ? "A" : "B";
        _player.PlayAnim("Parry_" + _parryDir + "_" + _shiftVariant, true);
    }

    public bool TickShiftRelease() {
        if (_shiftHit) {
            TickKnockback();
            return Time.time >= _successEnd;
        }
        if (!InShiftWindow) {
            _earlyReleaseEnd = Time.time + _earlyReleaseGrace;
            return true;
        }
        return false;
    }

    public HitResult ResolveShiftParryHit(Vector2 attackerPos) {
        if (_shiftHit) return HitResult.Full;

        Vector2 toAttacker = attackerPos - (Vector2)transform.position;
        if (toAttacker.sqrMagnitude > 0.0001f && Vector2.Angle(_parryAim, toAttacker) > _guardHalfAngle) {
            return HitResult.Full;
        }

        _shiftHit = true;
        _shiftWindowEnd = 0;
        _knockDir = toAttacker.sqrMagnitude > 0.0001f ? -toAttacker.normalized : -_parryAim;
        _knockDistance = _shiftKnockback;
        _knockTimer = 0;
        _successEnd = Time.time + _succesShiftPoseTime;

        string other = _shiftVariant == "A" ? "B" : "A";
        _player.PlayAnim("Parry_" + _parryDir + "_" + other, true);

        Vector3 c = transform.position + (Vector3)_bodyCenter;
        Vector3 dir = toAttacker.sqrMagnitude > 0.0001f ? (Vector3)toAttacker.normalized : (Vector3)_parryAim;
        GameFeel.HitStop(_freezeHitStop);
        GameFeel.ImpactFrame(_freezeImpactFrame);
        GameFeel.Shake(_freezeShake, 0.25f);
        GameFeel.Ring(c + dir * 0.4f, _freezeRingColor, _freezeRingRadius, 0.35f, 0.1f);
        if (Flash != null) Flash.Pulse(1f, 0.2f);
        return HitResult.Freeze;
    }

    #endregion
}
