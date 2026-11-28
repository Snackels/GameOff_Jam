using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class RebindRow : MonoBehaviour {
    [SerializeField] InputActionReference _action;
    [SerializeField] int _bindingIndex;
    [SerializeField] string _label = "Action";
    [SerializeField] Text _labelText;
    [SerializeField] Text _keyText;
    [SerializeField] Button _button;
    [SerializeField] string _waitingText = "...";

    [Header("Key Art")]
    [SerializeField] Image _keyImage;
    [SerializeField] Sprite _keySprite;
    [SerializeField] Sprite _mouseLeftSprite;
    [SerializeField] Sprite _mouseRightSprite;
    [SerializeField] float _keyHeight = 80f;
    [SerializeField] float _minKeyWidth = 80f;
    [SerializeField] float _widthPerChar = 26f;
    [SerializeField] float _keyPadding = 44f;
    [SerializeField] float _mouseWidth = 66f;

    InputActionRebindingExtensions.RebindingOperation _op;

    public static bool IsRebinding { get; private set; }

    void Awake() {
        if (_button != null) _button.onClick.AddListener(StartRebind);
    }

    void OnEnable() {
        Refresh();
    }

    void OnDisable() {
        Cancel();
    }

    public void Refresh() {
        if (_labelText != null) _labelText.text = _label;
        if (_action == null) return;
        var a = _action.action;
        if (_bindingIndex < 0 || _bindingIndex >= a.bindings.Count) { ShowKey("-"); return; }
        string path = a.bindings[_bindingIndex].effectivePath;
        if (path == "<Mouse>/leftButton" && _mouseLeftSprite != null) ShowMouse(_mouseLeftSprite);
        else if (path == "<Mouse>/rightButton" && _mouseRightSprite != null) ShowMouse(_mouseRightSprite);
        else ShowKey(a.GetBindingDisplayString(_bindingIndex));
    }

    void ShowKey(string text) {
        if (_keyText != null) {
            _keyText.enabled = true;
            _keyText.text = text;
        }
        if (_keyImage == null) return;
        _keyImage.sprite = _keySprite;
        _keyImage.type = Image.Type.Sliced;
        _keyImage.preserveAspect = false;
        float w = Mathf.Max(_minKeyWidth, text.Length * _widthPerChar + _keyPadding);
        _keyImage.rectTransform.sizeDelta = new Vector2(w, _keyHeight);
    }

    void ShowMouse(Sprite s) {
        if (_keyText != null) _keyText.enabled = false;
        if (_keyImage == null) return;
        _keyImage.sprite = s;
        _keyImage.type = Image.Type.Simple;
        _keyImage.preserveAspect = true;
        _keyImage.rectTransform.sizeDelta = new Vector2(_mouseWidth, _keyHeight);
    }

    public void StartRebind() {
        if (_action == null || IsRebinding) return;
        var a = _action.action;
        bool wasEnabled = a.enabled;
        a.Disable();
        IsRebinding = true;
        ShowKey(_waitingText);

        _op = a.PerformInteractiveRebinding(_bindingIndex)
            .WithControlsExcluding("<Pointer>/position")
            .WithControlsExcluding("<Pointer>/delta")
            .WithControlsExcluding("<Mouse>/scroll")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnMatchWaitForAnother(0.1f)
            .OnComplete(o => Finish(a, wasEnabled, true))
            .OnCancel(o => Finish(a, wasEnabled, false))
            .Start();
    }

    void Finish(InputAction a, bool wasEnabled, bool save) {
        _op?.Dispose();
        _op = null;
        if (wasEnabled) a.Enable();
        if (save) GameSettings.SaveBindings(a.actionMap.asset);
        Refresh();
        if (isActiveAndEnabled) StartCoroutine(ClearFlagNextFrame());
        else IsRebinding = false;
    }

    System.Collections.IEnumerator ClearFlagNextFrame() {
        yield return null;
        IsRebinding = false;
    }

    void Cancel() {
        if (_op == null) return;
        _op.Cancel();
        _op?.Dispose();
        _op = null;
        IsRebinding = false;
    }
}
