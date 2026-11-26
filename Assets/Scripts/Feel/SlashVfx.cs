using System.Collections.Generic;
using UnityEngine;

// The slash drawing for each combo hit, plus its hitbox.
// Child of Player ("Slash"). Pushed out from the body toward the aim (Hollow Knight style).
// Picks the Up or Down drawing by aim, mirrors for left, then tilts toward the exact mouse angle.
// Hitbox = a simple rotated box in front of you (fairer than the drawn shape). Select the Slash
// object to see the box as a green gizmo; it turns red while it can hit.
[RequireComponent(typeof(SpriteRenderer))]
public class SlashVfx : MonoBehaviour {
    [Header("Drawings (one per combo hit)")]
    [SerializeField] Sprite[] _down = new Sprite[3];   // aim below the player
    [SerializeField] Sprite[] _up = new Sprite[3];     // aim above the player

    [Header("Aim")]
    [Tooltip("0 = locked to the drawn diagonal, 1 = turns fully toward the mouse (up to Max Tilt).")]
    [Range(0, 1)] [SerializeField] float _followMouse = 0.7f;
    [SerializeField] float _maxTilt = 40f;            // degrees away from the drawn diagonal

    [Header("Placement")]
    [Tooltip("How far the drawing is pushed out from the body toward the aim.")]
    [SerializeField] float _forwardOffset = 0.35f;

    [Header("Hitbox (rough box)")]
    [Tooltip("Width (along the aim) x height, one per combo hit.")]
    [SerializeField] Vector2[] _hitboxSize = { new Vector2(1.0f, 0.9f), new Vector2(1.0f, 0.9f), new Vector2(1.2f, 1.1f) };
    [Tooltip("Distance from the body centre to the box centre, along the aim.")]
    [SerializeField] float _hitboxDistance = 0.6f;

    [Header("Timing")]
    [Tooltip("Wait for the wind-up frame before the slash appears.")]
    [SerializeField] float _delay = 0.06f;
    [SerializeField] float _showTime = 0.14f;         // fully visible
    [SerializeField] float _fadeTime = 0.08f;         // then fades out
    [SerializeField] float _hitboxTime = 0.1f;        // hitbox live from the moment it appears

    [Header("Hits")]
    [SerializeField] float[] _damage = { 10f, 10f, 20f };   // per combo hit
    [SerializeField] float _hitStop = 0.04f;
    [SerializeField] float _hitShake = 0.05f;
    [SerializeField] Color _sparkColor = new Color(1f, 0.95f, 0.8f);
    [SerializeField] int _sparkCount = 6;

    SpriteRenderer _sr;
    Transform _owner;
    Vector3 _basePos;          // body centre (where the object sits in the editor)
    bool _live;                // hitbox active
    readonly Collider2D[] _overlaps = new Collider2D[16];
    Vector2 _aim;
    int _hitIndex;
    float _t = -1f;                  // time since Play (-1 = idle)
    readonly HashSet<Collider2D> _alreadyHit = new();

    void Awake() {
        _sr = GetComponent<SpriteRenderer>();
        _owner = transform.parent;
        _basePos = transform.localPosition;
        Hide();
    }

    public void Play(Vector2 aim, int hitIndex) {
        _aim = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.right;
        _hitIndex = Mathf.Clamp(hitIndex, 0, 2);
        _t = 0f;
        _alreadyHit.Clear();
        Hide();
    }

    public void Cancel() { _t = -1f; Hide(); }

    void Hide() {
        _sr.enabled = false;
        _live = false;
    }

    void Update() {
        if (_t < 0f) return;
        float prev = _t;
        _t += Time.deltaTime;
        float local = _t - _delay;
        if (local < 0f) return;

        if (prev - _delay < 0f) Show();            // first frame visible

        _live = local < _hitboxTime;
        if (_live) CheckHits();
        float a = local < _showTime ? 1f : 1f - (local - _showTime) / Mathf.Max(0.01f, _fadeTime);
        Color c = _sr.color; c.a = Mathf.Clamp01(a); _sr.color = c;
        if (a <= 0f) { _t = -1f; Hide(); }
    }

