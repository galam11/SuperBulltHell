using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>What a <see cref="SpawnGroup"/>'s amount counts.</summary>
public enum SpawnAmount
{
    /// <summary>Every copy of the object rolls for itself (each desk gets 1-3 items).</summary>
    PerCopy,
    /// <summary>All copies on the floor share the amount (5 boxes on the whole floor).</summary>
    PerFloor,
}

/// <summary>Where a <see cref="SpawnGroup"/> puts its things.</summary>
public enum SpawnPlace
{
    /// <summary>On the object itself (papers on a desk).</summary>
    OnIt,
    /// <summary>On the floor next to it (a chair beside a desk).</summary>
    BesideIt,
}

/// <summary>A list of things that can appear on an object or beside it, with how many and the chance of each.</summary>
[Serializable]
public class SpawnGroup
{
    [Tooltip("Only a label for you.")]
    public string name = "Items";
    [Tooltip("On It: papers on the desk. Beside It: a chair on the floor next to the desk.")]
    public SpawnPlace place = SpawnPlace.OnIt;
    [Tooltip("Per Copy: every desk / tile gets this many. Per Floor: this many on the whole floor, spread over all copies.")]
    public SpawnAmount amount = SpawnAmount.PerCopy;
    [Tooltip("How many rolls. Fewer things appear if there is no room.")]
    [Min(0)] public int min;
    [Min(0)] public int max = 1;
    [Tooltip("Each thing is turned by a random angle up to this many degrees to either side.")]
    [Range(0f, 180f)] public float randomTurn = 20f;
    [Tooltip("Used only with Beside It.")]
    public BesideRule beside = new();
    [Tooltip("What can appear. Below 100% together, the rest is the chance that a roll gives nothing.")]
    public List<SpawnChance> choices = new();

    public bool IsUsed => Mathf.Max(min, max) > 0 && TotalPercent > 0f;

    /// <summary>All chances together. Above 100 they are scaled down to fit.</summary>
    public float TotalPercent
    {
        get
        {
            float total = 0f;
            foreach (var choice in choices)
                if (choice.prefab != null) total += choice.percent;
            return total;
        }
    }

    public int RollCount(System.Random rng) => rng.Next(min, Mathf.Max(min, max) + 1);

    /// <summary>One roll over the chances; null when it lands on "nothing".</summary>
    public GameObject Roll(System.Random rng)
    {
        double roll = rng.NextDouble() * Mathf.Max(100f, TotalPercent);
        foreach (var choice in choices)
        {
            if (choice.prefab == null) continue;
            roll -= choice.percent;
            if (roll < 0) return choice.prefab;
        }
        return null;
    }
}
