using System;
using UnityEngine;

/// <summary>What the player holds: one certain weapon, any weapon, or nothing.</summary>
[Serializable]
public class WeaponCondition : ItemCondition
{
    [Tooltip("On: the hands must be empty.")]
    public bool unarmed;
    [Tooltip("Empty = any weapon.")]
    public WeaponDefinition weapon;

    public override bool IsTrue(PlayerItems player)
    {
        var held = player.Shooter.Weapon;
        return unarmed ? held == null : held != null && (weapon == null || held == weapon);
    }

    public override string Describe() => unarmed ? "unarmed" : weapon != null ? $"holding {weapon.name}" : "armed";
}
