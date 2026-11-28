using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour {
    [Tooltip("Name of this checkpoint. Must be different from the other checkpoints in the same scene.")]
    [SerializeField] string _id = "Checkpoint";
    [Tooltip("Heals the player to full when they reach it.")]
    [SerializeField] bool _healOnReach = true;
    [Tooltip("Shown for a moment when the checkpoint is reached (for example a 'Progress saved' text). Optional.")]
    [SerializeField] GameObject _savedPopup;
    [SerializeField] float _popupTime = 2f;
    [SerializeField] Color _ringColor = new Color(1f, 0.85f, 0.4f);

    string SceneName => SceneManager.GetActiveScene().name;

    void Awake() {
        if (_savedPopup != null) _savedPopup.SetActive(false);
        if (!SaveGame.Resume || SaveGame.Scene != SceneName || SaveGame.Point != _id) return;
        SaveGame.Resume = false;
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.transform.position = transform.position;
    }

    void OnTriggerEnter2D(Collider2D other) {
        var pc = other.GetComponentInParent<PlayerController>();
        if (pc == null) return;
        if (SaveGame.Scene == SceneName && SaveGame.Point == _id) return;
        SaveGame.Save(SceneName, _id);
        if (_healOnReach) {
            var hp = pc.GetComponent<Health>();
            if (hp != null) hp.Heal(hp.Max);
        }
        GameFeel.Ring(transform.position, _ringColor, 1.2f, 0.4f, 0.08f);
        Sfx.Play("Checkpoint");
        if (_savedPopup != null) StartCoroutine(Popup());
    }

    IEnumerator Popup() {
        _savedPopup.SetActive(true);
        yield return new WaitForSeconds(_popupTime);
        _savedPopup.SetActive(false);
    }

#if UNITY_EDITOR
    void OnDrawGizmos() {
        Gizmos.color = _ringColor;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
        UnityEditor.Handles.Label(transform.position + Vector3.up * 0.7f, "Checkpoint: " + _id);
    }
#endif
}
