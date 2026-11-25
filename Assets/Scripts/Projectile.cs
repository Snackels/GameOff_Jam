using UnityEngine;

[RequireComponent(typeof(CircleCollider2D))]
public class Projectile : MonoBehaviour {
    [SerializeField] float _speed = 4f;
    [SerializeField] float _lifetime = 3f;

    Vector2 _dir;

    public void Init(Vector2 dir) {
        _dir = dir.normalized;
    }

    void Start() {
        Destroy(gameObject, _lifetime);
    }

    void Update() {
        transform.position += (Vector3)(_dir * _speed * Time.deltaTime);
    }

    void OnTriggerEnter2D(Collider2D other) {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        HitResult result = player.ReceiveHit(gameObject);
        Debug.Log($"Projectile hit player: {result}");

        if (result == HitResult.Ignored) return;

        Destroy(gameObject);
    }
}
