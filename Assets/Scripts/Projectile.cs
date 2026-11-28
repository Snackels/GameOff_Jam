using UnityEngine;
using UnityEngine.InputSystem;
[RequireComponent(typeof(Collider2D))]
public class Projectile : MonoBehaviour {
    [SerializeField] float _speed = 4f;
    [SerializeField] float _lifetime = 3f;
    [SerializeField] float _damage = 10f;
    [Tooltip("Swipe waves: normal parry can't block it, only dodge or Shift-parry.")]
    [SerializeField] bool _shiftOnly;
    [Tooltip("Turn the sprite to face where it flies (for long shapes like the swipe).")]
    [SerializeField] bool _alignToDirection;
    [Tooltip("When it flies left, mirror it instead of turning it upside down (keeps the flat side of the slash at the bottom).")]
    [SerializeField] bool _keepUpright;
    [Tooltip("Damage multiplier when you slash it back into an enemy.")]
    [SerializeField] float _redirectDamageMultiplier = 2f;

    [Header("Homing")]
    [Tooltip("Curves toward the player after being fired.")]
    [SerializeField] bool _homing;
    [Tooltip("How fast it can turn, in degrees per second. Lower = wider curves, easier to read.")]
    [SerializeField] float _turnRate = 200f;
    [Tooltip("Stops homing after this many seconds and flies straight.")]
    [SerializeField] float _homingTime = 1.2f;
    [Tooltip("Stops homing once this close to the player, so it can't circle back after a dodge.")]
    [SerializeField] float _homingStopDistance = 0.8f;
    [Tooltip("Aims at this point above the player's feet.")]
    [SerializeField] float _homingAimHeight = 0.35f;
    [Tooltip("Side approach: first curves toward a point this far to your left or right, then turns in, so it hits you from the side (0 = straight at you).")]
    [SerializeField] float _homingSideOffset = 0f;
    [Tooltip("Turns in toward you once it's this close.")]
    [SerializeField] float _homingSideRelease = 1.5f;

    [Header("Slashed Back (redirected)")]
    [Tooltip("When slashed back into an enemy, it staggers that enemy this long (0 = no stagger).")]
    [SerializeField] float _staggerOnRedirectHit = 0f;
    [Tooltip("Speed multiplier once you slash it back. 2.5 = flies back 2.5x faster than it came (shell-kick feel).")]
    [SerializeField] float _redirectSpeedMultiplier = 2.5f;
    [Tooltip("Slashed-back bullets destroy any enemy bullet they touch and keep flying.")]
    [SerializeField] bool _destroysEnemyBullets = true;
    [Tooltip("Extra radius added to this bullet's collider when checking for enemy bullets to destroy (makes the clash easier to land).")]
    [SerializeField] float _clashPadding = 0.05f;

    [Header("Shift Parry Freeze")]
    [SerializeField] float _freezeTime = 3f;
    [SerializeField] Color _frozenTint = new Color(0.55f, 0.9f, 1f);
    [Tooltip("Child arrow shown while frozen: points where your slash will send it (from you toward the mouse).")]
    [SerializeField] SpriteRenderer _redirectArrow;
    [Tooltip("Distance from the bullet centre to the arrow.")]
    [SerializeField] float _arrowDistance = 0.45f;
    [Tooltip("Arrow size in world units (it is unparented at start so a stretched bullet doesn't skew it).")]
    [SerializeField] float _arrowSize = 0.6f;
    [Header("After the freeze ends (not slashed)")]
    [Tooltip("Keeps flying but can't hurt anyone. It is drawn this transparent.")]
    [Range(0, 1)][SerializeField] float _spentAlpha = 0.35f;

    Vector2 _dir;
    Vector2 _fireDir;
    int _homingSide;
    float _life;
    float _frozenTimer;
    bool _redirected;
    bool _spent;
    SpriteRenderer _sr;
    Collider2D _col;
    Transform _player;
    static readonly Collider2D[] _clashHits = new Collider2D[8];

    public System.Action<HitResult> Resolved;

    public bool IsFrozen => _frozenTimer > 0;

    public void Init(Vector2 dir, int homingSide = 0) {
        _dir = dir.normalized;
        _fireDir = _dir;
        _homingSide = homingSide;
        Align();
    }

    void Align() {
        if (!_alignToDirection) return;
        transform.right = _dir;
        if (_keepUpright) {
            Vector3 sc = transform.localScale;
            sc.y = Mathf.Abs(sc.y) * (_dir.x < 0f ? -1f : 1f);
            transform.localScale = sc;
        }
    }

    void Awake() {
        _sr = GetComponent<SpriteRenderer>();
        _col = GetComponent<Collider2D>();
        if (_redirectArrow != null) {
            _redirectArrow.enabled = false;
            _redirectArrow.transform.SetParent(null, false);
            _redirectArrow.transform.localScale = Vector3.one * _arrowSize;
        }
    }

    void OnDestroy() {
        if (_redirectArrow != null) Destroy(_redirectArrow.gameObject);
    }

