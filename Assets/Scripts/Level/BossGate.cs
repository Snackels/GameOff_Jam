using System.Collections;
using UnityEngine;

public class BossGate : MonoBehaviour {
    [SerializeField] Transform _gateVisual;
    [SerializeField] SpriteRenderer _gateRenderer;
    [SerializeField] Collider2D _gateBlocker;
    [SerializeField] EnemyBoss _boss;
    [SerializeField] float _openHeight = 2.2f;
    [SerializeField] bool _hideWhenOpen = true;
    [SerializeField] float _dropTime = 0.25f;
    [SerializeField] float _bossStartDelay = 0.6f;
    [SerializeField] float _shakeAmplitude = 0.35f;
    [SerializeField] float _shakeDuration = 0.25f;
    [SerializeField] Vector2 _landSquash = new Vector2(1.08f, 0.85f);
    [SerializeField] float _squashTime = 0.15f;
    [SerializeField] float _reopenDelay = 1.5f;
    [SerializeField] float _raiseTime = 1.2f;

    bool _triggered;
    Vector3 _closedPos;
    Vector3 _baseScale;
    Health _bossHealth;

    void Awake() {
        _closedPos = _gateVisual.localPosition;
        _baseScale = _gateVisual.localScale;
        SetOpen(1f);
        if (_gateBlocker != null) _gateBlocker.enabled = false;
        if (_boss != null) _bossHealth = _boss.GetComponent<Health>();
        if (_bossHealth != null) _bossHealth.Died += OnBossDied;
    }

    void OnDestroy() {
        if (_bossHealth != null) _bossHealth.Died -= OnBossDied;
    }

    void SetOpen(float t) {
        _gateVisual.localPosition = _closedPos + Vector3.up * (_openHeight * t);
        if (_gateRenderer != null) _gateRenderer.enabled = !_hideWhenOpen || t < 0.999f;
    }

    void OnTriggerEnter2D(Collider2D other) {
        if (_triggered) return;
        if (other.GetComponentInParent<PlayerController>() == null) return;
        _triggered = true;
        StartCoroutine(Shut());
    }

    IEnumerator Shut() {
        if (_gateBlocker != null) _gateBlocker.enabled = true;
        for (float t = 0f; t < _dropTime; t += Time.deltaTime) {
            float k = t / _dropTime;
            SetOpen(1f - k * k);
            yield return null;
        }
        SetOpen(0f);
        Sfx.Play("GateSlam");
        GameFeel.Shake(_shakeAmplitude, _shakeDuration);
        for (float t = 0f; t < _squashTime; t += Time.deltaTime) {
            Vector2 s = Vector2.Lerp(_landSquash, Vector2.one, t / _squashTime);
            _gateVisual.localScale = new Vector3(_baseScale.x * s.x, _baseScale.y * s.y, _baseScale.z);
            yield return null;
        }
        _gateVisual.localScale = _baseScale;
        yield return new WaitForSeconds(_bossStartDelay);
        if (_boss != null) _boss.Engage();
    }

    void OnBossDied() {
        StartCoroutine(Raise());
    }

    IEnumerator Raise() {
        yield return new WaitForSeconds(_reopenDelay);
        Sfx.Play("GateOpen");
        for (float t = 0f; t < _raiseTime; t += Time.deltaTime) {
            SetOpen(Mathf.SmoothStep(0f, 1f, t / _raiseTime));
            yield return null;
        }
        SetOpen(1f);
        if (_gateBlocker != null) _gateBlocker.enabled = false;
    }
}
