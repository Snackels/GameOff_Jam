using System;
using UnityEngine;

public class Sfx : MonoBehaviour {
    [Serializable]
    public class Entry {
        public string Key;
        public AudioClip[] Clips;
        [Range(0f, 2f)] public float Volume = 1f;
        public Vector2 Pitch = new Vector2(0.92f, 1.08f);
        public float Cooldown = 0.03f;
        [NonSerialized] public float LastTime = -99f;
        [NonSerialized] public int LastIndex = -1;
    }

    static Sfx _instance;

    [SerializeField] AudioSource[] _voices;
    [SerializeField] Entry[] _sounds;

    int _next;

    void Awake() {
        _instance = this;
        foreach (var v in _voices) { v.playOnAwake = false; v.loop = false; v.spatialBlend = 0f; }
    }

    void OnDestroy() {
        if (_instance == this) _instance = null;
    }

    public static void Play(string key, float volume = 1f) {
        if (_instance != null) _instance.PlayKey(key, volume);
    }

    void PlayKey(string key, float volume) {
        if (_voices == null || _voices.Length == 0 || _sounds == null) return;
        foreach (var e in _sounds) {
            if (e.Key != key) continue;
            if (e.Clips == null || e.Clips.Length == 0) return;
            if (Time.unscaledTime - e.LastTime < e.Cooldown) return;
            int i = UnityEngine.Random.Range(0, e.Clips.Length);
            if (e.Clips.Length > 1 && i == e.LastIndex) i = (i + 1) % e.Clips.Length;
            var clip = e.Clips[i];
            if (clip == null) return;
            e.LastTime = Time.unscaledTime;
            e.LastIndex = i;
            var v = _voices[_next];
            _next = (_next + 1) % _voices.Length;
            v.Stop();
            v.pitch = UnityEngine.Random.Range(e.Pitch.x, e.Pitch.y);
            v.PlayOneShot(clip, e.Volume * volume);
            return;
        }
    }
}
