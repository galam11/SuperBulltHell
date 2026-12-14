using System;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Generates floors. With a <see cref="TowerAsset"/> each floor comes from its section's template or its locked
/// layout; without one, every floor uses <see cref="fallbackFloorSettings"/> (endless demo). Runs the PCG pipeline,
/// makes the result the <see cref="CurrentFloor"/> and announces it with <see cref="Generated"/>.
/// It does not draw anything or spawn anything: views and the HordeManager react to the event.
/// </summary>
public class LevelGenerator : MonoBehaviour
{
    [Tooltip("The designed tower (SuperBulltHell > Tower Builder). Empty = endless descent with the fallback template.")]
    [SerializeField] TowerAsset tower;
    [SerializeField] RunSettings runSettings;
    [SerializeField] DirectorSettings directorSettings;

    [Header("Fallback (no tower / empty section)")]
    [Tooltip("Only a safety net: used for every floor when Tower is empty (endless demo, safe floors from " +
             "RunSettings.safeFloorEvery) and for a tower section whose template is empty. With a full tower it is unused.")]
    [FormerlySerializedAs("floorSettings")]
    [SerializeField] FloorSettings fallbackFloorSettings;

    /// <summary>Template used when there is no tower or a section has none.</summary>
    public FloorSettings FallbackFloorSettings => fallbackFloorSettings;
    public TowerAsset Tower => tower;
    /// <summary>Floors in the tower, 0 = endless.</summary>
    public int TotalFloors => tower != null ? tower.TotalFloors : 0;
    public bool IsLastFloor(int floor) => tower != null && tower.IsLastFloor(floor);
    public GeneratedFloor Current { get; private set; }

    /// <summary>Raised after a floor is generated and set as current.</summary>
    public event Action<GeneratedFloor> Generated;

    public GeneratedFloor Generate(int floorNumber, int seed)
    {
        Current = TowerPipeline.Generate(tower, floorNumber, seed, fallbackFloorSettings, runSettings, directorSettings);
        if (Current.IsLocked && Current.SafePath == null)
            Debug.LogWarning($"Floor {floorNumber} (locked): no safe path from entrance to stairwell. Fix it in the Tower Builder.");
        CurrentFloor.Set(Current.Grid);
        Generated?.Invoke(Current);
        return Current;
    }

    void OnDrawGizmos()
    {
        if (Current != null)
            FloorDebugGizmos.Draw(Current.Grid, Current.DangerCells, Current.SafePath, Current.Director);
    }
}
