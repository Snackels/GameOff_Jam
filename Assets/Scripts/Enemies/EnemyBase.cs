using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Health), typeof(Rigidbody2D))]
public abstract class EnemyBase : MonoBehaviour {
    [SerializeField] protected SpriteRenderer _body;

    [Header("Getting hit")]
    [SerializeField] float _hitKnockback = 2.5f;
    [SerializeField] float _knockbackDecay = 12f;
    [SerializeField] Color _hitFlashColor = Color.white;

    [Header("Shift parry freeze")]
    [SerializeField] protected float _freezeDuration = 1.5f;
    [SerializeField] Color _frozenTint = new Color(0.55f, 0.9f, 1f);

    [Header("Stagger")]
    [Tooltip("After a Shift-parry freeze wears off, it stays staggered (can't act) this long.")]
    [SerializeField] float _staggerAfterFreeze = 0.6f;
    [Tooltip("How much the body shakes while staggered.")]
    [SerializeField] float _staggerShake = 0.05f;

    [Header("Death")]
    [SerializeField] Color _deathSparkColor = new Color(1f, 0.9f, 0.7f);
    [SerializeField] int _deathSparks = 16;
    [Tooltip("Skull puff (Resources/FX_Death_Particle) shown where it dies.")]
    [SerializeField] Color _deathPuffColor = Color.white;
    [SerializeField] float _deathPuffHeight = 0.4f;
    [Tooltip("Short slow motion on a kill: time scale and how long (real seconds).")]
    [SerializeField] float _deathSlowMoScale = 0.3f;
    [SerializeField] float _deathSlowMoTime = 0.25f;

    [Header("Crowd: personal space")]
    [Tooltip("Other enemies closer than this get gently pushed apart, so they don't clump or stack.")]
    [SerializeField] float _personalSpace = 1.1f;
    [Tooltip("How hard that push is.")]
    [SerializeField] float _separationStrength = 1.5f;

    [Header("Crowd: clear path")]
    [Tooltip("Half-width of the lane between the attacking enemy and you. Waiting enemies standing in it step out of the way.")]
    [SerializeField] float _laneWidth = 0.9f;
    [Tooltip("How hard waiting enemies step out of the attacker's lane.")]
    [SerializeField] float _makeWayStrength = 2f;
    [Tooltip("How far ahead it looks for something in its way when walking (it steers around it).")]
    [SerializeField] float _lookAhead = 1.5f;
    [Tooltip("What counts as 'in the way': other enemies, and later walls/props. Triggers (bullets, slash) never block.")]
    [SerializeField] LayerMask _pathBlockers = ~0;

    [Header("Debug")]
    [Tooltip("Read only: the state the AI is in right now (also drawn above the enemy in the Scene view).")]
    [SerializeField] string _currentState;

    protected Health _health;
    protected Rigidbody2D _rb;
    protected Transform _player;
    protected PlayerController _pc;
    protected HStateMachine Fsm;
    SpriteFlash _flash;
    Collider2D _col;
    float _castRadius = -1f;
    int _detourSide;
    Color _baseColor;
    float _frozenUntil;
    float _staggerUntil;
    bool _wasFrozen;
    Vector3 _bodyBasePos;
    Vector2 _knock;
    Vector2 _move;

    static readonly List<EnemyBase> All = new List<EnemyBase>();
    static readonly RaycastHit2D[] _castHits = new RaycastHit2D[12];
    static readonly float[] _detourAngles = { 30f, 60f, 90f };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();

    public bool IsFrozen => Time.time < _frozenUntil;
    public bool IsStaggered => Time.time < _staggerUntil;
    protected bool IsDead => _health.IsDead;
    public bool Dead => _health == null || _health.IsDead;
    public bool InCombat => !Dead && Fsm != null && Fsm.Leaf != null && !Fsm.PathName.StartsWith("Idle");
    protected Vector2 Pos => transform.position;
    protected float Size => Mathf.Abs(transform.lossyScale.x);
    protected Vector2 ToPlayer => _player != null ? (Vector2)_player.position - Pos : Vector2.zero;
    protected SpriteFlash Flash => _flash;
    protected TelegraphFx Tele { get; private set; }
    protected EnemySprite Look { get; private set; }

    protected void LookHold(string clip, int frame, Vector2 face) {
        if (Look == null) return;
        Look.Face(face);
        Look.Hold(clip, frame);
    }

    protected void LookPlay(string clip, int frame, Vector2 face) {
        if (Look == null) return;
        Look.Face(face);
        Look.Play(clip, frame);
    }

