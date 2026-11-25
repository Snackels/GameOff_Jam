using UnityEngine;
using UnityEngine.Pool;

public class AfterimageSpawner : MonoBehaviour {
    [SerializeField] AfterImage _prefab;
    [SerializeField] SpriteRenderer _source;
    [SerializeField] float _spacing = .2f;
    [SerializeField] float _life = .3f;
    [SerializeField] float _startAlpha = .6f;
    [SerializeField] Gradient _tint;

    ObjectPool<AfterImage> _pool;
    bool _emitting;
    Sprite _lastSprite;
    Vector3 _lastPos;
    float _startTime;
    float _duration;

    void Awake() {
        _pool = new ObjectPool<AfterImage>(
        createFunc: () => Instantiate(_prefab),
        actionOnGet: a => a.gameObject.SetActive(true),
        actionOnRelease: a => a.gameObject.SetActive(false),
        defaultCapacity: 16);
    }

    void LateUpdate() {
        if (!_emitting) return;

        if (_lastSprite != _source.sprite || (_lastPos - _source.transform.position).magnitude >= _spacing)
            Spawn();
    }

    void Spawn() {
        var a = _pool.Get();
        float p = Mathf.Clamp01((Time.time - _startTime) / _duration);
        Color col = _tint.Evaluate(p);
        col.a = _startAlpha;
        a.Play(_source.sprite, _source.flipX, _source.transform.position, _source.sortingOrder - 1, _life, col, _pool.Release);
        _lastSprite = _source.sprite;
        _lastPos = _source.transform.position;
    }

    public void Begin(float duration) {
        _startTime = Time.time;
        _duration = duration;
        _emitting = true;
        Spawn();
    }

    public void Stop() {
        _emitting = false;
    }
}
