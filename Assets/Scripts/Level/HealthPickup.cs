using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class HealthPickup : MonoBehaviour {
    [Tooltip("Part of the player's full HP restored when picked up (0.6 = 60%).")]
    [Range(0, 1)][SerializeField] float _healPercent = 0.6f;
    [Tooltip("Ignored while the player is at full HP, so it isn't wasted.")]
    [SerializeField] bool _skipWhenFull = true;
    [Tooltip("The pickup's sprite. It bobs up and down.")]
    [SerializeField] Transform _visual;
    [SerializeField] float _bobHeight = 0.08f;
    [SerializeField] float _bobSpeed = 3f;
    [SerializeField] Color _sparkColor = new Color(0.5f, 1f, 0.6f);

    Vector3 _visualPos;

    void Awake() {
        if (_visual != null) _visualPos = _visual.localPosition;
    }

    void Update() {
        if (_visual != null) _visual.localPosition = _visualPos + Vector3.up * Mathf.Sin(Time.time * _bobSpeed) * _bobHeight;
    }

    void OnTriggerEnter2D(Collider2D other) => TryPick(other);
    void OnTriggerStay2D(Collider2D other) => TryPick(other);

    void TryPick(Collider2D other) {
        var pc = other.GetComponentInParent<PlayerController>();
        if (pc == null) return;
        var hp = pc.GetComponent<Health>();
        if (hp == null || hp.IsDead) return;
        if (_skipWhenFull && hp.Current >= hp.Max) return;
        hp.Heal(hp.Max * _healPercent);
        Sfx.Play("Pickup");
        GameFeel.Spark(transform.position, Vector2.up, _sparkColor, 1f, 10);
        GameFeel.Ring(transform.position, _sparkColor, 0.8f, 0.3f, 0.06f);
        gameObject.SetActive(false);
    }
}
