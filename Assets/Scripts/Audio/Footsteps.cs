using UnityEngine;

public class Footsteps : MonoBehaviour {
    [SerializeField] string _key = "Step";
    [SerializeField] float _interval = 0.3f;
    [SerializeField] float _minSpeed = 0.5f;

    Rigidbody2D _rb;
    float _timer;

    void Awake() {
        _rb = GetComponent<Rigidbody2D>();
    }

    void Update() {
        if (_rb == null || Time.timeScale <= 0f) return;
        if (_rb.linearVelocity.magnitude < _minSpeed) { _timer = 0f; return; }
        _timer -= Time.deltaTime;
        if (_timer > 0f) return;
        _timer = _interval;
        Sfx.Play(_key);
    }
}