    void Show() {
        bool up = _aim.y > 0f;
        Sprite[] set = up ? _up : _down;
        Sprite s = set != null && set.Length > _hitIndex ? set[_hitIndex] : null;
        if (s == null) return;
        _sr.sprite = s;

        // mirror for left (scale, so the collider mirrors too), then tilt toward the mouse
        bool left = _aim.x < 0f;
        Vector2 local = new Vector2(Mathf.Abs(_aim.x), _aim.y);
        float angle = Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
        float drawn = up ? 45f : -45f;                   // the drawings point at the diagonals
        float tilt = Mathf.Clamp(Mathf.DeltaAngle(drawn, angle), -_maxTilt, _maxTilt) * _followMouse;
        transform.localScale = new Vector3(left ? -1f : 1f, 1f, 1f);
        transform.localRotation = Quaternion.Euler(0, 0, tilt);   // mirrored by the scale automatically
        transform.localPosition = _basePos + (Vector3)(_aim * _forwardOffset);

        Color c = _sr.color; c.a = 1f; _sr.color = c;
        _sr.enabled = true;
        _live = true;
    }

    // hitbox in world space: centre, size, angle
    void GetBox(out Vector2 centre, out Vector2 size, out float angle) {
        Vector3 body = _owner != null ? _owner.TransformPoint(_basePos) : transform.position;
        centre = (Vector2)body + _aim * _hitboxDistance;
        size = _hitboxSize != null && _hitboxSize.Length > _hitIndex ? _hitboxSize[_hitIndex] : Vector2.one;
        angle = Mathf.Atan2(_aim.y, _aim.x) * Mathf.Rad2Deg;
    }

    void CheckHits() {
        GetBox(out Vector2 centre, out Vector2 size, out float angle);
        int n = Physics2D.OverlapBox(centre, size, angle, new ContactFilter2D { useTriggers = true }, _overlaps);
        for (int i = 0; i < n; i++) TryHit(_overlaps[i]);
    }

    void TryHit(Collider2D other) {
        if (other == null || _alreadyHit.Contains(other)) return;
        if (_owner != null && other.transform.IsChildOf(_owner)) return;   // never hit yourself

        // a bullet frozen by Shift parry gets sent back where you aimed
        var bullet = other.GetComponentInParent<Projectile>();
        if (bullet != null) {
            if (bullet.IsFrozen) {
                _alreadyHit.Add(other);
                bullet.Redirect(_aim);
                HitFeedback(other.bounds.center);
            }
            return;
        }

        var hp = other.GetComponentInParent<Health>();
        if (hp != null && !hp.IsDead) {
            _alreadyHit.Add(other);
            float dmg = _damage != null && _damage.Length > _hitIndex ? _damage[_hitIndex] : 10f;
            hp.ApplyHit(HitResult.Full, dmg);
            HitFeedback(other.ClosestPoint(transform.position));
        }
    }

    void OnDrawGizmosSelected() {
        if (!Application.isPlaying) { _owner = transform.parent; _basePos = transform.localPosition; if (_aim == Vector2.zero) _aim = Vector2.right; }
        GetBox(out Vector2 centre, out Vector2 size, out float angle);
        Gizmos.color = _live ? Color.red : Color.green;
        Gizmos.matrix = Matrix4x4.TRS(centre, Quaternion.Euler(0, 0, angle), Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, size);
        Gizmos.matrix = Matrix4x4.identity;
    }

    void HitFeedback(Vector3 at) {
        GameFeel.Spark(at, _aim, _sparkColor, 1f, _sparkCount);
        GameFeel.HitStop(_hitStop);
        GameFeel.Shake(_hitShake, 0.12f);
    }
}
