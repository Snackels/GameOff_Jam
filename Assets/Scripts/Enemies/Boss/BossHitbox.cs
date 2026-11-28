using System;
using UnityEngine;

[Serializable]
public class BossHitbox {
    [Tooltip("Clip name in BossSpriteAnimator (Attack, Combo, JumpAttack...).")]
    public string clip;
    [Tooltip("The hitbox is live only while this frame is showing.")]
    public int frame;
    [Tooltip("Centre, in units from the boss's feet, as if he faces RIGHT (mirrored when he faces left).")]
    public Vector2 center;
    public Vector2 size = Vector2.one;
    public float damage = 15f;
    [Tooltip("Only a Shift-parry (or a dodge) beats it.")]
    public bool shiftOnly;
}
