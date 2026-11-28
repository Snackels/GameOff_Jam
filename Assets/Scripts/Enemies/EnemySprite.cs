using UnityEngine;

[RequireComponent(typeof(BossSpriteAnimator))]
public class EnemySprite : MonoBehaviour {
    [SerializeField] SpriteRenderer _target;
    [Tooltip("Clip names on the Boss Sprite Animator for standing and walking.")]
    [SerializeField] string _idle = "Idle";
    [SerializeField] string _walk = "Walk";
    [Tooltip("Above this speed it plays Walk instead of Idle.")]
    [SerializeField] float _walkSpeed = 0.15f;
    [Tooltip("Tick if the drawn art faces left.")]
    [SerializeField] bool _artFacesLeft;

    BossSpriteAnimator _anim;
    Rigidbody2D _rb;
    EnemyBase _enemy;
    Transform _player;
    bool _holding;
    bool _playing;

    void Awake() {
        _anim = GetComponent<BossSpriteAnimator>();
        _rb = GetComponentInParent<Rigidbody2D>();
        _enemy = GetComponentInParent<EnemyBase>();
        if (_target == null) _target = GetComponent<SpriteRenderer>();
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) _player = pc.transform;
    }

    public void Hold(string clip, int frame) {
        _anim.ShowStill(clip, frame);
        _holding = true;
        _playing = false;
    }

    public void Play(string clip, int startFrame = 0) {
        _anim.PlayFrames(clip, true, startFrame);
        _holding = false;
        _playing = true;
    }

    public void Release() {
        _holding = false;
        _playing = false;
    }

    public void Face(Vector2 dir) {
        if (_target != null && Mathf.Abs(dir.x) > 0.05f) _target.flipX = (dir.x < 0f) != _artFacesLeft;
    }

    void LateUpdate() {
        bool stopped = _enemy != null && (_enemy.IsFrozen || _enemy.IsStaggered);
        _anim.enabled = !stopped;
        if (stopped) return;
        if (_player != null && !_holding && !_playing) Face(_player.position - transform.position);
        if (_holding) return;
        if (_playing && !_anim.Done) return;
        _playing = false;
        bool walking = _rb != null && _rb.linearVelocity.magnitude > _walkSpeed;
        string clip = walking ? _walk : _idle;
        if (_anim.Get(clip) == null) clip = _idle;
        _anim.PlayFrames(clip);
    }
}
