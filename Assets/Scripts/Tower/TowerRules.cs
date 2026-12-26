using System;
using UnityEngine;

/// <summary>
/// The horde rules of one tower: which patterns exist in it, how the knapsack director picks them, and how
/// the difficulty grows with depth. Stored inside the <see cref="TowerAsset"/>, so every tower can play differently.
/// </summary>
[Serializable]
public class TowerRules
{
    [Header("Budget: how much the director may spend on patterns")]
    [Tooltip("Budget of floor 1. Each pattern takes its Cost out of it.")]
    [Min(1)] public int baseBudget = 8;
    [Tooltip("Added on every floor down.")]
    [Min(0)] public int budgetPerFloor = 3;
    [Min(1)] public int maxBudget = 60;

    [Header("Crowding: how much fits in one zone")]
    [Tooltip("Most pattern Density one zone may hold on floor 1 (keeps every zone fair).")]
    [Min(1)] public int zoneDensityCap = 5;
    [Tooltip("Added to the cap on every floor down (0.5 = one more every second floor). With 0 the deep floors " +
             "run out of room before they run out of budget.")]
    [Min(0f)] public float zoneDensityPerFloor;

    [Tooltip("Extra rooms with doors, elevators, windows or vents per floor down, on top of the template's own (0.5 = one " +
             "more every second floor). Without more places to come out of, deep floors cannot get more crowded.")]
    [Min(0f)] public float spawnRoomsPerFloor;

    [Tooltip("Most of these extra rooms a floor may get. A floor only has space for so many: past this they push out the " +
             "rooms that make an area special.")]
    [Min(0)] public int maxExtraSpawnRooms = 10;

    [Header("Variety")]
    [Tooltip("How many copies of one pattern a floor may get.")]
    [Min(1)] public int maxCopies = 3;
    [Tooltip("Each extra copy of a pattern is worth this fraction of the previous one. Lower = more variety.")]
    [Range(0f, 1f)] public float repeatDecay = 0.5f;
    [Tooltip("Random +/- fraction on interest so every floor differs.")]
    [Range(0f, 1f)] public float interestJitter = 0.25f;

    [Header("Zombie speed")]
    [Tooltip("Added to the speed multiplier on every floor down.")]
    [Min(0f)] public float zombieSpeedPerFloor = 0.015f;
    [Min(1f)] public float maxZombieSpeedMultiplier = 1.4f;

    [Header("Head start: the horde is already walking when the player arrives")]
    [Tooltip("Game seconds the horde has been walking when the player enters floor 1. 0 = the floor starts empty. " +
             "The player crosses a floor in about 4 seconds, so without it he is half way before zombies reach the middle.")]
    [Min(0f)] public float hordeHeadStart = 1.5f;
    [Tooltip("Added on every floor down.")]
    [Min(0f)] public float hordeHeadStartPerFloor = 0.15f;
    [Min(0f)] public float maxHordeHeadStart = 4f;
    [Tooltip("No zombie starts closer than this to the entrance (cells).")]
    [Min(0f)] public float clearRadiusAtEntrance = 4f;

    [Header("Lingering: spawns speed up over time")]
    [Tooltip("Real seconds on a floor before emitters start speeding up.")]
    [Min(0f)] public float lingerGrace = 6f;
    [Tooltip("Real seconds to go from x1 to x2 fire rate.")]
    [Min(0.1f)] public float lingerRamp = 20f;
    [Min(1f)] public float lingerMaxMultiplier = 2.5f;

    [Tooltip("Patterns that are in this tower. Their numbers live in each pattern asset.")]
    public PatternDefinition[] patterns = Array.Empty<PatternDefinition>();

    /// <summary>Budget of a floor, with the extra of the tower section it is in (may be null).</summary>
    public int BudgetFor(int floor, TowerSection section) =>
        Mathf.Max(0, Mathf.Min(maxBudget, baseBudget + budgetPerFloor * Mathf.Max(0, floor - 1)) + (section?.extraBudget ?? 0));

    /// <summary>Most density one zone may hold on a floor, with the extra of the tower section it is in (may be null).</summary>
    public int ZoneDensityCapFor(int floor, TowerSection section) =>
        Mathf.Max(0, zoneDensityCap + Mathf.FloorToInt(zoneDensityPerFloor * Mathf.Max(0, floor - 1) + 1e-4f) + (section?.extraDensity ?? 0));

    /// <summary>Rooms with spawns a random floor gets on top of its template's own.</summary>
    public int ExtraSpawnRoomsFor(int floor) =>
        Mathf.Min(maxExtraSpawnRooms, Mathf.FloorToInt(spawnRoomsPerFloor * Mathf.Max(0, floor - 1) + 1e-4f));

    public float SpeedMultiplierFor(int floor) => Mathf.Min(maxZombieSpeedMultiplier, 1f + zombieSpeedPerFloor * Mathf.Max(0, floor - 1));

    /// <summary>Game seconds the horde has been walking when the player enters a floor.</summary>
    public float HeadStartFor(int floor) => Mathf.Min(maxHordeHeadStart, hordeHeadStart + hordeHeadStartPerFloor * Mathf.Max(0, floor - 1));

    public float LingerMultiplier(float secondsOnFloor) =>
        Mathf.Min(lingerMaxMultiplier, 1f + Mathf.Max(0f, secondsOnFloor - lingerGrace) / lingerRamp);

    /// <summary>The pattern with this asset name, or null.</summary>
    public PatternDefinition Find(string patternName)
    {
        if (string.IsNullOrEmpty(patternName) || patterns == null) return null;
        foreach (var pattern in patterns)
            if (pattern != null && pattern.name == patternName) return pattern;
        return null;
    }
}
