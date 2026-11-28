using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour {
    [SerializeField] InputActionAsset _actions;
    [SerializeField] Slider _sfxSlider;
    [SerializeField] Slider _musicSlider;
    [SerializeField] Dropdown _resolutionDropdown;
    [SerializeField] Dropdown _windowModeDropdown;
    [SerializeField] Button _applyDisplayButton;
    [SerializeField] Button _resetKeysButton;
    [SerializeField] Button _backButton;
    [SerializeField] UnityEvent _onBack;

    List<Vector2Int> _resolutions = new();

    public UnityEvent OnBack => _onBack;

    void Awake() {
        if (_sfxSlider != null) _sfxSlider.onValueChanged.AddListener(v => GameSettings.Sfx = v);
        if (_musicSlider != null) _musicSlider.onValueChanged.AddListener(v => GameSettings.Music = v);
        if (_applyDisplayButton != null) _applyDisplayButton.onClick.AddListener(ApplyDisplay);
        if (_resetKeysButton != null) _resetKeysButton.onClick.AddListener(ResetKeys);
        if (_backButton != null) _backButton.onClick.AddListener(Back);
    }

    void OnEnable() {
        if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(GameSettings.Sfx);
        if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(GameSettings.Music);
        FillResolutions();
        FillWindowModes();
    }

    void FillResolutions() {
        if (_resolutionDropdown == null) return;
        _resolutions = GameSettings.Resolutions();
        _resolutionDropdown.ClearOptions();
        var names = new List<string>();
        int current = 0;
        for (int i = 0; i < _resolutions.Count; i++) {
            names.Add(_resolutions[i].x + " x " + _resolutions[i].y);
            if (_resolutions[i].x == Screen.width && _resolutions[i].y == Screen.height) current = i;
        }
        _resolutionDropdown.AddOptions(names);
        _resolutionDropdown.SetValueWithoutNotify(current);
    }

    void FillWindowModes() {
        if (_windowModeDropdown == null) return;
        _windowModeDropdown.ClearOptions();
        _windowModeDropdown.AddOptions(new List<string>(GameSettings.WindowModeNames));
        int idx = System.Array.IndexOf(GameSettings.WindowModes, Screen.fullScreenMode);
        _windowModeDropdown.SetValueWithoutNotify(Mathf.Max(0, idx));
    }

    public void ApplyDisplay() {
        Vector2Int size = new Vector2Int(Screen.width, Screen.height);
        if (_resolutionDropdown != null && _resolutions.Count > 0) size = _resolutions[Mathf.Clamp(_resolutionDropdown.value, 0, _resolutions.Count - 1)];
        FullScreenMode mode = Screen.fullScreenMode;
        if (_windowModeDropdown != null) mode = GameSettings.WindowModes[Mathf.Clamp(_windowModeDropdown.value, 0, GameSettings.WindowModes.Length - 1)];
        GameSettings.ApplyDisplay(size, mode);
    }

    public void ResetKeys() {
        GameSettings.ResetBindings(_actions);
        foreach (var row in GetComponentsInChildren<RebindRow>(true)) row.Refresh();
    }

    public void Back() {
        GameSettings.Save();
        _onBack?.Invoke();
    }
}
