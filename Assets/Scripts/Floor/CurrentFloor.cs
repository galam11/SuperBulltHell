using System;
using UnityEngine;

/// <summary>
/// The floor everything currently lives on. Set by the <see cref="LevelGenerator"/>;
/// read by systems that need the grid (zombies, player collision, shots) without a direct reference.
/// </summary>
public static class CurrentFloor
{
    public static FloorGrid Grid { get; private set; }

    /// <summary>Raised after a new grid becomes current.</summary>
    public static event Action<FloorGrid> Changed;

    public static void Set(FloorGrid grid)
    {
        Grid = grid;
        Changed?.Invoke(grid);
    }

    // Reset statics when domain reload is disabled (Enter Play Mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Grid = null;
        Changed = null;
    }
}
