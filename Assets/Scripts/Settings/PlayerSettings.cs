using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Player health, collision and gun tuning.</summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Settings/Player", fileName = "PlayerSettings")]
public class PlayerSettings : ScriptableObject
{
    [Min(1)] public int maxHp = 3;
    [Tooltip("Collision radius against walls, glass and desks.")]
    [FormerlySerializedAs("bodyRadius")]
    [Min(0.05f)] public float wallCollisionRadius = 0.22f;

    [Header("Gun")]
    [Tooltip("Shots per floor (refilled on every new floor).")]
    [FormerlySerializedAs("maxAmmo")]
    [Min(0)] public int ammoPerFloor = 6;
    [Tooltip("Zombies one shot can kill before it stops.")]
    [FormerlySerializedAs("pierce")]
    [Min(1)] public int shotPierce = 3;
    [Min(1f)] public float shotSpeed = 22f;
    [Tooltip("Real seconds between shots.")]
    [Min(0f)] public float shotCooldown = 0.2f;
    [Tooltip("Damage a shot deals to a desk.")]
    [FormerlySerializedAs("deskDamage")]
    [Min(0)] public int shotDeskDamage = 2;
}
