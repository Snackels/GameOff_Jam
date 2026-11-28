using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public static class GameSettings {
    const string SfxKey = "settings_sfx";
    const string MusicKey = "settings_music";
    const string BindingsKey = "settings_bindings";

    public static event Action Changed;

    public static float Sfx {
        get => PlayerPrefs.GetFloat(SfxKey, 0.8f);
        set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); Changed?.Invoke(); }
    }

    public static float Music {
        get => PlayerPrefs.GetFloat(MusicKey, 0.6f);
        set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); Changed?.Invoke(); }
    }

    public static readonly FullScreenMode[] WindowModes = {
        FullScreenMode.FullScreenWindow,
        FullScreenMode.ExclusiveFullScreen,
        FullScreenMode.Windowed
    };

    public static readonly string[] WindowModeNames = { "Borderless Fullscreen", "Fullscreen", "Windowed" };

    public static List<Vector2Int> Resolutions() {
        var list = new List<Vector2Int>();
        foreach (var r in Screen.resolutions) {
            var v = new Vector2Int(r.width, r.height);
            if (!list.Contains(v)) list.Add(v);
        }
        var current = new Vector2Int(Screen.width, Screen.height);
        if (!list.Contains(current)) list.Add(current);
        list.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        return list;
    }

    public static void ApplyDisplay(Vector2Int size, FullScreenMode mode) {
        Screen.SetResolution(size.x, size.y, mode);
    }

    public static void LoadBindings(InputActionAsset asset) {
        if (asset == null) return;
        string json = PlayerPrefs.GetString(BindingsKey, "");
        if (!string.IsNullOrEmpty(json)) asset.LoadBindingOverridesFromJson(json);
    }

    public static void SaveBindings(InputActionAsset asset) {
        if (asset == null) return;
        PlayerPrefs.SetString(BindingsKey, asset.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
    }

    public static void ResetBindings(InputActionAsset asset) {
        if (asset == null) return;
        asset.RemoveAllBindingOverrides();
        PlayerPrefs.DeleteKey(BindingsKey);
        PlayerPrefs.Save();
    }

    public static void Save() => PlayerPrefs.Save();
}
