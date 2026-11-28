using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class Destructible : MonoBehaviour {
    [SerializeField] SpriteRenderer _renderer;
    [SerializeField] Sprite _brokenSprite;
    [SerializeField] Collider2D _collider;
    [SerializeField] Color _sparkColor = new Color(0.85f, 0.75f, 0.9f);
    [SerializeField] int _sparkCount = 10;
    [SerializeField] float _hitShake = 0.06f;
    [SerializeField] float _breakShake = 0.12f;
    [SerializeField] int _brokenSortingOrder = -20;

    Health _hp;
    Vector3 _baseScale;
    Coroutine _punch;

    void Awake() {
        _hp = GetComponent<Health>();
        _baseScale = _renderer != null ? _renderer.transform.localScale : Vector3.one;
        _hp.Damaged += OnDamaged;
        _hp.Died += OnDied;
    }

    void OnDestroy() {
        if (_hp == null) return;
        _hp.Damaged -= OnDamaged;
        _hp.Died -= OnDied;
    }

    void OnDamaged(float amount) {
        if (_hp.IsDead) return;
        GameFeel.Shake(_hitShake, 0.08f);
        if (_punch != null) StopCoroutine(_punch);
        _punch = StartCoroutine(Punch());
    }

    IEnumerator Punch() {
        for (float t = 0f; t < 0.12f; t += Time.unscaledDeltaTime) {
            float k = Mathf.Sin(t / 0.12f * Mathf.PI);
            _renderer.transform.localScale = _baseScale * (1f + 0.12f * k);
            yield return null;
        }
        _renderer.transform.localScale = _baseScale;
    }

    void OnDied() {
        if (_punch != null) StopCoroutine(_punch);
        _renderer.transform.localScale = _baseScale;
        if (_brokenSprite != null) _renderer.sprite = _brokenSprite;
        else _renderer.enabled = false;
        _renderer.sortingOrder = _brokenSortingOrder;
        if (_collider != null) _collider.enabled = false;
        GameFeel.Spark(transform.position + Vector3.up * 0.2f, Vector2.up, _sparkColor, 1f, _sparkCount);
        GameFeel.Shake(_breakShake, 0.15f);
    }
}