    protected void LookRelease() { if (Look != null) Look.Release(); }

    protected virtual void Awake() {
        _health = GetComponent<Health>();
        _rb = GetComponent<Rigidbody2D>();
        _rb.gravityScale = 0f;
        _rb.freezeRotation = true;
        _col = GetComponent<Collider2D>();
        Tele = GetComponent<TelegraphFx>();
        Look = GetComponentInChildren<EnemySprite>();
        if (_body == null) _body = GetComponentInChildren<SpriteRenderer>();
        _flash = _body != null ? _body.GetComponent<SpriteFlash>() : null;
        if (_body != null) _baseColor = _body.color;
        if (_body != null) _bodyBasePos = _body.transform.localPosition;
        _pc = FindFirstObjectByType<PlayerController>();
        if (_pc != null) _player = _pc.transform;
        _health.Damaged += OnDamaged;
        _health.Died += OnDied;
    }

    void Update() {
        if (IsDead) return;
        _knock = Vector2.MoveTowards(_knock, Vector2.zero, _knockbackDecay * Time.deltaTime);
        if (IsFrozen) {
            _move = Vector2.zero;
            _wasFrozen = true;
            if (_body != null) _body.color = _frozenTint;
            return;
        }
        if (_body != null) _body.color = _baseColor;
        if (_wasFrozen) {
            _wasFrozen = false;
            Stagger(_staggerAfterFreeze);
        }
        if (IsStaggered) {
            _move = Vector2.zero;
            if (_body != null) _body.transform.localPosition = _bodyBasePos + new Vector3(Mathf.Sin(Time.time * 70f) * _staggerShake, 0f, 0f);
            return;
        }
        if (_body != null) _body.transform.localPosition = _bodyBasePos;
        Tick();
        if (Fsm != null) _currentState = Fsm.PathName;
    }

#if UNITY_EDITOR
    void OnDrawGizmos() {
        if (Application.isPlaying && !string.IsNullOrEmpty(_currentState))
            UnityEditor.Handles.Label(transform.position + Vector3.up * 0.8f, _currentState);
    }
#endif

    void FixedUpdate() {
        _rb.linearVelocity = IsDead ? Vector2.zero : _move + _knock;
    }

    public abstract AttackKind Kind { get; }

    protected bool AskForTurn() => CombatDirector.RequestTurn(this);
    protected void EndTurn() => CombatDirector.EndTurn(this);

    public virtual void CancelTurnIfNotStarted() { }

    protected virtual void OnEnable() { if (!All.Contains(this)) All.Add(this); }

    protected virtual void OnDisable() {
        All.Remove(this);
        EndTurn();
    }

    float CastRadius {
        get {
            if (_castRadius < 0f && _col != null && _col.bounds.size != Vector3.zero)
                _castRadius = Mathf.Min(_col.bounds.extents.x, _col.bounds.extents.y) * 0.9f;
            return _castRadius > 0f ? _castRadius : 0.3f;
        }
    }

    public bool HasClearPath(Vector2 target, bool targetIsPlayer, out Collider2D blocker, float maxDistance = Mathf.Infinity) {
        blocker = null;
        Vector2 d = target - Pos;
        float dist = Mathf.Min(d.magnitude, maxDistance);
        if (dist < 0.01f) return true;
        Vector2 dir = d.normalized;

        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(_pathBlockers);
        int n = Physics2D.CircleCast(Pos, CastRadius, dir, filter, _castHits, dist);
        float best = float.MaxValue;
        for (int i = 0; i < n; i++) {
            Collider2D c = _castHits[i].collider;
            if (c == null || c.attachedRigidbody == _rb) continue;
            if (targetIsPlayer && c.GetComponentInParent<PlayerController>() != null) continue;
            if (Vector2.Dot((Vector2)c.bounds.center - Pos, dir) <= 0f) continue;
            if (_castHits[i].distance < best) { best = _castHits[i].distance; blocker = c; }
        }
        return blocker == null;
    }

    public bool HasClearPathToPlayer() => _player == null || HasClearPath(_player.position, true, out _);

