using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Player health, collision and starting weapon.</summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Settings/Player", fileName = "PlayerSettings")]
public class PlayerSettings : ScriptableObject
{
    [Min(1)] public int maxHp = 3;
    [Tooltip("Collision radius against walls, glass and desks.")]
    [FormerlySerializedAs("bodyRadius")]
    [Min(0.05f)] public float wallCollisionRadius = 0.22f;

    [Header("Weapon")]
    [Tooltip("Weapon in hand at the start of every run. Empty = unarmed.")]
    public WeaponDefinition startingWeapon;
}
