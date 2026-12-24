using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>One part of the tower: <see cref="floorCount"/> floors from one procedural template, or one
/// <see cref="SpecialFloor"/>, with an optional look of its own.</summary>
[Serializable]
public class TowerSection
{
    [Tooltip("Shown in the Tower Builder and on the HUD.")]
    public string name = "Section";
    [Tooltip("Makes this one special floor (roof, safe zone, boss) instead of floors from a template.")]
    public SpecialFloor special;
    [Tooltip("Procedural template for this section's random floors.")]
    public FloorSettings template;
    [Tooltip("Look for this section's floors (random and locked). Empty = the template's look.")]
    public EnvironmentPrefabs environmentOverride;
    [FormerlySerializedAs("count")]
    [Min(1)] public int floorCount = 5;
    [Tooltip("Added to the tower's density cap per zone on these floors: more (or fewer) patterns fit. May be negative.")]
    public int extraDensity;
    [Tooltip("Added to the tower's budget on these floors: the director may spend more (or less). May be negative.")]
    public int extraBudget;

    public int Floors => special != null ? 1 : Mathf.Max(1, floorCount);
    public FloorSettings Template => special != null ? special.template : template;
}

/// <summary>A floor number whose layout and hordes are fixed (baked from a preview, then hand-edited).</summary>
[Serializable]
public class LockedFloor
{
    [Min(1)] public int floorNumber = 1;
    public FloorLayout layout = new();
}

/// <summary>
/// The tower, designed in the Editor (SuperBulltHell > Tower Builder): an ordered list of sections
/// (template + floor count), the floors locked by number, and its horde rules. Pure data, no generation here.
/// </summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Tower", fileName = "Tower")]
public class TowerAsset : ScriptableObject
{
    [Tooltip("Patterns and difficulty of this tower.")]
    public TowerRules rules = new();
    public List<TowerSection> sections = new();
    [Tooltip("Locked floors, by floor number. Locks stay on their number when sections change.")]
    public List<LockedFloor> lockedFloors = new();

    public int TotalFloors
    {
        get
        {
            int total = 0;
            foreach (var section in sections) total += section.Floors;
            return total;
        }
    }

    public bool IsLastFloor(int floor) => TotalFloors > 0 && floor >= TotalFloors;

    /// <summary>First floor number (1-based) of the section at <paramref name="index"/>.</summary>
    public int FirstFloorOf(int index)
    {
        int floor = 1;
        for (int i = 0; i < index && i < sections.Count; i++) floor += sections[i].Floors;
        return floor;
    }

    /// <summary>Index of the section holding <paramref name="floor"/>, or -1 if the floor is past the tower.</summary>
    public int SectionIndexFor(int floor)
    {
        int last = 0;
        for (int i = 0; i < sections.Count; i++)
        {
            last += sections[i].Floors;
            if (floor <= last) return i;
        }
        return -1;
    }

    public TowerSection SectionFor(int floor)
    {
        int index = SectionIndexFor(floor);
        return index >= 0 ? sections[index] : null;
    }

    public FloorSettings TemplateFor(int floor) => SectionFor(floor)?.Template;

    public LockedFloor FindLocked(int floor)
    {
        foreach (var locked in lockedFloors)
            if (locked.floorNumber == floor) return locked;
        return null;
    }

    public bool TryGetLocked(int floor, out FloorLayout layout)
    {
        layout = FindLocked(floor)?.layout;
        return layout != null && layout.IsValid;
    }
}
