using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class ScreenVignette : MonoBehaviour {
    [Tooltip("Seconds to fade in and out.")]
    [SerializeField] float _fade = 0.3f;
    [Range(0, 1)][SerializeField] float _maxAlpha = 1f;

    static ScreenVignette _instance;
    CanvasGroup _group;
    float _until;

    public static void Show(float duration) {
        if (_instance == null) return;
        _instance._until = Mathf.Max(_instance._until, Time.unscaledTime + duration);
    }

    void Awake() {
        _instance = this;
        _group = GetComponent<CanvasGroup>();
        _group.alpha = 0f;
        _group.blocksRaycasts = false;
        _group.interactable = false;
    }

    void OnDestroy() {
        if (_instance == this) _instance = null;
    }

    void Update() {
        float target = Time.unscaledTime < _until ? _maxAlpha : 0f;
        _group.alpha = Mathf.MoveTowards(_group.alpha, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, _fade));
    }
}
