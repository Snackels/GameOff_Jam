using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class PromptFade : MonoBehaviour {
    [SerializeField] float _showDistance = 5f;
    [SerializeField] float _fadeSpeed = 3f;
    [SerializeField] float _maxAlpha = 0.9f;

    SpriteRenderer _sr;
    Transform _player;
    float _a;

    void Awake() {
        _sr = GetComponent<SpriteRenderer>();
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) _player = pc.transform;
        Apply();
    }

    void Update() {
        bool near = _player != null && Vector2.Distance(_player.position, transform.position) < _showDistance;
        _a = Mathf.MoveTowards(_a, near ? _maxAlpha : 0f, _fadeSpeed * Time.deltaTime);
        Apply();
    }

    void Apply() {
        var c = _sr.color;
        c.a = _a;
        _sr.color = c;
    }
}
