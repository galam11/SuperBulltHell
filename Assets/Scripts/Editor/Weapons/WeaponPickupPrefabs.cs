using UnityEngine;

/// <summary>The prefab of a weapon lying in the world, one per weapon. Dropping the weapon asset on an <see cref="ObjectSpawn"/> also ends up here.</summary>
public static class WeaponPickupPrefabs
{
    const string Dir = "Assets/Prefabs/Weapons";

    /// <summary>The weapon's pickup prefab, or null if it has none yet.</summary>
    public static GameObject Find(WeaponDefinition weapon) => PickupPrefabs.Find<WeaponPickup>(Dir, p => p.Weapon == weapon);

    /// <summary>The weapon's pickup prefab, made first if it does not exist yet.</summary>
    public static GameObject FindOrCreate(WeaponDefinition weapon)
    {
        var existing = Find(weapon);
        return existing != null ? existing : PickupPrefabs.Create<WeaponPickup>(
            $"{PickupPrefabs.BaseDir}/WeaponPickup.prefab", Dir, "weapon", weapon, art => WeaponView.Apply(art, weapon));
    }
}
