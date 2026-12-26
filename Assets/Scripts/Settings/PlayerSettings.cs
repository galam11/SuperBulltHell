using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// All the player's numbers in one place. The ones that items can change are read through <see cref="PlayerStats"/>;
/// these are their values without any item.
/// </summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Settings/Player", fileName = "PlayerSettings")]
public class PlayerSettings : ScriptableObject
{
    [Header("Health")]
    [Min(1)] public int maxHp = 3;
    [Tooltip("Most armor plates the player can wear. Each one takes a hit instead of HP.")]
    [Min(0)] public int maxArmor = 3;
    [Tooltip("Real seconds without damage after a hit.")]
    [Min(0f)] public float safeSecondsAfterHit = 1.5f;
    [Tooltip("Radius that zombies must touch to hurt, in cells. Keep it much smaller than the picture.")]
    [Min(0.01f)] public float hitboxRadius = 0.08f;

    [Header("Vision")]
    [Tooltip("How well zombies outside the vision cone are seen: 0 = not at all, 100 = like all others. Upgrades raise it. " +
             "The cone itself is on the Player prefab (Vision Cone).")]
    [Range(0f, 100f)] public float zombiesOutsideVision;

    [Header("Movement")]
    [Tooltip("Cells per real second.")]
    [Min(0.1f)] public float moveSpeed = 6f;
    [Tooltip("Collision radius against walls, glass and desks.")]
    [FormerlySerializedAs("bodyRadius")]
    [Min(0.05f)] public float wallCollisionRadius = 0.22f;

    [Header("Picking up")]
    [Tooltip("How close (cells) a weapon or item must be. Desks block walking, so keep it above 0.8.")]
    [Min(0.1f)] public float pickupReach = 1.1f;

    [Header("Weapon")]
    [Tooltip("Weapon in hand at the start of every run. Empty = unarmed.")]
    public WeaponDefinition startingWeapon;
}
