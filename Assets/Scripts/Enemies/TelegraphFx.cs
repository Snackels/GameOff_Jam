using System;
using UnityEngine;

public class TelegraphFx : MonoBehaviour {
    [SerializeField] LineRenderer _ring;
    [SerializeField] LineRenderer _aimLine;

    [Header("Closing ring")]
    [Tooltip("Ring size when the warning starts.")]
    [SerializeField] float _ringStartRadius = 1.3f;
    [Tooltip("Ring size when the attack comes (about the body size).")]
    [SerializeField] float _ringEndRadius = 0.4f;
    [SerializeField] float _ringWidth = 0.05f;
    [SerializeField] int _ringSegments = 40;

    [Header("Aim line")]
    [Tooltip("Line width at the start of the warning; it thickens toward the end.")]
    [SerializeField] float _aimStartWidth = 0.02f;
    [SerializeField] float _aimEndWidth = 0.07f;

    [Header("Swipe mark")]
    [Tooltip("Points along the curved swipe mark.")]
    [SerializeField] int _swipeSegments = 14;
    [Tooltip("How much the swipe mark bows toward the target (0 = straight).")]
    [SerializeField] float _swipeCurve = 0.25f;
    [Tooltip("Part of the warning spent drawing the swipe from side to side (the rest it holds and thickens).")]
    [Range(0.1f, 1f)][SerializeField] float _swipeDrawPart = 0.6f;

    [Header("Final flash")]
    [Tooltip("The last seconds of every warning turn white: 'it's coming NOW'.")]
    [SerializeField] float _finalFlashTime = 0.12f;
    [SerializeField] Color _finalFlashColor = Color.white;

    float _ringTime, _ringDur, _ringScale = 1f;
    Color _ringColor;
    float _aimTime, _aimDur, _aimLength, _aimWidthScale = 1f;
    Color _aimColor;
    Func<Vector2> _aimDir;
    bool _swipeMode;
    float _swipeDistance, _swipeWidth;

    void Awake() {
        if (_ring != null) { _ring.useWorldSpace = true; _ring.loop = true; _ring.positionCount = _ringSegments; _ring.enabled = false; }
        if (_aimLine != null) { _aimLine.useWorldSpace = true; _aimLine.positionCount = 2; _aimLine.enabled = false; }
    }

    public void Ring(float duration, Color color, float scale = 1f) {
        if (_ring == null || duration <= 0f) return;
        _ringDur = duration; _ringTime = 0f; _ringColor = color; _ringScale = scale;
        _ring.enabled = true;
        UpdateRing();
    }

    public void Aim(float duration, Color color, float length, Func<Vector2> dir, float widthScale = 1f) {
        if (_aimLine == null || duration <= 0f) return;
        _aimDur = duration; _aimTime = 0f; _aimColor = color; _aimLength = length; _aimDir = dir; _aimWidthScale = widthScale;
        _swipeMode = false;
        _aimLine.positionCount = 2;
        _aimLine.enabled = true;
        UpdateAim();
    }

    public void Swipe(float duration, Color color, Func<Vector2> dir, float distance, float width, float widthScale = 1f) {
        if (_aimLine == null || duration <= 0f) return;
        _aimDur = duration; _aimTime = 0f; _aimColor = color; _aimDir = dir; _aimWidthScale = widthScale;
        _swipeMode = true; _swipeDistance = distance; _swipeWidth = width;
        _aimLine.positionCount = Mathf.Max(2, _swipeSegments);
        _aimLine.enabled = true;
        UpdateAim();
    }

    public void Hide() {
        _ringDur = 0f; _aimDur = 0f;
        if (_ring != null) _ring.enabled = false;
        if (_aimLine != null) _aimLine.enabled = false;
    }

    void LateUpdate() {
        if (_ringDur > 0f) {
            _ringTime += Time.deltaTime;
            if (_ringTime >= _ringDur) { _ringDur = 0f; _ring.enabled = false; }
            else UpdateRing();
        }
        if (_aimDur > 0f) {
            _aimTime += Time.deltaTime;
            if (_aimTime >= _aimDur) { _aimDur = 0f; _aimLine.enabled = false; }
            else UpdateAim();
        }
    }

    Color WarnColor(Color c, float time, float dur) {
        if (dur - time <= _finalFlashTime) return _finalFlashColor;
        c.a *= Mathf.Lerp(0.5f, 1f, time / dur);
        return c;
    }

    void UpdateRing() {
        float t = Mathf.Clamp01(_ringTime / _ringDur);
        float r = Mathf.Lerp(_ringStartRadius, _ringEndRadius, t * t) * _ringScale;
        Vector3 c = transform.position;
        for (int i = 0; i < _ringSegments; i++) {
            float a = i * Mathf.PI * 2f / _ringSegments;
            _ring.SetPosition(i, c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
        }
        _ring.widthMultiplier = _ringWidth;
        Color col = WarnColor(_ringColor, _ringTime, _ringDur);
        _ring.startColor = _ring.endColor = col;
    }

    void UpdateAim() {
        Vector2 d = _aimDir != null ? _aimDir() : Vector2.right;
        if (d.sqrMagnitude < 0.0001f) d = Vector2.right;
        d.Normalize();
        if (_swipeMode) { UpdateSwipe(d); return; }
        Vector3 from = transform.position;
        _aimLine.SetPosition(0, from);
        _aimLine.SetPosition(1, from + (Vector3)(d * _aimLength));
        float t = Mathf.Clamp01(_aimTime / _aimDur);
        _aimLine.widthMultiplier = Mathf.Lerp(_aimStartWidth, _aimEndWidth, t) * _aimWidthScale;
        Color col = WarnColor(_aimColor, _aimTime, _aimDur);
        _aimLine.startColor = col;
        col.a *= 0.15f;
        _aimLine.endColor = col;
    }

    void UpdateSwipe(Vector2 d) {
        float t = Mathf.Clamp01(_aimTime / _aimDur);
        float drawn = Mathf.Clamp01(t / _swipeDrawPart);
        drawn = 1f - (1f - drawn) * (1f - drawn);
        Vector2 side = Vector2.Perpendicular(d);
        Vector2 centre = (Vector2)transform.position + d * _swipeDistance;
        int n = _aimLine.positionCount;
        for (int i = 0; i < n; i++) {
            float u = (i / (float)(n - 1)) * drawn;
            float s = u * 2f - 1f;
            Vector2 p = centre + side * (s * _swipeWidth * 0.5f) + d * ((1f - s * s) * _swipeCurve);
            _aimLine.SetPosition(i, p);
        }
        _aimLine.widthMultiplier = Mathf.Lerp(_aimStartWidth, _aimEndWidth, t) * _aimWidthScale;
        Color col = WarnColor(_aimColor, _aimTime, _aimDur);
        _aimLine.startColor = col;
        _aimLine.endColor = col;
    }
}
