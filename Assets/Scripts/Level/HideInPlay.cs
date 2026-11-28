using UnityEngine;

public class HideInPlay : MonoBehaviour
{
    void Awake()
    {
        foreach (var r in GetComponents<Renderer>()) r.enabled = false;
    }
}
