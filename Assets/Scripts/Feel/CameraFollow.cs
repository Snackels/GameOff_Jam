using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public class CameraFollow : MonoBehaviour {
    [SerializeField] Transform _target;
    [SerializeField] Vector2 _targetOffset = new Vector2(0f, 0.35f);

    [Header("Mouse lean")]
    [Tooltip("0 = ignore mouse, 0.5 = halfway to the cursor.")]
    [Range(0f, 0.6f)][SerializeField] float _leanAmount = 0.25f;
    [Tooltip("Furthest the camera can lean away from the player (world units).")]
    [SerializeField] float _maxLean = 2f;

    [Header("Smoothing")]
    [Tooltip("Seconds to catch up. Lower = snappier.")]
    [SerializeField] float _smoothTime = 0.12f;

    [Header("Focus (boss scream etc.)")]
    [Tooltip("How far the camera slides toward the focus target (0 = stays on you, 1 = centred on it).")]
    [Range(0f, 1f)][SerializeField] float _focusPull = 0.6f;
    [Tooltip("Seconds to blend into and out of the focus.")]
    [SerializeField] float _focusBlend = 0.25f;

    static CameraFollow _instance;
    Camera _cam;
    Vector3 _pos;
    Vector3 _vel;
    float _baseSize;
    Transform _focus;
    Vector2 _focusOffset;
    float _focusZoom = 1f;
    float _focusUntil;
    float _focusWeight;

    public static void Focus(Transform target, Vector2 offset, float zoom, float duration) {
        if (_instance == null || target == null) return;
        _instance._focus = target;
        _instance._focusOffset = offset;
        _instance._focusZoom = zoom;
        _instance._focusUntil = Time.unscaledTime + duration;
    }

    void Awake() {
        _instance = this;
        _cam = GetComponent<Camera>();
        if (_cam != null) _baseSize = _cam.orthographicSize;
        if (_target == null) {
            GameObject p = GameObject.Find("Player");
            if (p != null) _target = p.transform;
        }
    }

    void Start() {
        _pos = Desired();
        Apply();
    }

    void LateUpdate() {
        if (_target == null) return;
        bool focusing = _focus != null && Time.unscaledTime < _focusUntil;
        _focusWeight = Mathf.MoveTowards(_focusWeight, focusing ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, _focusBlend));
        Vector3 desired = Desired();
        if (_focusWeight > 0f && _focus != null) {
            Vector3 f = _focus.position + (Vector3)_focusOffset;
            f.z = desired.z;
            desired = Vector3.Lerp(desired, f, _focusWeight * _focusPull);
        }
        if (_cam != null && _baseSize > 0f) _cam.orthographicSize = Mathf.Lerp(_baseSize, _baseSize * _focusZoom, _focusWeight);
        _pos = Vector3.SmoothDamp(_pos, desired, ref _vel, _smoothTime);
        Apply();
    }

    Vector3 Desired() {
        Vector3 focus = _target.position + (Vector3)_targetOffset;
        Vector2 lean = Vector2.zero;
        if (Mouse.current != null && _cam != null) {
            Vector3 m = Mouse.current.position.ReadValue();
            m.z = -_cam.transform.position.z;
            Vector3 mouseWorld = _cam.ScreenToWorldPoint(m) - GameFeel.ShakeOffset;
            lean = Vector2.ClampMagnitude((Vector2)(mouseWorld - focus) * _leanAmount, _maxLean);
        }
        return new Vector3(focus.x + lean.x, focus.y + lean.y, transform.position.z);
    }

    void Apply() {
        transform.position = _pos + GameFeel.ShakeOffset;
    }
}
