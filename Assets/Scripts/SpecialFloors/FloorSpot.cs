using System;
using System.Collections.Generic;
using UnityEngine;

public enum FloorAnchor
{
    Middle = 0,
    Entrance = 1,
    Stairwell = 2,
}

/// <summary>A place on a floor of any size: cells away from the middle, the entrance or the stairwell.</summary>
[Serializable]
public class FloorSpot
{
    public FloorAnchor from;
    [Tooltip("Cells to the right and up.")]
    public Vector2Int offset;

    /// <summary>The open cell closest to this spot.</summary>
    public Vector2Int CellOn(FloorGrid grid) => NearestFree(grid, offset + from switch
    {
        FloorAnchor.Entrance => grid.Entrance,
        FloorAnchor.Stairwell => grid.Exit,
        _ => Middle(grid),
    });

    public static Vector2Int Middle(FloorGrid grid) => new(grid.Width / 2, grid.Height / 2);

    /// <summary>The closest open cell without a desk that is not kept clear for something else.</summary>
    public static Vector2Int NearestFree(FloorGrid grid, Vector2Int wanted)
    {
        var best = wanted;
        int bestDistance = int.MaxValue;
        for (int y = 1; y < grid.Height - 1; y++)
            for (int x = 1; x < grid.Width - 1; x++)
            {
                var cell = new Vector2Int(x, y);
                int distance = (cell - wanted).sqrMagnitude;
                if (distance >= bestDistance || grid.Get(cell) != CellType.Floor) continue;
                if (grid.DeskCells.Contains(cell) || grid.KeepClear.Contains(cell)) continue;
                best = cell;
                bestDistance = distance;
            }
        return best;
    }
}
