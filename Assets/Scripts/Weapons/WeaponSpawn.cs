using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>A weapon and its chance to be the one that appears on an object.</summary>
[Serializable]
public class WeaponChance
{
    public WeaponDefinition weapon;
    [Tooltip("Chance in percent that this weapon appears, every time the object gets a weapon.")]
    [Range(0f, 100f)] public float percent = 10f;
}

/// <summary>
/// Put this on any prefab a floor is made of (desk, tile, door, survivor...) and weapons can appear on it. The numbers
/// are for all copies of the prefab on a floor together. Placed by <see cref="WeaponPlacer"/>.
/// </summary>
[DisallowMultipleComponent]
public class WeaponSpawn : MonoBehaviour
{
    public static readonly List<WeaponSpawn> All = new();

    [Tooltip("How many times per floor an object of this kind gets a weapon, all copies together. 0 and 0 = never.")]
    [Min(0)] public int weaponsMin;
    [Min(0)] public int weaponsMax;
    [Tooltip("The player can't stand on this object and takes the weapon from the cell next to it (desk, wall, door).")]
    public bool isSolid;
    [Tooltip("Which weapons, each with its chance. Below 100% together, the rest is the chance that nothing appears.")]
    public List<WeaponChance> weapons = new();

    /// <summary>All chances together. Above 100 they are scaled down to fit.</summary>
    public float TotalPercent
    {
        get
        {
            float total = 0f;
            foreach (var choice in weapons)
                if (choice.weapon != null) total += choice.percent;
            return total;
        }
    }

    public bool IsUsed => Mathf.Max(weaponsMin, weaponsMax) > 0 && weapons.Count > 0;

    void OnEnable()
    {
        if (IsUsed) All.Add(this);
    }

    void OnDisable() => All.Remove(this);

    // Reset statics when domain reload is disabled (Enter Play Mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();
}
