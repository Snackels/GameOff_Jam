using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour {
    [SerializeField] InputActionAsset _actions;
    [SerializeField] string _firstScene = "Town";
    [SerializeField] GameObject _mainPanel;
    [SerializeField] GameObject _settingsPanel;
    [SerializeField] GameObject _creditsPanel;
    [Tooltip("Continue button. Hidden when there is no checkpoint saved.")]
    [SerializeField] GameObject _continueButton;

    public static bool ShowCreditsOnLoad;

    void Awake() {
        GameSettings.LoadBindings(_actions);
        Time.timeScale = 1f;
        if (_continueButton != null) _continueButton.SetActive(SaveGame.HasSave);
        if (ShowCreditsOnLoad) ShowCredits();
        else ShowMain();
        ShowCreditsOnLoad = false;
    }

    void Update() {
        if (RebindRow.IsRebinding || Keyboard.current == null) return;
        if (Keyboard.current.escapeKey.wasPressedThisFrame) ShowMain();
    }

    public void Play() {
        SaveGame.Clear();
        SaveGame.Resume = false;
        DialogCutscene.ResetPlayed();
        SceneTransition.Go(_firstScene, Vector3.zero);
    }

    public void Continue() => SaveGame.Continue();

    public void ShowMain() => Show(_mainPanel);
    public void ShowSettings() => Show(_settingsPanel);
    public void ShowCredits() => Show(_creditsPanel);

    void Show(GameObject panel) {
        if (_mainPanel != null) _mainPanel.SetActive(panel == _mainPanel);
        if (_settingsPanel != null) _settingsPanel.SetActive(panel == _settingsPanel);
        if (_creditsPanel != null) _creditsPanel.SetActive(panel == _creditsPanel);
    }

    public void Exit() {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
