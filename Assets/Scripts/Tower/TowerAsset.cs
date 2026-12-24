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
    [Tooltip("Look for this section's floors. Empty = the template's look.")]
    public EnvironmentPrefabs environmentOverride;
    [FormerlySerializedAs("count")]
    [Min(1)] public int floorCount = 5;
    [Tooltip("Added to the tower's density cap per zone on these floors: more (or fewer) patterns fit. May be negative.")]
    public int extraDensity;
    [Tooltip("Added to the tower's budget on these floors: the director may spend more (or less). May be negative.")]
    public int extraBudget;

    public int Floors => Mathf.Max(1, floorCount);
}

/// <summary>A floor number of the tower that is a <see cref="SpecialFloor"/> instead of a random floor.</summary>
[Serializable]
public class SpecialFloorSlot
{
    [Min(1)] public int floorNumber = 1;
    public SpecialFloor floor;
}

/// <summary>
/// The tower, designed in the Editor (SuperBulltHell > Tower Builder): an ordered list of sections
/// (template + floor count), the special floors by number, and its horde rules. Pure data, no generation here.
/// </summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Tower", fileName = "Tower")]
public class TowerAsset : ScriptableObject
{
    [Tooltip("Patterns and difficulty of this tower.")]
    public TowerRules rules = new();
    public List<TowerSection> sections = new();
    [Tooltip("Which floor numbers are special floors. They stay on their number when sections change.")]
    public List<SpecialFloorSlot> specialFloors = new();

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

    /// <summary>The template floor <paramref name="floor"/> is built from: the special floor's own, else its section's.</summary>
    public FloorSettings TemplateFor(int floor)
    {
        var special = SpecialAt(floor);
        return special != null && special.template != null ? special.template : SectionFor(floor)?.template;
    }

    /// <summary>The special floor on this floor number, or null when the floor is random.</summary>
    public SpecialFloor SpecialAt(int floor)
    {
        foreach (var slot in specialFloors)
            if (slot.floorNumber == floor && slot.floor != null) return slot.floor;
        return null;
    }

    /// <summary>Puts a special floor on a floor number; null makes that floor random again.</summary>
    public void SetSpecial(int floor, SpecialFloor special)
    {
        specialFloors.RemoveAll(slot => slot.floorNumber == floor || slot.floor == null); // also forgets deleted assets
        if (special == null) return;
        specialFloors.Add(new SpecialFloorSlot { floorNumber = floor, floor = special });
        specialFloors.Sort((a, b) => a.floorNumber.CompareTo(b.floorNumber));
    }
}
