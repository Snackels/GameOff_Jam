using System;
using UnityEngine;

[Serializable]
public class BossClip {
    public string name;
    public Sprite[] frames;
    [Tooltip("Milliseconds for each frame (same count as Frames). Make a frame longer to hold that pose.")]
    public float[] frameMs;
    public bool loop;
}

public class BossSpriteAnimator : MonoBehaviour {
    [SerializeField] SpriteRenderer _target;
    [Tooltip("Plays the looping clips (Idle, Run, Die). Turned off while a hand-timed attack plays.")]
    [SerializeField] Animator _animator;
    [Tooltip("Global speed of the hand-timed attacks (1 = as written in Frame Ms). Lower it to check timings in slow motion.")]
    [SerializeField] float _speed = 1f;
    [Tooltip("Hand-timed attacks: every frame has its own time, and strike frames are read from here.")]
    [SerializeField] BossClip[] _clips;

    [Header("Debug")]
    [Tooltip("Read only: what is playing right now.")]
    [SerializeField] string _now;
    [Tooltip("Right-click this component > Play Debug Clip (in Play mode) to watch one clip.")]
    [SerializeField] string _debugClip = "Combo";

    BossClip _clip;
    string _state;
    int _frame;
    float _t;
    bool _done;
    float _clipSpeed = 1f;

    public event Action<string, int> FrameEntered;

    public string Current => _clip != null ? _clip.name : _state;
    public int Frame => _frame;
    public bool Done => _done;
    public bool PlayingFrames => _clip != null;
    public float EffectiveSpeed => Mathf.Max(0.01f, _speed * _clipSpeed);

    void Awake() {
        if (_target == null) _target = GetComponent<SpriteRenderer>();
        if (_animator == null) _animator = GetComponent<Animator>();
    }

    public void PlayState(string state, bool restart = false) {
        if (!restart && _clip == null && _state == state) return;
        _clip = null;
        _state = state;
        _done = false;
        if (_animator != null) {
            _animator.enabled = true;
            _animator.Play(state, 0, 0f);
        }
        _now = state + " (Animator)";
    }

    public void PlayFrames(string name, bool restart = false, int startFrame = 0, float speed = 1f) {
        if (!restart && _clip != null && _clip.name == name) return;
        var c = Get(name);
        if (c == null || c.frames == null || c.frames.Length == 0) {
            Debug.LogWarning($"BossSpriteAnimator: no clip '{name}'", this);
            return;
        }
        if (_animator != null) _animator.enabled = false;
        _clip = c;
        _state = null;
        _done = false;
        _clipSpeed = Mathf.Max(0.01f, speed);
        ShowFrame(Mathf.Clamp(startFrame, 0, c.frames.Length - 1));
    }

    public void ShowStill(string name, int frame) {
        var c = Get(name);
        if (c == null || c.frames == null || c.frames.Length == 0) return;
        if (_animator != null) _animator.enabled = false;
        _clip = c;
        _state = null;
        _frame = Mathf.Clamp(frame, 0, c.frames.Length - 1);
        _t = 0f;
        _done = true;
        if (_target != null) _target.sprite = c.frames[_frame];
        _now = c.name + " [" + _frame + "] (held)";
    }

    public float FrameSeconds(string name, int from, int to) {
        var c = Get(name);
        if (c == null) return 0f;
        float s = 0f;
        for (int i = Mathf.Max(0, from); i <= to && i < c.frames.Length; i++) s += FrameSec(c, i);
        return s / EffectiveSpeed;
    }

    public BossClip Get(string name) {
        if (_clips == null) return null;
        foreach (var c in _clips) if (c.name == name) return c;
        return null;
    }

    public float Length(string name) {
        var c = Get(name);
        if (c == null) return 0f;
        float s = 0f;
        for (int i = 0; i < c.frames.Length; i++) s += FrameSec(c, i);
        return s / EffectiveSpeed;
    }

    void Update() {
        if (_clip == null || _done) return;
        _t += Time.deltaTime * EffectiveSpeed;
        while (_clip != null && !_done && _t >= FrameSec(_clip, _frame)) {
            _t -= FrameSec(_clip, _frame);
            int next = _frame + 1;
            if (next >= _clip.frames.Length) {
                if (_clip.loop) next = 0;
                else { _done = true; _t = 0f; return; }
            }
            ShowFrame(next, true);
        }
    }

    void ShowFrame(int i, bool keepTime = false) {
        _frame = i;
        if (!keepTime) _t = 0f;
        if (_target != null) _target.sprite = _clip.frames[i];
        _now = _clip.name + " [" + i + "]";
        FrameEntered?.Invoke(_clip.name, i);
    }

    static float FrameSec(BossClip c, int i) {
        float ms = (c.frameMs != null && i < c.frameMs.Length && c.frameMs[i] > 0f) ? c.frameMs[i] : 111f;
        return ms / 1000f;
    }

    [ContextMenu("Play Debug Clip")]
    void PlayDebugClip() {
        if (!Application.isPlaying) { Debug.Log("Enter Play mode first."); return; }
        if (Get(_debugClip) != null) PlayFrames(_debugClip, true);
        else PlayState(_debugClip, true);
    }
}
