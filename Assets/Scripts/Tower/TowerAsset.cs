using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>One part of the tower: <see cref="floorCount"/> floors from one procedural template, with an optional look of its own.</summary>
[Serializable]
public class TowerSection
{
    [Tooltip("Shown in the Tower Builder and on the HUD.")]
    public string name = "Section";
    [Tooltip("Procedural template for this section's random floors.")]
    public FloorSettings template;
    [Tooltip("Look for this section's floors (random and locked). Empty = the template's look.")]
    public EnvironmentPrefabs environmentOverride;
    [FormerlySerializedAs("count")]
    [Min(1)] public int floorCount = 5;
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
/// (template + floor floorCount) and the floors locked by number. Pure data, no generation here.
/// </summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Tower", fileName = "Tower")]
public class TowerAsset : ScriptableObject
{
    public List<TowerSection> sections = new();
    [Tooltip("Locked floors, by floor number. Locks stay on their number when sections change.")]
    public List<LockedFloor> lockedFloors = new();

    public int TotalFloors
    {
        get
        {
            int total = 0;
            foreach (var section in sections) total += Mathf.Max(1, section.floorCount);
            return total;
        }
    }

    public bool IsLastFloor(int floor) => TotalFloors > 0 && floor >= TotalFloors;

    /// <summary>First floor number (1-based) of the section at <paramref name="index"/>.</summary>
    public int FirstFloorOf(int index)
    {
        int floor = 1;
        for (int i = 0; i < index && i < sections.Count; i++) floor += Mathf.Max(1, sections[i].floorCount);
        return floor;
    }

    /// <summary>Index of the section holding <paramref name="floor"/>, or -1 if the floor is past the tower.</summary>
    public int SectionIndexFor(int floor)
    {
        int last = 0;
        for (int i = 0; i < sections.Count; i++)
        {
            last += Mathf.Max(1, sections[i].floorCount);
            if (floor <= last) return i;
        }
        return -1;
    }

    public TowerSection SectionFor(int floor)
    {
        int index = SectionIndexFor(floor);
        return index >= 0 ? sections[index] : null;
    }

    public FloorSettings TemplateFor(int floor) => SectionFor(floor)?.template;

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