    protected Vector2 PathDirection(Vector2 target, bool targetIsPlayer) {
        Vector2 to = target - Pos;
        if (to.sqrMagnitude < 0.0001f) return Vector2.zero;
        Vector2 dir = to.normalized;
        float look = Mathf.Min(to.magnitude, _lookAhead);

        if (HasClearPath(target, targetIsPlayer, out Collider2D blocker, look)) { _detourSide = 0; return dir; }

        if (_detourSide == 0) {
            Vector2 toB = (Vector2)blocker.bounds.center - Pos;
            _detourSide = (dir.x * toB.y - dir.y * toB.x) > 0f ? -1 : 1;
        }
        for (int pass = 0; pass < 2; pass++) {
            int side = pass == 0 ? _detourSide : -_detourSide;
            foreach (float a in _detourAngles) {
                Vector2 d = Quaternion.Euler(0f, 0f, a * side) * dir;
                if (HasClearPath(Pos + d * look, targetIsPlayer, out _, look)) {
                    _detourSide = side;
                    return d;
                }
            }
        }
        return dir;
    }

    protected Vector2 Separation() {
        Vector2 push = Vector2.zero;
        foreach (var o in All) {
            if (o == this || o.IsDead) continue;
            Vector2 d = Pos - o.Pos;
            float dist = d.magnitude;
            if (dist >= (_personalSpace * Size)) continue;
            if (dist < 0.001f) d = Random.insideUnitCircle;
            push += d.normalized * (1f - dist / (_personalSpace * Size));
        }
        return push * _separationStrength;
    }

    protected Vector2 MakeWay() {
        if (_player == null) return Vector2.zero;
        Vector2 b = _player.position;
        Vector2 push = Vector2.zero;
        foreach (var o in All) {
            if (o == this || !CombatDirector.IsAttacking(o)) continue;
            Vector2 a = o.Pos;
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 0.0001f) continue;
            float t = Mathf.Clamp01(Vector2.Dot(Pos - a, ab) / len2);
            Vector2 away = Pos - (a + ab * t);
            float dist = away.magnitude;
            if (dist >= (_laneWidth * Size)) continue;
            if (dist < 0.001f) away = Vector2.Perpendicular(ab);
            push += away.normalized * (1f - dist / (_laneWidth * Size));
        }
        return push * _makeWayStrength;
    }

    protected Vector2 SidestepForClearShot(float speed) {
        if (_player == null || HasClearPath(_player.position, true, out Collider2D blocker)) return Vector2.zero;
        Vector2 dir = ToPlayer.normalized;
        Vector2 left = Vector2.Perpendicular(dir);
        float side = Vector2.Dot((Vector2)blocker.bounds.center - Pos, left) > 0f ? -1f : 1f;
        return left * side * speed;
    }

    protected abstract void Tick();
    protected abstract void OnInterrupted();

    protected void Move(Vector2 velocity) => _move = velocity;

    public void Stagger(float duration) {
        if (IsDead || duration <= 0f) return;
        _staggerUntil = Mathf.Max(_staggerUntil, Time.time + duration);
        if (Tele != null) Tele.Hide();
        if (_flash != null) _flash.Pulse(0.8f, 0.12f);
        OnInterrupted();
        LookRelease();
        EndTurn();
    }

    public void Freeze() {
        _frozenUntil = Time.time + _freezeDuration;
        if (Tele != null) Tele.Hide();
        OnInterrupted();
        LookRelease();
        EndTurn();
    }

    protected HitResult StrikePlayer(Vector2 from, float damage, bool shiftOnly = false) {
        if (_pc == null) return HitResult.Ignored;
        HitResult r = _pc.ReceiveHit(gameObject, from, damage, shiftOnly);
        if (r == HitResult.Freeze) Freeze();
        return r;
    }

    void OnDamaged(float amount) {
        if (_flash != null) _flash.Pulse(1f, 0.12f, _hitFlashColor);
        Vector2 away = -ToPlayer;
        if (away.sqrMagnitude > 0.0001f) _knock = away.normalized * _hitKnockback;
    }

    void OnDied() {
        if (Tele != null) Tele.Hide();
        OnInterrupted();
        LookRelease();
        EndTurn();
        GameFeel.Spark(transform.position, Vector2.up, _deathSparkColor, 1.3f, _deathSparks);
        GameFeel.Spark(transform.position, Vector2.down, _deathSparkColor, 1.3f, _deathSparks / 2);
        if (_flash != null) _flash.Pulse(1f, 0.1f);
        if (!KeepCorpse) DeathPuff.Spawn(transform.position + Vector3.up * _deathPuffHeight, _deathPuffColor);
        GameFeel.SlowMo(_deathSlowMoScale, _deathSlowMoTime);
        GameFeel.HitStop(0.06f);
        GameFeel.Shake(0.1f, 0.2f);
        foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
        if (KeepCorpse) { OnCorpse(); return; }
        Destroy(gameObject, 0.05f);
    }

    protected virtual bool KeepCorpse => false;
    protected virtual void OnCorpse() { }
}
