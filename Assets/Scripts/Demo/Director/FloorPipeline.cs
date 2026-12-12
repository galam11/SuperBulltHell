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
    public static int BudgetFor(int floor, RunConfig run) =>
        Mathf.Min(run.maxBudget, run.baseBudget + run.budgetPerFloor * Mathf.Max(0, floor - 1));

    public static bool IsSafeFloor(int floor, RunConfig run) => run.safeEvery > 0 && floor % run.safeEvery == 0;

    public static GeneratedFloor Generate(int floor, int seed, FloorConfig floorCfg, RunConfig run,
        DirectorConfig directorCfg, IReadOnlyList<HordePattern> catalog)
    {
        var result = new GeneratedFloor { Number = floor, IsSafe = IsSafeFloor(floor, run), Seed = seed };
        int budget = BudgetFor(floor, run);

        for (int attempt = 0; attempt <= run.maxAttempts; attempt++)
        {
            bool fallback = attempt == run.maxAttempts;
            var rng = new System.Random(unchecked(seed * 486187739 + attempt * 16777619));
            var grid = FloorGenerator.Generate(floorCfg, rng, obstacles: !fallback);

            DirectorResult director = null;
            var active = new List<SpawnPoint>();
            if (!result.IsSafe)
            {
                director = KnapsackDirector.Choose(catalog, grid, budget, directorCfg, rng);
                KnapsackDirector.Place(director, grid, directorCfg, rng);
                foreach (var point in grid.SpawnPoints)
                    if (point.InUse) active.Add(point);
            }

            var danger = PathValidator.DangerMap(grid, active, run.dangerRadius);
            var path = PathValidator.FindSafePath(grid, danger);

            result.Grid = grid;
            result.Director = director;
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
