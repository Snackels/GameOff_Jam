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

    Camera _cam;
    Vector3 _pos;
    Vector3 _vel;

    void Awake() {
        _cam = GetComponent<Camera>();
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
        _pos = Vector3.SmoothDamp(_pos, Desired(), ref _vel, _smoothTime);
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
