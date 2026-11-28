using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTransition : MonoBehaviour {
    [SerializeField] Image _iris;
    [SerializeField] float _closeTime = 0.8f;
    [SerializeField] float _focusRadius = 0.13f;
    [SerializeField] float _holdTime = 0.35f;
    [SerializeField] float _popTime = 0.12f;
    [SerializeField] float _openTime = 0.8f;
    [SerializeField] bool _openOnStart = true;

    static SceneTransition I;
    Material _mat;
    bool _busy;

    static float Aspect => (float)Screen.width / Mathf.Max(1, Screen.height);
    static float MaxRadius => Mathf.Sqrt(Aspect * Aspect + 1f) + 0.05f;

    void Awake() {
        if (I != null && I != this) {
            Destroy(gameObject);
            return;
        }
        I = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        _mat = new Material(_iris.material);
        _iris.material = _mat;
        Set(_openOnStart ? 0f : MaxRadius, new Vector2(0.5f, 0.5f));
    }

    void Start() {
        if (_openOnStart) StartCoroutine(OpenRoutine());
    }

    void OnDestroy() {
        if (I == this) I = null;
    }

    public static void Go(string scene, Vector3 worldFocus) {
        if (I == null) {
            SceneManager.LoadScene(scene);
            return;
        }
        if (I._busy) return;
        I.StartCoroutine(I.Run(scene, worldFocus));
    }

    IEnumerator Run(string scene, Vector3 focus) {
        _busy = true;
        Vector2 c = Viewport(focus);
        yield return Animate(c, MaxRadius, _focusRadius, _closeTime, true);
        yield return new WaitForSecondsRealtime(_holdTime);
        yield return Animate(c, _focusRadius, 0f, _popTime, true);
        var op = SceneManager.LoadSceneAsync(scene);
        while (!op.isDone) yield return null;
        yield return null;
        yield return OpenRoutine();
        _busy = false;
    }

    IEnumerator OpenRoutine() {
        _busy = true;
        Vector2 c = new Vector2(0.5f, 0.5f);
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) c = Viewport(pc.transform.position);
        Set(0f, c);
        yield return new WaitForSecondsRealtime(0.2f);
        yield return Animate(c, 0f, _focusRadius, _popTime, false);
        yield return new WaitForSecondsRealtime(_holdTime);
        yield return Animate(c, _focusRadius, MaxRadius, _openTime, false);
        _busy = false;
    }

    IEnumerator Animate(Vector2 c, float from, float to, float time, bool easeIn) {
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime) {
            float k = t / time;
            k = easeIn ? k * k : 1f - (1f - k) * (1f - k);
            Set(Mathf.Lerp(from, to, k), c);
            yield return null;
        }
        Set(to, c);
    }

    Vector2 Viewport(Vector3 world) {
        var cam = Camera.main;
        if (cam == null) return new Vector2(0.5f, 0.5f);
        Vector3 v = cam.WorldToViewportPoint(world + Vector3.up * 0.4f);
        return new Vector2(Mathf.Clamp01(v.x), Mathf.Clamp01(v.y));
    }

    void Set(float radius, Vector2 center) {
        _iris.enabled = radius < MaxRadius - 0.01f;
        _mat.SetVector("_Center", center);
        _mat.SetFloat("_Radius", radius);
        _mat.SetFloat("_Aspect", Aspect);
    }
}
