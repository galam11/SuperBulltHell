using UnityEngine;

/// <summary>Rules for the knapsack director and the pattern catalog it picks from.</summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Settings/Director", fileName = "DirectorSettings")]
public class DirectorSettings : ScriptableObject
{
    [Tooltip("Max total pattern density per zone (keeps every zone fair).")]
    [Min(1)] public int zoneDensityCap = 5;
    [Tooltip("How many copies of one pattern the director may pick.")]
    [Min(1)] public int maxCopies = 3;
    [Tooltip("Each extra copy of a pattern is worth this fraction of the previous one (variety reward).")]
    [Range(0f, 1f)] public float repeatDecay = 0.5f;
    [Tooltip("Random +/- fraction on interest so every floor differs.")]
    [Range(0f, 1f)] public float interestJitter = 0.25f;

    [Tooltip("Patterns the director can pick from (cost = weight, interest = value, density = second weight). " +
             "Menu SuperBulltHell > Create Missing Horde Patterns adds the standard ones.")]
    public HordePattern[] patterns = System.Array.Empty<HordePattern>();

    /// <summary>Catalog pattern with this name, or null.</summary>
    public HordePattern Find(string patternName)
    {
        if (string.IsNullOrEmpty(patternName) || patterns == null) return null;
        foreach (var pattern in patterns)
            if (pattern != null && pattern.name == patternName) return pattern;
        return null;
    }
}
