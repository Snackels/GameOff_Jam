using System.Collections;
using UnityEngine;

public class CathedralGate : MonoBehaviour {
    [Tooltip("Every enemy under this object must die before the gate opens. Drop the room's enemy folder here.")]
    [SerializeField] Transform _guardsRoot;
    [Tooltip("Extra guards outside the room folder.")]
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
    [Tooltip("Heal item (kept hidden) that drops where the last guard of this room dies.")]
    [SerializeField] HealthPickup _rewardPickup;

    int _alive;
    bool _opened;
    Vector3 _closedPos;
    Vector3 _lastDeath;

    void Awake() {
        if (_gateVisual != null) _closedPos = _gateVisual.localPosition;
        if (_rewardPickup != null) _rewardPickup.gameObject.SetActive(false);
        var list = new System.Collections.Generic.List<Health>();
        foreach (var g in _guards) if (g != null && !list.Contains(g)) list.Add(g);
        if (_guardsRoot != null) foreach (var g in _guardsRoot.GetComponentsInChildren<Health>(true)) if (!list.Contains(g)) list.Add(g);
        _guards = list.ToArray();
        foreach (var g in _guards) {
            _alive++;
            var guard = g;
            g.Died += () => _lastDeath = guard.transform.position;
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
        if (_alive <= 0 && !_opened) {
            DropReward();
            StartCoroutine(Open());
        }
    }

    void DropReward() {
        if (_rewardPickup == null) return;
        _rewardPickup.transform.SetParent(null, true);
        _rewardPickup.transform.position = _lastDeath;
        _rewardPickup.gameObject.SetActive(true);
    }

    IEnumerator Open() {
        _opened = true;
        yield return new WaitForSeconds(_openDelay);
        Sfx.Play("GateOpen");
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
