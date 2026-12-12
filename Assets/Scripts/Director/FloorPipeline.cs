using System.Collections.Generic;
using UnityEngine;

/// <summary>Everything produced for one floor.</summary>
public class GeneratedFloor
{
    public int Number;
    public bool IsSafe;
    public int Seed;
    public int Attempts;
    public bool UsedFallback;
    public FloorGrid Grid;
    public DirectorResult Director;
    public bool[] Danger;
    public List<Vector2Int> Path;
}

/// <summary>
/// The full PCG pipeline for one floor, with no scene side effects (so the Editor can preview it):
///   1. generate the layout, 2. knapsack director picks patterns, 3. place them under the density cap,
///   4. BFS validates a safe path. If no path, retry with the next seed; after maxAttempts,
///   fall back to a floor with no obstacles.
/// </summary>
public static class FloorPipeline
{
    public static GeneratedFloor Generate(int floor, int seed, FloorSettings floorSettings, RunSettings run,
        DirectorSettings director)
    {
        var result = new GeneratedFloor { Number = floor, IsSafe = run.IsSafeFloor(floor), Seed = seed };
        int budget = run.BudgetFor(floor);

        for (int attempt = 0; attempt <= run.maxAttempts; attempt++)
        {
            bool fallback = attempt == run.maxAttempts;
            var rng = new System.Random(unchecked(seed * 486187739 + attempt * 16777619));
            var grid = FloorGenerator.Generate(floorSettings, rng, obstacles: !fallback);

            DirectorResult picks = null;
            var active = new List<SpawnPoint>();
            if (!result.IsSafe)
            {
                picks = KnapsackDirector.Choose(grid, budget, director, rng);
                KnapsackDirector.Place(picks, grid, director, rng);
                foreach (var point in grid.SpawnPoints)
                    if (point.InUse) active.Add(point);
            }

            var danger = PathValidator.DangerMap(grid, active, run.dangerRadius);
            var path = PathValidator.FindSafePath(grid, danger);

            result.Grid = grid;
            result.Director = picks;
            result.Danger = danger;
            result.Path = path;
            result.Attempts = attempt + 1;
            result.UsedFallback = fallback;
            if (path != null) break;
        }

        if (result.Path == null)
            Debug.LogWarning($"Floor {floor}: no safe path even with the fallback layout.");
        return result;
    }
}
