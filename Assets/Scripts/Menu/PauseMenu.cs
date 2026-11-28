using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour {
    [SerializeField] InputActionAsset _actions;
    [SerializeField] string _gameplayMap = "Player";
    [SerializeField] InputAction _pauseKey = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
    [SerializeField] GameObject _root;
    [SerializeField] GameObject _pausePanel;
    [SerializeField] GameObject _settingsPanel;
    [SerializeField] string _mainMenuScene = "MainMenu";

    public static bool IsPaused { get; private set; }

    float _savedTimeScale = 1f;

    void Awake() {
        GameSettings.LoadBindings(_actions);
        if (_root != null) _root.SetActive(false);
    }

    void OnEnable() {
        _pauseKey.Enable();
    }

    void OnDisable() {
        _pauseKey.Disable();
    }

    void OnDestroy() {
        if (IsPaused) {
            IsPaused = false;
            Time.timeScale = 1f;
        }
    }

    void Update() {
        if (!_pauseKey.WasPressedThisFrame() || RebindRow.IsRebinding) return;
        if (!IsPaused) Pause();
        else if (_settingsPanel != null && _settingsPanel.activeSelf) CloseSettings();
        else Resume();
    }

    public void Pause() {
        if (IsPaused) return;
        IsPaused = true;
        _savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        var map = _actions != null ? _actions.FindActionMap(_gameplayMap) : null;
        map?.Disable();
        if (_root != null) _root.SetActive(true);
        if (_pausePanel != null) _pausePanel.SetActive(true);
        if (_settingsPanel != null) _settingsPanel.SetActive(false);
    }

    public void Resume() {
        if (!IsPaused) return;
        IsPaused = false;
        if (_root != null) _root.SetActive(false);
        Time.timeScale = _savedTimeScale;
        var map = _actions != null ? _actions.FindActionMap(_gameplayMap) : null;
        map?.Enable();
    }

    public void OpenSettings() {
        if (_pausePanel != null) _pausePanel.SetActive(false);
        if (_settingsPanel != null) _settingsPanel.SetActive(true);
    }

    public void CloseSettings() {
        if (_settingsPanel != null) _settingsPanel.SetActive(false);
        if (_pausePanel != null) _pausePanel.SetActive(true);
    }

    public void GoToMainMenu() {
        IsPaused = false;
        Time.timeScale = 1f;
        var map = _actions != null ? _actions.FindActionMap(_gameplayMap) : null;
        map?.Enable();
        SceneManager.LoadScene(_mainMenuScene);
    }

    public void Quit() {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
