using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>What a weapon can lie on. Add a value here and its cells in <see cref="WeaponPlacer"/> for a new surface.</summary>
public enum WeaponSurface { Floor, Desk }

/// <summary>A weapon and how often a surface picks it, relative to the surface's other weapons.</summary>
[Serializable]
public class WeightedWeapon
{
    public WeaponDefinition weapon;
    [Min(0f)] public float weight = 1f;
}

/// <summary>One surface: how many weapons a floor gets on it, and which.</summary>
[Serializable]
public class SurfaceWeapons
{
    public WeaponSurface surface;
    [Tooltip("Weapons on this surface per floor (fewer if there is no room).")]
    [Min(0)] public int weaponsMin;
    [Min(0)] public int weaponsMax = 1;
    public List<WeightedWeapon> weapons = new();
}

/// <summary>
/// Which weapons appear on which surface (desks hold other weapons than the floor), and how many.
/// The scene has a default table; a floor template can use its own (<see cref="FloorSettings.weaponSpawns"/>).
/// </summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Settings/Weapon Spawn Table", fileName = "WeaponSpawns")]
public class WeaponSpawnTable : ScriptableObject
{
    public List<SurfaceWeapons> surfaces = new();
}
