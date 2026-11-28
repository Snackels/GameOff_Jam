using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DeathScreen : MonoBehaviour {
    [SerializeField] CanvasGroup _group;
    [SerializeField] float _fadeTime = 0.8f;
    [SerializeField] string _mainMenuScene = "MainMenu";

    public static bool Showing { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Showing = false;

    void Awake() {
        Showing = false;
        Prepare();
    }

    void Prepare() {
        if (_group == null) _group = GetComponent<CanvasGroup>();
        if (_group == null) return;
        _group.alpha = 0f;
        _group.interactable = false;
        _group.blocksRaycasts = false;
    }

    public void Show() {
        gameObject.SetActive(true);
        Showing = true;
        Sfx.Play("DeathScreen");
        Prepare();
        StartCoroutine(Fade());
    }

    IEnumerator Fade() {
        for (float t = 0f; t < _fadeTime; t += Time.unscaledDeltaTime) {
            _group.alpha = t / _fadeTime;
            yield return null;
        }
        _group.alpha = 1f;
        _group.interactable = true;
        _group.blocksRaycasts = true;
    }

    public void Retry() {
        if (!_group.interactable) return;
        _group.interactable = false;
        string scene = SceneManager.GetActiveScene().name;
        SaveGame.Resume = SaveGame.Scene == scene;
        Time.timeScale = 1f;
        SceneTransition.Go(scene, Vector3.zero);
    }

    public void MainMenu() {
        if (!_group.interactable) return;
        _group.interactable = false;
        Time.timeScale = 1f;
        SceneTransition.Go(_mainMenuScene, Vector3.zero);
    }
}
