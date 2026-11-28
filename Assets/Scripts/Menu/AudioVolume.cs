using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class AudioVolume : MonoBehaviour {
    public enum Channel { Sfx, Music }

    [SerializeField] Channel _channel = Channel.Sfx;
    [SerializeField, Range(0f, 1f)] float _baseVolume = 1f;

    AudioSource _source;
    float _fade = 1f;

    public float Fade {
        get => _fade;
        set { _fade = value; if (_source != null) Apply(); }
    }

    void Awake() {
        _source = GetComponent<AudioSource>();
        Apply();
    }

    void OnEnable() {
        GameSettings.Changed += Apply;
        Apply();
    }

    void OnDisable() {
        GameSettings.Changed -= Apply;
    }

    void Apply() {
        float v = _channel == Channel.Music ? GameSettings.Music : GameSettings.Sfx;
        _source.volume = _baseVolume * v * _fade;
    }
}
