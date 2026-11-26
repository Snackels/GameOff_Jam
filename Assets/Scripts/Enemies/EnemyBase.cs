using UnityEngine;

// Shared by all enemies: health, hit flash, knockback, freeze (from Shift parry), death.
// Each enemy type only writes Tick() (its own behaviour) and OnInterrupted() (cancel its attack).
[RequireComponent(typeof(Health), typeof(Rigidbody2D))]
public abstract class EnemyBase : MonoBehaviour {
    [SerializeField] protected SpriteRenderer _body;

    [Header("Getting hit")]
    [SerializeField] float _hitKnockback = 2.5f;          // speed of the push when slashed
    [SerializeField] float _knockbackDecay = 12f;
    [SerializeField] Color _hitFlashColor = Color.white;

    [Header("Shift parry freeze")]
    [SerializeField] protected float _freezeDuration = 1.5f;
    [SerializeField] Color _frozenTint = new Color(0.55f, 0.9f, 1f);

    [Header("Death")]
    [SerializeField] Color _deathSparkColor = new Color(1f, 0.9f, 0.7f);
    [SerializeField] int _deathSparks = 16;

    protected Health _health;
    protected Rigidbody2D _rb;
    protected Transform _player;
    protected PlayerController _pc;
    SpriteFlash _flash;
    Color _baseColor;
    float _frozenUntil;
    Vector2 _knock;
    Vector2 _move;

    public bool IsFrozen => Time.time < _frozenUntil;
    protected bool IsDead => _health.IsDead;
    protected Vector2 Pos => transform.position;
    protected Vector2 ToPlayer => _player != null ? (Vector2)_player.position - Pos : Vector2.zero;
    protected SpriteFlash Flash => _flash;

    protected virtual void Awake() {
        _health = GetComponent<Health>();
        _rb = GetComponent<Rigidbody2D>();
        _rb.gravityScale = 0f;
        _rb.freezeRotation = true;
        if (_body == null) _body = GetComponentInChildren<SpriteRenderer>();
        _flash = _body != null ? _body.GetComponent<SpriteFlash>() : null;
        if (_body != null) _baseColor = _body.color;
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
            if (_body != null) _body.color = _frozenTint;
            return;
        }
        if (_body != null) _body.color = _baseColor;
        Tick();
    }

    void FixedUpdate() {
        _rb.linearVelocity = IsDead ? Vector2.zero : _move + _knock;
    }

    protected abstract void Tick();
    protected abstract void OnInterrupted();      // cancel whatever attack was going on

    protected void Move(Vector2 velocity) => _move = velocity;

    public void Freeze() {
        _frozenUntil = Time.time + _freezeDuration;
        OnInterrupted();
    }

    // hit the player; a Shift-parry counter freezes this enemy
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
        OnInterrupted();
        GameFeel.Spark(transform.position, Vector2.up, _deathSparkColor, 1.3f, _deathSparks);
        GameFeel.Spark(transform.position, Vector2.down, _deathSparkColor, 1.3f, _deathSparks / 2);
        GameFeel.Ring(transform.position, Color.white, 0.8f, 0.25f, 0.06f);
        GameFeel.HitStop(0.06f);
        GameFeel.Shake(0.1f, 0.2f);
        foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
        Destroy(gameObject, 0.05f);
    }
}
