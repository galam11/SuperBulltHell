using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>The upgrades that safe floors offer, and the draw of a few different ones to choose from.</summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Upgrade Pool", fileName = "UpgradePool")]
public class UpgradePool : ScriptableObject
{
    [Tooltip("How many the player chooses from.")]
    [Min(1)] public int choices = 3;
    [Tooltip("Any item can be here. Drag it in from Settings/Items.")]
    public List<WeightedUpgrade> upgrades = new();

    /// <summary>Different items the player can still take. Fewer than <see cref="choices"/> when not enough are left.</summary>
    public List<ItemDefinition> Draw(System.Random rng, Predicate<ItemDefinition> canTake)
    {
        var left = upgrades.FindAll(u => u.IsUsable && canTake(u.item));
        var drawn = new List<ItemDefinition>();
        while (drawn.Count < choices && left.Count > 0)
        {
            var picked = Roll(left, rng);
            drawn.Add(picked.item);
            left.RemoveAll(u => u.item == picked.item);
        }
        return drawn;
    }

    static WeightedUpgrade Roll(List<WeightedUpgrade> from, System.Random rng)
    {
        double total = 0;
        foreach (var upgrade in from) total += upgrade.weight;
        double roll = rng.NextDouble() * total;
        foreach (var upgrade in from)
            if ((roll -= upgrade.weight) < 0) return upgrade;
        return from[^1];
    }
}
