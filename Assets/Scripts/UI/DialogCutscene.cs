using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[Serializable]
public class DialogLine {
    public string speaker = "The Mob Boss";
    public Sprite portrait;
    [TextArea(2, 4)] public string text;
}

public class DialogCutscene : MonoBehaviour {
    [Tooltip("Name for this cutscene. It plays once per new game.")]
    [SerializeField] string _id = "Intro";
    [Tooltip("Plays by itself when the scene starts (not when continuing from a checkpoint).")]
    [SerializeField] bool _playOnStart = true;
    [SerializeField] float _startDelay = 0.8f;
    [Tooltip("Plays this many seconds after this health dies (for example the boss). Leave empty to not use.")]
    [SerializeField] Health _playWhenDies;
    [SerializeField] float _afterDeathDelay = 2.5f;
    [Tooltip("Scene loaded when the dialog ends. Leave empty to keep playing.")]
    [SerializeField] string _loadSceneAfter;
    [SerializeField] DialogLine[] _lines;

    [Header("UI")]
    [SerializeField] GameObject _panel;
    [SerializeField] Image _portrait;
    [SerializeField] Text _speaker;
    [SerializeField] Text _body;
    [SerializeField] GameObject _nextHint;
    [Tooltip("Letters per second for the typing effect.")]
    [SerializeField] float _typeSpeed = 45f;

    static readonly HashSet<string> Played = new HashSet<string>();

    public static bool Playing { get; private set; }

    public static void ResetPlayed() => Played.Clear();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() {
        Played.Clear();
        Playing = false;
    }

    void Awake() {
        if (_panel != null) _panel.SetActive(false);
        if (_playWhenDies != null) _playWhenDies.Died += () => StartCoroutine(PlayAfterDeath());
    }

    IEnumerator PlayAfterDeath() {
        yield return new WaitForSecondsRealtime(_afterDeathDelay);
        Play();
    }

    void Start() {
        if (_playOnStart && _playWhenDies == null && !SaveGame.Resume && !Played.Contains(_id)) StartCoroutine(Run());
    }

    public void Play() {
        if (!Playing) StartCoroutine(Run());
    }

    IEnumerator Run() {
        Played.Add(_id);
        Playing = true;
        var pc = FindFirstObjectByType<PlayerController>();
        var combat = pc != null ? pc.GetComponent<PlayerCombat>() : null;
        if (pc != null) pc.enabled = false;
        if (combat != null) combat.enabled = false;
        yield return new WaitForSeconds(_startDelay);
        float oldScale = Time.timeScale;
        Time.timeScale = 0f;
        if (_panel != null) _panel.SetActive(true);

        foreach (var line in _lines) {
            if (_speaker != null) _speaker.text = line.speaker;
            if (_portrait != null) {
                _portrait.enabled = line.portrait != null;
                if (line.portrait != null) _portrait.sprite = line.portrait;
            }
            if (_nextHint != null) _nextHint.SetActive(false);
            yield return null;
            float shown = 0f;
            while (shown < line.text.Length) {
                if (NextPressed()) { shown = line.text.Length; yield return null; break; }
                shown += Time.unscaledDeltaTime * _typeSpeed;
                int len = Mathf.Min(line.text.Length, (int)shown);
                if (len > _body.text.Length && len % 2 == 0 && line.text[len - 1] != ' ') Sfx.Play("Talk");
                _body.text = line.text.Substring(0, len);
                yield return null;
            }
            _body.text = line.text;
            if (_nextHint != null) _nextHint.SetActive(true);
            while (!NextPressed()) yield return null;
            yield return null;
        }

        if (_panel != null) _panel.SetActive(false);
        Time.timeScale = oldScale <= 0f ? 1f : oldScale;
        if (pc != null) pc.enabled = true;
        if (combat != null) combat.enabled = true;
        Playing = false;
        if (_loadSceneAfter == "MainMenu") MainMenu.ShowCreditsOnLoad = true;
        if (!string.IsNullOrEmpty(_loadSceneAfter)) SceneTransition.Go(_loadSceneAfter, Vector3.zero);
    }

    static bool NextPressed() {
        if (PauseMenu.IsPaused) return false;
        var k = Keyboard.current;
        if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)) return true;
        var m = Mouse.current;
        if (m != null && m.leftButton.wasPressedThisFrame) return true;
        var g = Gamepad.current;
        return g != null && g.buttonSouth.wasPressedThisFrame;
    }
}
