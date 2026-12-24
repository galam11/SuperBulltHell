using System;
using UnityEngine;

/// <summary>A group of survivors waiting next to the stairwell.</summary>
[Serializable]
public class SurvivorsPart : FloorPart
{
    [Min(1)] public int survivors = 5;

    public override string Describe() => $"{survivors} survivors";

    public override FloorPartRun Play(SpecialFloorRunner floor)
    {
        var decals = DecalLayer.Instance;
        if (decals == null) return null;
        // The columns next to the stairwell are always clear of obstacles. Decals are cleared each floor.
        var grid = floor.Floor.Grid;
        Vector2 exit = FloorGrid.Center(grid.Exit);
        for (int i = 0; i < survivors; i++)
        {
            float y = Mathf.Clamp(exit.y + (i - survivors / 2) * 0.8f, 1.6f, grid.Height - 1.6f);
            float x = exit.x - 1.6f - (i % 2) * 0.6f;
            decals.Add(decals.Get(p => p.survivor), new Vector2(x, y));
        }
        return null;
    }
}
