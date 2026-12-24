using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// One "when this happens, if this is true, do that" of an item. Only data; <see cref="ItemRuleRun"/> plays it. Works while the item works.
/// </summary>
[Serializable]
public class ItemRule
{
    public PlayerEvent when = PlayerEvent.LostHp;
    [Tooltip("1 = every time, 5 = every fifth time. Only times when the conditions are true count.")]
    [Min(1)] public int everyNth = 1;
    [Tooltip("All of them must be true. None = always.")]
    [SerializeReference] public List<ItemCondition> conditions = new();
    [SerializeReference] public List<ItemEffect> effects = new();
    [Tooltip("How long the lasting effects of this rule stay.")]
    public EffectDuration lasts = new() { lifetime = ItemLifetime.Seconds };
    [Tooltip("How many times its lasting effects can pile up. When full, the oldest starts over.")]
    [Min(1)] public int maxStacks = 1;
    [Tooltip("Real seconds before it can work again.")]
    [Min(0f)] public float cooldown;
    [Tooltip("0 = no limit.")]
    [Min(0)] public int timesPerFloor;

    public bool HasLastingEffect => effects.Exists(e => e != null && e.Lasts);

    static string Nth(int n) => n + ((n % 100) is 11 or 12 or 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" });

    /// <summary>"When you lose HP: Move speed +40%, 3 seconds".</summary>
    public string Describe()
    {
        var text = new System.Text.StringBuilder();
        string conditionsText = string.Join(" and ", conditions.Where(c => c != null).Select(c => c.Describe()));
        if (when == PlayerEvent.Always) text.Append(conditionsText == "" ? "Always" : $"While {conditionsText}");
        else
        {
            text.Append(everyNth > 1 ? $"Every {Nth(everyNth)} time " : "When ").Append(ItemWords.Of(when));
            if (conditionsText != "") text.Append(", if ").Append(conditionsText);
        }
        text.Append(": ").Append(string.Join(", ", effects.Where(e => e != null).Select(e => e.Describe())));
        if (when != PlayerEvent.Always && HasLastingEffect)
        {
            string duration = lasts.Describe();
            if (duration != "") text.Append(", ").Append(duration);
            if (maxStacks > 1) text.Append($" (up to x{maxStacks})");
        }
        if (cooldown > 0f) text.Append($" (once in {cooldown:0.#} seconds)");
        if (timesPerFloor > 0) text.Append($" ({timesPerFloor} per floor)");
        return text.ToString();
    }
}
