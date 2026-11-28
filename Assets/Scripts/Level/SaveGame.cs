using UnityEngine;

public static class SaveGame {
    const string SceneKey = "Save_Scene";
    const string PointKey = "Save_Point";

    public static bool Resume;

    public static string Scene => PlayerPrefs.GetString(SceneKey, "");
    public static string Point => PlayerPrefs.GetString(PointKey, "");
    public static bool HasSave => !string.IsNullOrEmpty(Scene);

    public static void Save(string scene, string point) {
        PlayerPrefs.SetString(SceneKey, scene);
        PlayerPrefs.SetString(PointKey, point);
        PlayerPrefs.Save();
    }

    public static void Clear() {
        PlayerPrefs.DeleteKey(SceneKey);
        PlayerPrefs.DeleteKey(PointKey);
        PlayerPrefs.Save();
    }

    public static void Continue() {
        if (!HasSave) return;
        Resume = true;
        SceneTransition.Go(Scene, Vector3.zero);
    }
}
