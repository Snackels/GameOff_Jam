using UnityEngine;
using UnityEngine.UI;

// Stamina pips. Each pip = a child with Back / Fill / Frame images (Fill = Filled, Horizontal, Left).
// Full pip: bright. Refilling pip: dim, fills left to right. Pops when it becomes full.
// Trying to dash with no stamina: the bar blinks red and shakes.
public class StaminaBarUI : MonoBehaviour {
    [SerializeField] Stamina _stamina;
    [SerializeField] Image[] _pipFills;
    [SerializeField] Color _fullColor = Color.white;
    [SerializeField] Color _refillingColor = new Color(1f, 1f, 1f, 0.45f);

    [Header("Pop when a pip refills")]
    [SerializeField] float _popScale = 1.25f;
    [SerializeField] float _popTime = 0.15f;

    [Header("Empty warning")]
    [SerializeField] Color _emptyColor = new Color(1f, 0.25f, 0.25f, 1f);
    [SerializeField] float _emptyTime = 0.25f;
    [SerializeField] float _emptyShake = 6f;      // pixels

    bool[] _wasFull;
    float[] _popT;
    float _emptyT;
    Vector2 _basePos;
    RectTransform _rt;

    void Awake() {
        if (_stamina == null) _stamina = FindFirstObjectByType<Stamina>();
        _rt = (RectTransform)transform;
        _basePos = _rt.anchoredPosition;
        _wasFull = new bool[_pipFills.Length];
        _popT = new float[_pipFills.Length];
        for (int i = 0; i < _wasFull.Length; i++) { _wasFull[i] = true; _popT[i] = 1f; }
    }

    void OnEnable() {
        if (_stamina != null) _stamina.Empty += OnEmpty;
    }

    void OnDisable() {
        if (_stamina != null) _stamina.Empty -= OnEmpty;
    }

    void OnEmpty() => _emptyT = _emptyTime;

    void Update() {
        if (_stamina == null) return;
        float dt = Time.unscaledDeltaTime;
        _emptyT = Mathf.Max(0, _emptyT - dt);

        for (int i = 0; i < _pipFills.Length; i++) {
            float amount = Mathf.Clamp01(_stamina.Current - i);
            bool full = amount >= 1f;
            if (full && !_wasFull[i]) _popT[i] = 0f;        // just refilled -> pop
            _wasFull[i] = full;

            Image fill = _pipFills[i];
            fill.fillAmount = amount;
            Color c = full ? _fullColor : _refillingColor;
            if (_emptyT > 0 && Mathf.Repeat(_emptyT * 16f, 1f) < 0.5f) c = _emptyColor;
            fill.color = c;

            // pop the whole pip (its parent holds Back/Fill/Frame)
            _popT[i] = Mathf.Min(1f, _popT[i] + dt / Mathf.Max(0.01f, _popTime));
            float s = 1f + (_popScale - 1f) * Mathf.Sin(_popT[i] * Mathf.PI);
            fill.transform.parent.localScale = Vector3.one * s;
        }

        // shake when empty
        Vector2 off = _emptyT > 0 ? Random.insideUnitCircle * _emptyShake * (_emptyT / _emptyTime) : Vector2.zero;
        _rt.anchoredPosition = _basePos + off;
    }
}
