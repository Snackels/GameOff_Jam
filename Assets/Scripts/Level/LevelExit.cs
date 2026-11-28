using UnityEngine;

public class LevelExit : MonoBehaviour {
    [SerializeField] string _nextScene = "Cathedral";
    [SerializeField] float _exitEdge = 0.9f;

    bool _armed;
    bool _done;
    Transform _player;
    Camera _cam;

    void OnTriggerEnter2D(Collider2D other) {
        if (_armed) return;
        var pc = other.GetComponentInParent<PlayerController>();
        if (pc == null) return;
        _armed = true;
        _player = pc.transform;
        _cam = Camera.main;
        var follow = _cam != null ? _cam.GetComponent<CameraFollow>() : null;
        if (follow != null) follow.enabled = false;
    }

    void Update() {
        if (!_armed || _done || _cam == null) return;
        Vector3 v = _cam.WorldToViewportPoint(_player.position);
        float e = _exitEdge;
        if (v.y > e || v.y < 1f - e || v.x > e || v.x < 1f - e) {
            _done = true;
            SceneTransition.Go(_nextScene, _player.position);
        }
    }
}
