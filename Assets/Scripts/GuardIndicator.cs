using UnityEngine;

// Draws a curved arc of a rounded-square ring around the player showing the
// quadrant the parry actually blocks. Put it on the Player (or a child).
[RequireComponent(typeof(LineRenderer))]
public class GuardIndicator : MonoBehaviour {
    [SerializeField] PlayerController _player;
    [SerializeField] PlayerCombat _combat;

    [Header("Shape")]
    [SerializeField] Vector2 _centerOffset = new Vector2(0f, 0.35f);   // body center above the feet pivot
    [SerializeField] float _radius = 0.55f;
    [Tooltip("2 = circle, 4-6 = rounded square, higher = sharper corners")]
    [SerializeField] float _squareness = 2f;
    [SerializeField] int _segments = 24;
    [SerializeField] float _width = 0.04f;

    [Header("Colors")]
    [SerializeField] Color _guardColor = new Color(1f, 1f, 1f, 0.6f);
    [SerializeField] Color _shiftColor = new Color(0.55f, 0.9f, 1f, 0.9f);
    [SerializeField] int _sortingOrder = 50;

    [Header("Debug")]
    [Tooltip("Always draw the ring toward Debug Dir (for checking the shape without parrying).")]
    [SerializeField] bool _debugAlwaysShow;
    [SerializeField] Vector2 _debugDir = new Vector2(1, 1);

    LineRenderer _line;

    void Awake() {
        if (_player == null) _player = GetComponentInParent<PlayerController>();
        if (_player == null) _player = FindFirstObjectByType<PlayerController>();
        if (_combat == null) _combat = GetComponentInParent<PlayerCombat>();
        if (_combat == null) _combat = FindFirstObjectByType<PlayerCombat>();

        _line = GetComponent<LineRenderer>();
        _line.useWorldSpace = true;
        _line.positionCount = _segments + 1;
        _line.startWidth = _line.endWidth = _width;
        _line.numCapVertices = 4;
        _line.sortingOrder = _sortingOrder;
        if (_line.sharedMaterial == null) {
            Shader sh = Shader.Find("Sprites/Default");
            if (sh != null) _line.sharedMaterial = new Material(sh);
        }
        _line.enabled = false;
    }

    void LateUpdate() {
        bool show = _player.IsGuarding || _debugAlwaysShow;
        _line.enabled = show;
        if (!show) return;

        Color c = _player.IsShiftCharged ? _shiftColor : _guardColor;
        _line.startColor = _line.endColor = c;

        Vector2 dir = _player.IsGuarding ? _combat.GuardDir : _debugDir.normalized;
        float mid = Mathf.Atan2(dir.y, dir.x);
        float half = _combat.GuardHalfAngle * Mathf.Deg2Rad;
        Vector2 center = (Vector2)transform.position + _centerOffset;

        for (int i = 0; i <= _segments; i++) {
            float a = mid - half + 2f * half * i / _segments;
            float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            // superellipse: r = 1 / (|cos|^n + |sin|^n)^(1/n)
            float r = Mathf.Pow(Mathf.Pow(Mathf.Abs(cos), _squareness) + Mathf.Pow(Mathf.Abs(sin), _squareness), -1f / _squareness);
            _line.SetPosition(i, center + new Vector2(cos, sin) * (r * _radius));
        }
    }
}
