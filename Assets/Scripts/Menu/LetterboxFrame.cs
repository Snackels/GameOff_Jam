using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class LetterboxFrame : MonoBehaviour {
    [SerializeField] Vector2 _aspect = new Vector2(16f, 9f);

    RectTransform _rt;
    int _lastW, _lastH;

    void OnEnable() {
        _rt = GetComponent<RectTransform>();
        Apply();
    }

    void Update() {
        if (Screen.width != _lastW || Screen.height != _lastH) Apply();
    }

    void Apply() {
        if (_rt == null) return;
        _lastW = Screen.width;
        _lastH = Screen.height;
        Rect r = AspectRatioCamera.FitRect(_aspect);
        _rt.anchorMin = new Vector2(r.xMin, r.yMin);
        _rt.anchorMax = new Vector2(r.xMax, r.yMax);
        _rt.offsetMin = Vector2.zero;
        _rt.offsetMax = Vector2.zero;
    }
}
