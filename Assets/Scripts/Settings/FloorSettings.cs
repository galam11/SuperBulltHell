using UnityEngine;

/// <summary>
/// A procedural floor template: size, zones, spawns and obstacles. The Tower Builder uses one per section;
/// with no tower, the LevelGenerator's own FloorSettings is used for every floor.
/// </summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Settings/Floor", fileName = "FloorSettings")]
public class FloorSettings : ScriptableObject
{
    [Header("Floor kind")]
    [Tooltip("Survivors floor: no zombies, HP restored. In a tower this replaces RunSettings.safeEvery.")]
    public bool safeFloor;

    [Header("Size (cells, 1 cell = 1 unit)")]
    [Min(12)] public int width = 28;
    [Min(8)] public int height = 16;
    [Tooltip("Vertical strips the floor is split into. The director's density cap applies per zone.")]
    [Min(1)] public int zoneCount = 3;
    [Tooltip("Columns next to the entrance and exit kept free of obstacles and spawns.")]
    [Min(2)] public int padColumns = 4;

    [Header("Spawns")]
    [Range(0f, 1f)] public float ventChance = 0.6f;

    [Header("Obstacles")]
    [Min(0)] public int deskClustersMin = 2;
    [Min(0)] public int deskClustersMax = 4;
    [Min(0)] public int interiorWallsMax = 2;
    [Min(0)] public int glassMin = 1;
    [Min(0)] public int glassMax = 3;

    [Header("Desks")]
    [Tooltip("Zombie hits before a desk breaks.")]
    [Min(1)] public int deskHp = 6;
    [Tooltip("How far (units) one zombie hit shoves a desk.")]
    [Min(0f)] public float deskShove = 0.06f;
}
