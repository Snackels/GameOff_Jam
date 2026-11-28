using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneExit : MonoBehaviour {
    [SerializeField] string _sceneName = "Cathedral";

    bool _used;

    void OnTriggerEnter2D(Collider2D other) {
        if (_used) return;
        if (other.GetComponentInParent<PlayerController>() == null) return;
        _used = true;
        SceneManager.LoadScene(_sceneName);
    }
}
