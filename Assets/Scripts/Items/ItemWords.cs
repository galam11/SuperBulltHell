using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>Turns item parts into plain words for the pick-up text and the editor, from the same names the Inspector shows.</summary>
public static class ItemWords
{
    static readonly Dictionary<Enum, string> Known = new();

    /// <summary>The enum value's [InspectorName], starting in lower case unless it is an abbreviation (HP).</summary>
    public static string Of(Enum value)
    {
        if (Known.TryGetValue(value, out string words)) return words;
        var name = value.GetType().GetField(value.ToString())?.GetCustomAttribute<InspectorNameAttribute>();
        words = name != null ? name.displayName : value.ToString();
        if (words.Length > 1 && !char.IsUpper(words[1])) words = char.ToLowerInvariant(words[0]) + words[1..];
        return Known[value] = words;
    }

    public static string Capital(string text) => text == "" ? text : char.ToUpperInvariant(text[0]) + text[1..];
}
