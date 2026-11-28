using System.Collections;
using UnityEngine;

public class CathedralGate : MonoBehaviour {
    [SerializeField] Health[] _guards;
    [SerializeField] Transform _gateVisual;
    [SerializeField] SpriteRenderer _gateRenderer;
    [SerializeField] Collider2D _gateBlocker;
    [SerializeField] float _openDelay = 1f;
    [SerializeField] float _raiseHeight = 2f;
    [SerializeField] float _raiseTime = 1.2f;
    [SerializeField] bool _hideWhenOpen = true;
    [SerializeField] float _shakeAmplitude = 0.2f;
    [SerializeField] float _shakeDuration = 0.4f;

    int _alive;
    bool _opened;
    Vector3 _closedPos;

    void Awake() {
        if (_gateVisual != null) _closedPos = _gateVisual.localPosition;
        foreach (var g in _guards) {
            if (g == null) continue;
            _alive++;
            g.Died += OnGuardDied;
        }
    }

    void Start() {
        if (_alive == 0) StartCoroutine(Open());
    }

    void OnDestroy() {
        foreach (var g in _guards) if (g != null) g.Died -= OnGuardDied;
    }

    void OnGuardDied() {
        _alive--;
        if (_alive <= 0 && !_opened) StartCoroutine(Open());
    }

    IEnumerator Open() {
        _opened = true;
        yield return new WaitForSeconds(_openDelay);
        if (_gateVisual == null) {
            if (_gateBlocker != null) _gateBlocker.enabled = false;
            yield break;
        }
        GameFeel.Shake(_shakeAmplitude, _shakeDuration);
        for (float t = 0f; t < _raiseTime; t += Time.deltaTime) {
            _gateVisual.localPosition = _closedPos + Vector3.up * (_raiseHeight * Mathf.SmoothStep(0f, 1f, t / _raiseTime));
            yield return null;
        }
        _gateVisual.localPosition = _closedPos + Vector3.up * _raiseHeight;
        if (_gateRenderer != null && _hideWhenOpen) _gateRenderer.enabled = false;
        if (_gateBlocker != null) _gateBlocker.enabled = false;
    }
}
