using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// A procedural floor template: size, zones, spawns and obstacles. The Tower Builder uses one per section;
/// with no tower, the LevelGenerator's own FloorSettings is used for every floor.
/// </summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Settings/Floor", fileName = "FloorSettings")]
public class FloorSettings : ScriptableObject
{
    [Header("Look")]
    [Tooltip("Prefab set (tiles, walls, glass, desks, spawn markers, decals) for floors made from this template. " +
             "Empty = the scene's default set. A tower section can override it.")]
    public EnvironmentPrefabs environment;

    [Header("Floor kind")]
    [Tooltip("Survivors floor: no zombies, HP restored. In a tower this replaces RunSettings.safeFloorEvery.")]
    public bool safeFloor;

    [Header("Size (cells, 1 cell = 1 unit)")]
    [Min(12)] public int width = 28;
    [Min(8)] public int height = 16;
    [Tooltip("Vertical strips the floor is split into. The director's density cap applies per zone.")]
    [Min(1)] public int zoneCount = 3;
    [Tooltip("Columns next to the entrance and exit kept free of obstacles and spawns.")]
    [FormerlySerializedAs("padColumns")]
    [Min(2)] public int clearColumns = 4;

    [Header("Spawns")]
    [Range(0f, 1f)] public float ventChance = 0.6f;
    [Tooltip("Relative weights of the wall spawn kinds.")]
    [Min(0f)] public float doorWeight = 0.5f;
    [Min(0f)] public float windowWeight = 0.3f;
    [Min(0f)] public float elevatorWeight = 0.2f;
    [Tooltip("Chance of one spawn in each side wall (left and right), away from the entrance and stairwell.")]
    [Range(0f, 1f)] public float sideSpawnChance;

    [Tooltip("Pattern names (DirectorSettings catalog) the director may pick on this template. Empty = all.")]
    public string[] allowedPatterns = System.Array.Empty<string>();
    [Header("Hordes")]
    [Tooltip("Knapsack budget = RunSettings budget for the floor x multiplier + bonus.")]
    [Min(0f)] public float budgetMultiplier = 1f;
    public int budgetBonus;

    [Header("Obstacles")]
    [Min(0)] public int deskClustersMin = 2;
    [Min(0)] public int deskClustersMax = 4;
    [Min(0)] public int interiorWallsMax = 2;
    [FormerlySerializedAs("glassMin")]
    [Min(0)] public int glassPanelsMin = 1;
    [FormerlySerializedAs("glassMax")]
    [Min(0)] public int glassPanelsMax = 3;

    [Header("Desks")]
    [Tooltip("Zombie hits before a desk breaks.")]
    [Min(1)] public int deskHp = 6;
    [Tooltip("How far (units) one zombie hit shoves a desk.")]
    [Min(0f)] public float deskShove = 0.06f;

    public bool Allows(string patternName)
    {
        if (allowedPatterns == null || allowedPatterns.Length == 0) return true;
        foreach (var allowed in allowedPatterns)
            if (allowed == patternName) return true;
        return false;
    }

    public int AdjustBudget(int budget) => Mathf.Max(0, Mathf.RoundToInt(budget * budgetMultiplier) + budgetBonus);

    /// <summary>Weighted pick of a wall spawn kind from <paramref name="roll"/> in [0, 1).</summary>
    public SpawnKind PickWallKind(double roll)
    {
        float total = doorWeight + windowWeight + elevatorWeight;
        if (total <= 0f) return SpawnKind.Door;
        float r = (float)roll * total;
        if (r < doorWeight) return SpawnKind.Door;
        if (r < doorWeight + windowWeight) return SpawnKind.Window;
        return SpawnKind.Elevator;
    }
}
