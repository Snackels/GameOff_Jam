using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerRespawn : MonoBehaviour {
    [Header("Death animation")]
    [Tooltip("The player's body sprite. It is knocked over and greyed out.")]
    [SerializeField] Transform _body;
    [SerializeField] Animator _animator;
    [Tooltip("Pose held while falling.")]
    [SerializeField] string _deathPose = "Flinch_Down";
    [Tooltip("White flash on the body the moment it dies.")]
    [SerializeField] float _flashTime = 0.2f;
    [Tooltip("Real seconds frozen on the flinch frame before tipping over.")]
    [SerializeField] float _freezeTime = 0.35f;
    [Tooltip("Set Fall Angle to 0 to stay standing frozen on the flinch frame.")]
    [SerializeField] float _fallTime = 0.45f;
    [SerializeField] float _fallAngle = 90f;
    [SerializeField] Color _deadTint = new Color(0.5f, 0.5f, 0.55f);
    [SerializeField] float _slowMoScale = 0.25f;
    [SerializeField] float _slowMoTime = 0.7f;

    [Header("After")]
    [Tooltip("Seconds (real time) from death until the death screen shows.")]
    [SerializeField] float _delay = 1.6f;

    Health _health;
    bool _dead;

    void Awake() {
        _health = GetComponent<Health>();
        if (_health != null) _health.Died += OnDied;
        if (_animator == null) _animator = GetComponentInChildren<Animator>();
        if (_body == null && _animator != null) _body = _animator.transform;
    }

    void OnDied() {
        if (_dead) return;
        _dead = true;
        StartCoroutine(Die());
    }

    IEnumerator Die() {
        var pc = GetComponent<PlayerController>();
        var combat = GetComponent<PlayerCombat>();
        if (pc != null) pc.enabled = false;
        if (combat != null) combat.enabled = false;
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;
        foreach (var c in GetComponents<Collider2D>()) c.enabled = false;

        GameFeel.HitStop(0.12f);
        GameFeel.Shake(0.25f, 0.35f);
        GameFeel.SlowMo(_slowMoScale, _slowMoTime);

        if (_animator != null) {
            _animator.Play(_deathPose, 0, 0f);
            _animator.Update(0f);
            _animator.enabled = false;
        }

        var flash = _body != null ? _body.GetComponent<SpriteFlash>() : null;
        if (flash != null) flash.Pulse(1f, _flashTime);
        yield return new WaitForSecondsRealtime(_freezeTime);

        SpriteRenderer sr = _body != null ? _body.GetComponent<SpriteRenderer>() : null;
        float dir = sr != null && sr.flipX ? 1f : -1f;
        Color start = sr != null ? sr.color : Color.white;
        Quaternion from = _body != null ? _body.localRotation : Quaternion.identity;
        Quaternion to = from * Quaternion.Euler(0f, 0f, _fallAngle * dir);
        for (float t = 0f; t < _fallTime; t += Time.unscaledDeltaTime) {
            float k = Mathf.SmoothStep(0f, 1f, t / _fallTime);
            if (_body != null) _body.localRotation = Quaternion.Slerp(from, to, k);
            if (sr != null) sr.color = Color.Lerp(start, _deadTint, k);
            yield return null;
        }
        if (_body != null) _body.localRotation = to;
        if (sr != null) sr.color = _deadTint;

        yield return new WaitForSecondsRealtime(Mathf.Max(0f, _delay - _fallTime));
        var screen = FindFirstObjectByType<DeathScreen>(FindObjectsInactive.Include);
        if (screen != null) {
            screen.Show();
            yield break;
        }
        string scene = SceneManager.GetActiveScene().name;
        SaveGame.Resume = SaveGame.Scene == scene;
        SceneTransition.Go(scene, transform.position);
    }
}
