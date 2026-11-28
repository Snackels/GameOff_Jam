using System;
using System.Collections;
using UnityEngine;

public class MusicDirector : MonoBehaviour {
    [Serializable]
    public class Track {
        public AudioClip Intro;
        public float IntroLength;
        public AudioClip Loop;
        public bool Valid => Loop != null || Intro != null;
    }

    [SerializeField] AudioVolume[] _sources = new AudioVolume[4];
    [SerializeField] Track _calm;
    [SerializeField] Track _combat;
    [SerializeField] Track _boss;
    [SerializeField] Track _bossPhase2;
    [SerializeField] float _combatRange = 12f;
    [SerializeField] float _calmDelay = 4f;
    [SerializeField] float _fadeTime = 1.5f;
    [SerializeField] float _phase2FadeTime = 0.5f;
    [SerializeField] float _afterBossSilence = 4f;

    Track _current;
    bool _started;
    int _layer;
    float[] _fade = new float[2];
    Coroutine _routine;
    EnemyBoss _boss2;
    bool _hadBoss;
    float _bossDeadAt = -1f;
    Transform _player;
    float _combatLeft;
    float _scanLeft;
    bool _enemyNear;

    void Start() {
        _boss2 = FindFirstObjectByType<EnemyBoss>();
        _hadBoss = _boss2 != null;
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) _player = pc.transform;
        foreach (var s in _sources) { s.Fade = 0f; var a = s.GetComponent<AudioSource>(); a.playOnAwake = false; a.Stop(); }
    }

    void Update() {
        Track want = Desired();
        if (!_started || want != _current) {
            _started = true;
            Switch(want, want == _bossPhase2 ? _phase2FadeTime : _fadeTime);
        }
    }

    Track Desired() {
        if (_hadBoss) {
            if (_boss2 == null || _boss2.Dead) {
                if (_bossDeadAt < 0f) _bossDeadAt = Time.unscaledTime;
                return Time.unscaledTime - _bossDeadAt < _afterBossSilence ? null : Pick(_calm);
            }
            if (_boss2.InCombat) return _boss2.InPhase2 && _bossPhase2.Valid ? _bossPhase2 : Pick(_boss);
        }
        _scanLeft -= Time.unscaledDeltaTime;
        if (_scanLeft <= 0f) { _scanLeft = 0.25f; _enemyNear = EnemyNear(); }
        if (_enemyNear) _combatLeft = _calmDelay; else _combatLeft -= Time.unscaledDeltaTime;
        return _combatLeft > 0f && _combat.Valid ? _combat : Pick(_calm);
    }

    Track Pick(Track t) => t != null && t.Valid ? t : null;

    bool EnemyNear() {
        if (_player == null) return false;
        foreach (var e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None)) {
            if (e == _boss2 || !e.InCombat) continue;
            if (((Vector2)(e.transform.position - _player.position)).sqrMagnitude <= _combatRange * _combatRange) return true;
        }
        return false;
    }

    void Switch(Track t, float fade) {
        _current = t;
        int old = _layer;
        _layer = 1 - _layer;
        var a = Src(_layer, 0);
        var b = Src(_layer, 1);
        a.Stop();
        b.Stop();
        _fade[_layer] = 0f;
        Apply(_layer);
        if (t != null) {
            double at = AudioSettings.dspTime + 0.1;
            if (t.Intro != null) {
                a.clip = t.Intro;
                a.loop = t.Loop == null;
                a.PlayScheduled(at);
                if (t.Loop != null) {
                    b.clip = t.Loop;
                    b.loop = true;
                    b.PlayScheduled(at + t.IntroLength);
                }
            }
            else {
                a.clip = t.Loop;
                a.loop = true;
                a.PlayScheduled(at);
            }
        }
        if (_routine != null) StopCoroutine(_routine);
        _routine = StartCoroutine(Crossfade(old, t != null ? _layer : -1, fade));
    }

    IEnumerator Crossfade(int outLayer, int inLayer, float time) {
        float startOut = _fade[outLayer];
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime) {
            float k = t / time;
            _fade[outLayer] = Mathf.Lerp(startOut, 0f, k);
            if (inLayer >= 0) _fade[inLayer] = k;
            Apply(outLayer);
            if (inLayer >= 0) Apply(inLayer);
            yield return null;
        }
        _fade[outLayer] = 0f;
        Apply(outLayer);
        Src(outLayer, 0).Stop();
        Src(outLayer, 1).Stop();
        if (inLayer >= 0) { _fade[inLayer] = 1f; Apply(inLayer); }
        _routine = null;
    }

    AudioSource Src(int layer, int i) => _sources[layer * 2 + i].GetComponent<AudioSource>();

    void Apply(int layer) {
        _sources[layer * 2].Fade = _fade[layer];
        _sources[layer * 2 + 1].Fade = _fade[layer];
    }
}
