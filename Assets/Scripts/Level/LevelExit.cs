using UnityEngine;

public class LevelExit : MonoBehaviour {
    [SerializeField] string _nextScene = "Cathedral";
    [SerializeField] float _exitEdge = 0.9f;
    [Tooltip("Leaves anyway after this many seconds in the exit, in case a wall stops the player before the screen edge.")]
    [SerializeField] float _maxWait = 0.8f;

    bool _armed;
    bool _done;
    Transform _player;
    Camera _cam;
    float _armTime;

    void OnTriggerEnter2D(Collider2D other) {
        if (_armed) return;
        var pc = other.GetComponentInParent<PlayerController>();
        if (pc == null) return;
        _armed = true;
        _player = pc.transform;
        _armTime = Time.unscaledTime;
        _cam = Camera.main;
        var follow = _cam != null ? _cam.GetComponent<CameraFollow>() : null;
        if (follow != null) follow.enabled = false;
    }

    void Update() {
        if (!_armed || _done || _cam == null) return;
        Vector3 v = _cam.WorldToViewportPoint(_player.position);
        float e = _exitEdge;
        if (v.y > e || v.y < 1f - e || v.x > e || v.x < 1f - e || Time.unscaledTime - _armTime > _maxWait) {
            _done = true;
            SceneTransition.Go(_nextScene, _player.position);
        }
    }
}