    void Update() {
        if (IsFrozen) {
            _frozenTimer -= Time.deltaTime;
            UpdateArrow();
            if (!IsFrozen) {
                _spent = true;
                if (_redirectArrow != null) _redirectArrow.enabled = false;
                if (_sr != null) _sr.color = new Color(1f, 1f, 1f, _spentAlpha);
            }
            return;
        }

        _life += Time.deltaTime;
        if (_life >= _lifetime) {
            Destroy(gameObject);
            return;
        }

        if (_homing && !_redirected && _life <= _homingTime) Home();

        float speed = _redirected ? _speed * _redirectSpeedMultiplier : _speed;
        transform.position += (Vector3)(_dir * speed * Time.deltaTime);

        if (_redirected && _destroysEnemyBullets) DestroyTouchingEnemyBullets();
    }

    void Home() {
        if (_player == null) {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc == null) return;
            _player = pc.transform;
        }
        Vector2 to = (Vector2)_player.position + Vector2.up * _homingAimHeight - (Vector2)transform.position;
        if (to.magnitude <= _homingStopDistance) { _homing = false; return; }
        if (_homingSide != 0 && _homingSideOffset > 0f && to.magnitude > _homingSideRelease) {
            Vector2 beside = to + Vector2.Perpendicular(_fireDir) * (_homingSide * _homingSideOffset);
            if (beside.magnitude > 0.3f) to = beside;
            else _homingSide = 0;
        }
        else _homingSide = 0;
        float angle = Vector2.SignedAngle(_dir, to);
        float step = Mathf.Clamp(angle, -_turnRate * Time.deltaTime, _turnRate * Time.deltaTime);
        _dir = ((Vector2)(Quaternion.Euler(0f, 0f, step) * _dir)).normalized;
        Align();
    }

    void DestroyTouchingEnemyBullets() {
        if (_col == null) return;
        Bounds b = _col.bounds;
        float r = Mathf.Max(b.extents.x, b.extents.y) + _clashPadding;
        int n = Physics2D.OverlapCircle(b.center, r, new ContactFilter2D { useTriggers = true }, _clashHits);
        for (int i = 0; i < n; i++) {
            var other = _clashHits[i].GetComponent<Projectile>();
            if (other == null || other == this || other._redirected) continue;
            GameFeel.Spark(other.transform.position, _dir, Color.white, 1f, 6);
            Destroy(other.gameObject);
        }
    }

    public void Redirect(Vector2 newDir) {
        _dir = newDir.normalized;
        _frozenTimer = 0;
        _redirected = true;
        _life = 0;
        Align();
        if (_sr != null) _sr.color = Color.white;
        if (_redirectArrow != null) _redirectArrow.enabled = false;
    }

    void UpdateArrow() {
        if (_redirectArrow == null) return;
        if (_player == null) {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) _player = pc.transform;
        }
        Camera cam = Camera.main;
        if (_player == null || cam == null || Mouse.current == null) { _redirectArrow.enabled = false; return; }
        Vector3 m = Mouse.current.position.ReadValue();
        m.z = -cam.transform.position.z;
        Vector2 aim = (Vector2)(cam.ScreenToWorldPoint(m) - _player.position);
        if (aim.sqrMagnitude < 0.0001f) return;
        aim.Normalize();
        _redirectArrow.enabled = true;
        _redirectArrow.transform.SetPositionAndRotation(
            transform.position + (Vector3)(aim * _arrowDistance),
            Quaternion.Euler(0, 0, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg));
        Color c = _redirectArrow.color;
        c.a = _frozenTimer > 1f || Mathf.Repeat(_frozenTimer * 8f, 1f) > 0.4f ? 1f : 0.25f;
        _redirectArrow.color = c;
    }

    bool IsWall(Collider2D other) {
        if (other.isTrigger) return false;
        if (other.GetComponentInParent<PlayerController>() != null) return false;
        if (other.GetComponentInParent<EnemyBase>() != null) return false;
        if (other.GetComponentInParent<Projectile>() != null) return false;
        return other.attachedRigidbody == null || other.attachedRigidbody.bodyType != RigidbodyType2D.Dynamic;
    }

    void OnTriggerEnter2D(Collider2D other) {
        if (_spent) return;
        if (IsFrozen) return;
        if (IsWall(other)) {
            GameFeel.Spark(transform.position, -_dir, Color.white, 0.8f, 5);
            Destroy(gameObject);
            return;
        }
        if (_redirected) {
            var enemy = other.GetComponentInParent<EnemyBase>();
            if (enemy == null) return;
            var hp = enemy.GetComponent<Health>();
            if (hp != null) hp.ApplyHit(HitResult.Full, _damage * _redirectDamageMultiplier);
            if (_staggerOnRedirectHit > 0f) enemy.Stagger(_staggerOnRedirectHit);
            GameFeel.Spark(transform.position, _dir, Color.white, 1f, 8);
            Destroy(gameObject);
            return;
        }

        if (other.GetComponent<SlashVfx>() != null) return;
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        Vector2 origin = (Vector2)player.transform.position - _dir;
        HitResult result = player.ReceiveHit(gameObject, origin, _damage, _shiftOnly);
        Debug.Log($"Projectile hit player: {result}");

        if (result == HitResult.Ignored) {
            Resolved?.Invoke(result);
            return;
        }
        if (result != HitResult.Full) Resolved?.Invoke(result);

        if (result == HitResult.Freeze) {
            _frozenTimer = _freezeTime;
            if (_sr != null) _sr.color = _frozenTint;
            UpdateArrow();
            return;
        }

        Destroy(gameObject);
    }
}
