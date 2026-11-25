using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class AfterImage : MonoBehaviour {
    SpriteRenderer _spriteRenderer;
    float _life;
    float _timer;
    float _startAlpha;
    System.Action<AfterImage> _onDone;

    void Awake() {
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Play(Sprite sprite, bool flipX, Vector3 pos, int order, float life, Color color, System.Action<AfterImage> onDone) {
        _spriteRenderer.color = color;
        _spriteRenderer.sprite = sprite;
        _spriteRenderer.flipX = flipX;
        _spriteRenderer.transform.position = pos;
        _spriteRenderer.sortingOrder = order;
        _life = life;
        _timer = 0;
        _startAlpha = color.a;
        _onDone = onDone;
    }

    void Update() {
        _timer += Time.deltaTime;
        float t = _timer / _life;
        var c = _spriteRenderer.color;
        c.a = Mathf.Lerp(_startAlpha, 0f, t);
        _spriteRenderer.color = c;
        if (t >= 1f) _onDone(this);
    }
}
