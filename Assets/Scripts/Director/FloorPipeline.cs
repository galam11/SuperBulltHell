using System.Collections.Generic;
using UnityEngine;

/// <summary>Everything produced for one floor.</summary>
public class GeneratedFloor
{
    public int Number;
    public bool IsSafe;
    /// <summary>Template the floor came from (desk tuning etc.). Locked floors keep their section's template.</summary>
    public FloorSettings Template;
    /// <summary>Tower section name, empty without a tower.</summary>
    public string SectionName = "";
    /// <summary>Floors in the tower, 0 = endless (no tower).</summary>
    public int TowerFloors;
    /// <summary>True when the floor is a fixed, hand-edited layout (no director).</summary>
    public bool Locked;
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
        DirectorSettings director, bool isSafe)
    {
        var result = new GeneratedFloor { Number = floor, IsSafe = isSafe, Seed = seed, Template = floorSettings };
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

    /// <summary>
    /// A fixed floor: the layout's own cells and spawns, and the patterns written on each spawn
    /// (resolved by name in the director catalog). No director, no retries; a missing safe path is only warned.
    /// </summary>
    public static GeneratedFloor FromLayout(int floor, FloorLayout layout, FloorSettings template, RunSettings run,
        DirectorSettings director, bool isSafe)
    {
        var grid = layout.ToGrid();
        var result = new GeneratedFloor
        {
            Number = floor, IsSafe = isSafe, Template = template, Grid = grid, Attempts = 1, Locked = true,
        };

        var active = new List<SpawnPoint>();
        if (!isSafe)
        {
            var picks = new DirectorResult { DensityCap = grid.Zones.Count * director.zoneDensityCap };
            for (int i = 0; i < layout.spawns.Count; i++)
            {
                var spec = layout.spawns[i];
                var pattern = director.Find(spec.pattern);
                if (pattern == null) continue;

                var point = grid.SpawnPoints[i];
                var partner = spec.partner >= 0 && spec.partner < grid.SpawnPoints.Count && spec.partner != i
                    ? grid.SpawnPoints[spec.partner] : null;
                var pick = new DirectorPick
                {
                    Pattern = pattern, Value = pattern.interest, Placed = true, Zone = Mathf.Max(0, point.Zone),
                    Point = point, Partner = partner, StartDelay = spec.startDelay,
                };
                point.InUse = true;
                if (partner != null) partner.InUse = true;
                if (pick.Zone < grid.Zones.Count) grid.Zones[pick.Zone].Density += pattern.density;

                picks.Picks.Add(pick);
                picks.Spent += pattern.cost;
                picks.DensityUsed += pattern.density;
                picks.TotalValue += pattern.interest;
            }
            picks.Budget = picks.Spent;
            result.Director = picks;
            foreach (var point in grid.SpawnPoints)
                if (point.InUse) active.Add(point);
        }

        result.Danger = PathValidator.DangerMap(grid, active, run.dangerRadius);
        result.Path = PathValidator.FindSafePath(grid, result.Danger);
        if (result.Path == null)
            Debug.LogWarning($"Floor {floor} (locked): no safe path from entrance to stairwell.");
        return result;
    }
}
