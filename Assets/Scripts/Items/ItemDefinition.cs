using System.Collections.Generic;
using UnityEngine;

/// <summary>When an item does its thing.</summary>
public enum ItemUse
{
    /// <summary>At once, when the player takes it (a vest, shoes).</summary>
    WhenPickedUp,
    /// <summary>It waits in the pocket until the player presses the use key (a syringe).</summary>
    WithKey,
}

/// <summary>
/// One item as an asset: its picture, its story line, how it is used, effects that start with it, and rules
/// ("when this happens, if this is true, do that") to mix freely.
/// Make items in SuperBulltHell > Item Builder (or in this asset's Inspector).
/// </summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Item", fileName = "New Item")]
public class ItemDefinition : ScriptableObject
{
    // No [Header]s: ItemDefinitionEditor draws the groups.

    public Sprite picture;
    public Color pictureTint = Color.white;
    [Tooltip("Longest side in the world, in cells (the player is about half a cell).")]
    [Min(0.1f)] public float size = 0.5f;
    [Tooltip("One line of story, shown when the player stands next to it.")]
    [TextArea(1, 3)] public string story = "";

    [Tooltip("When Picked Up: works at once. With Key: goes to the pocket (one item) and works when the player presses the use key.")]
    public ItemUse use;
    [Tooltip("What it does as soon as it works. Mix as many as you like.")]
    [SerializeReference] public List<ItemEffect> effects = new();
    [Tooltip("What it does later, whenever something happens.")]
    public List<ItemRule> rules = new();
    [Tooltip("How long the item works: its lasting effects and its rules. Healing and armor happen once and don't end.")]
    public EffectDuration lasts = new();
    [Tooltip("How many can work at the same time. With Seconds, one more than this restarts the clock.")]
    [Min(1)] public int maxCopies = 1;

    /// <summary>False for items that do something once and are gone (a first aid kit).</summary>
    public bool KeepsWorking => rules.Count > 0 || effects.Exists(e => e != null && e.Lasts);

    /// <summary>What it does, in words: "Move speed +15%, this floor". One line for the effects and one for each rule.</summary>
    public string Summary()
    {
        var parts = new List<string>();
        foreach (var effect in effects)
            if (effect != null) parts.Add(effect.Describe());
        string duration = KeepsWorking ? lasts.Describe() : "";
        if (duration != "" && parts.Count > 0) parts.Add(duration);
        var lines = new List<string>();
        if (parts.Count > 0) lines.Add(string.Join(", ", parts));
        foreach (var rule in rules) lines.Add(rule.Describe());
        if (duration != "" && parts.Count == 0) lines.Add($"Works: {duration}");
        return string.Join("\n", lines);
    }

    /// <summary>Give a renderer the item's picture, tint and world size.</summary>
    public void ShowOn(SpriteRenderer renderer)
    {
        renderer.sprite = picture;
        renderer.color = pictureTint;
        if (picture == null) return;
        float longest = Mathf.Max(picture.bounds.size.x, picture.bounds.size.y, 1e-4f);
        renderer.transform.localScale = new Vector3(size / longest, size / longest, 1f);
    }
}
