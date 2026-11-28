using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class BossHealthBarUI : MonoBehaviour {
    [SerializeField] EnemyBoss _boss;
    [Tooltip("Seconds to fade in when the fight starts and out when he dies.")]
    [SerializeField] float _fadeTime = 0.4f;

    CanvasGroup _group;

    void Awake() {
        _group = GetComponent<CanvasGroup>();
        _group.alpha = 0f;
    }

    void Update() {
        if (_boss == null) {
            var bar = GetComponent<HealthBarUI>();
            if (bar != null && bar.enabled) bar.enabled = false;
        }
        bool show = _boss != null && _boss.IsEngaged && _boss.GetComponent<Health>().Current > 0f;
        float target = show ? 1f : 0f;
        _group.alpha = Mathf.MoveTowards(_group.alpha, target, Time.deltaTime / Mathf.Max(0.01f, _fadeTime));
    }
}
