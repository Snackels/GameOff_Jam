using UnityEngine;

[RequireComponent(typeof(Camera))]
public class AspectRatioCamera : MonoBehaviour {
    [SerializeField] Vector2 _aspect = new Vector2(16f, 9f);
    [SerializeField] Camera _barsCamera;
    [SerializeField] Color _barsColor = Color.black;

    Camera _cam;
    int _lastW, _lastH;

    public static Rect FitRect(Vector2 aspect) {
        float target = aspect.x / aspect.y;
        float screen = (float)Screen.width / Mathf.Max(1, Screen.height);
        if (screen > target) {
            float w = target / screen;
            return new Rect((1f - w) * 0.5f, 0f, w, 1f);
        }
        float h = screen / target;
        return new Rect(0f, (1f - h) * 0.5f, 1f, h);
    }

    void Awake() {
        _cam = GetComponent<Camera>();
        if (_barsCamera != null) {
            _barsCamera.clearFlags = CameraClearFlags.SolidColor;
            _barsCamera.backgroundColor = _barsColor;
            _barsCamera.cullingMask = 0;
            _barsCamera.depth = _cam.depth - 10f;
            _barsCamera.rect = new Rect(0f, 0f, 1f, 1f);
        }
        Apply();
    }

    void Update() {
        if (Screen.width != _lastW || Screen.height != _lastH) Apply();
    }

    void Apply() {
        _lastW = Screen.width;
        _lastH = Screen.height;
        _cam.rect = FitRect(_aspect);
    }
}
