using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UiSounds : MonoBehaviour {
    [SerializeField] string _hoverKey = "UiHover";
    [SerializeField] string _clickKey = "UiClick";
    [SerializeField] string _toggleKey = "UiToggle";

    void Awake() {
        foreach (var s in GetComponentsInChildren<Selectable>(true)) {
            var trig = s.GetComponent<EventTrigger>();
            if (trig == null) trig = s.gameObject.AddComponent<EventTrigger>();
            Add(trig, EventTriggerType.PointerEnter, () => { if (s.interactable) Sfx.Play(_hoverKey); });
            Add(trig, EventTriggerType.Select, () => Sfx.Play(_hoverKey));
            if (s is Button b) b.onClick.AddListener(() => Sfx.Play(_clickKey));
            else if (s is Toggle t) t.onValueChanged.AddListener(_ => Sfx.Play(_toggleKey));
            else if (s is Dropdown d) d.onValueChanged.AddListener(_ => Sfx.Play(_clickKey));
        }
    }

    static void Add(EventTrigger trig, EventTriggerType type, System.Action a) {
        var e = new EventTrigger.Entry { eventID = type };
        e.callback.AddListener(_ => a());
        trig.triggers.Add(e);
    }
}
