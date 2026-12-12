using UnityEngine;

/// <summary>Player health, collision and gun tuning.</summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Settings/Player", fileName = "PlayerSettings")]
public class PlayerSettings : ScriptableObject
{
    [Min(1)] public int maxHp = 3;
    [Tooltip("Collision radius against walls, glass and desks.")]
    [Min(0.05f)] public float bodyRadius = 0.22f;

    [Header("Gun")]
    [Tooltip("Shots per floor (refilled on every new floor).")]
    [Min(0)] public int maxAmmo = 6;
    [Tooltip("Zombies one shot can kill before it stops.")]
    [Min(1)] public int pierce = 3;
    [Min(1f)] public float shotSpeed = 22f;
    [Tooltip("Real seconds between shots.")]
    [Min(0f)] public float shotCooldown = 0.2f;
    [Tooltip("Damage a shot deals to a desk.")]
    [Min(0)] public int deskDamage = 2;
}
