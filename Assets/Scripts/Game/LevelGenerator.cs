using System;
using UnityEngine;

/// <summary>
/// Generates floors. Runs the PCG pipeline (layout -> knapsack director -> BFS validation),
/// makes the result the <see cref="CurrentFloor"/> and announces it with <see cref="Generated"/>.
/// It does not draw anything or spawn anything: views and the HordeManager react to the event.
/// </summary>
public class LevelGenerator : MonoBehaviour
{
    [SerializeField] FloorSettings floorSettings;
    [SerializeField] RunSettings runSettings;
    [SerializeField] DirectorSettings directorSettings;

    public FloorSettings FloorSettings => floorSettings;
    public GeneratedFloor Current { get; private set; }

    /// <summary>Raised after a floor is generated and set as current.</summary>
    public event Action<GeneratedFloor> Generated;

    public GeneratedFloor Generate(int floorNumber, int seed)
    {
        Current = FloorPipeline.Generate(floorNumber, seed, floorSettings, runSettings, directorSettings);
        CurrentFloor.Set(Current.Grid);
        Generated?.Invoke(Current);
        return Current;
    }

    void OnDrawGizmos()
    {
        if (Current != null)
            FloorDebugGizmos.Draw(Current.Grid, Current.Danger, Current.Path, Current.Director);
    }
}
