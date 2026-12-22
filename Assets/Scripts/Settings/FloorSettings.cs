using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// A procedural floor template: size, zones and the room stamps it is built from (walls, desks and spawns). The Tower Builder uses one per section;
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

    [Tooltip("Patterns the director may pick on this template. Empty = every pattern in the tower.")]
    public PatternDefinition[] allowedPatterns = System.Array.Empty<PatternDefinition>();
    [Header("Hordes")]
    [Tooltip("Knapsack budget = the tower's budget for the floor x multiplier + bonus.")]
    [Min(0f)] public float budgetMultiplier = 1f;
    public int budgetBonus;

    [Header("Rooms (hand-painted stamps)")]
    [Tooltip("Room stamps this template builds floors from, each with its weight on this template (how often it is " +
             "picked). The only source of interior walls, glass, desks and spawns. Empty = an open floor.")]
    public List<WeightedRoomStamp> roomStamps = new();
    [Tooltip("How many rooms to try to place on a floor (fewer if they don't fit).")]
    [Min(0)] public int roomsMin = 3;
    [Min(0)] public int roomsMax = 5;
    [Tooltip("The first rooms of a floor are picked only from stamps with spawns (doors, elevators, windows, vents), " +
             "so the floor has zombies. Spawns come only from rooms.")]
    [Min(0)] public int spawnRoomsMin = 2;

    [Header("Weapons")]
    [Tooltip("Which weapons lie on this template's desks and floor. Empty = the scene's default table.")]
    public WeaponSpawnTable weaponSpawns;

    [Header("Desks")]
    [Tooltip("Zombie hits before a desk breaks.")]
    [Min(1)] public int deskHp = 6;
    [Tooltip("How far (units) one zombie hit shoves a desk.")]
    [Min(0f)] public float deskShove = 0.06f;

    public bool Allows(PatternDefinition pattern)
    {
        if (allowedPatterns == null || allowedPatterns.Length == 0) return true;
        foreach (var allowed in allowedPatterns)
            if (allowed == pattern) return true;
        return false;
    }

    public int AdjustBudget(int budget) => Mathf.Max(0, Mathf.RoundToInt(budget * budgetMultiplier) + budgetBonus);
}
