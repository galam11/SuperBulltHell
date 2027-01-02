using System.Collections.Generic;
using UnityEngine;

/// <summary>Everything produced for one floor.</summary>
public class GeneratedFloor
{
    public int FloorNumber;
    /// <summary>No horde on this floor.</summary>
    public bool NoZombies;
    /// <summary>What makes this floor special, or null on a normal floor.</summary>
    public SpecialFloor Special;
    /// <summary>Template the floor came from (desk tuning etc.). </summary>
    public FloorSettings Template;
    /// <summary>Horde rules of the tower this floor belongs to.</summary>
    public TowerRules Rules;
    /// <summary>Prefab set to build this floor from (section override, else the template's). Null = the scene default.</summary>
    public EnvironmentPrefabs Environment;
    /// <summary>The special floor's own music, else the template's. Null = none.</summary>
    public MusicTrack Music => Special != null && Special.music != null ? Special.music : Template != null ? Template.music : null;
    /// <summary>Tower section name, empty without a tower.</summary>
    public string SectionName = "";
    /// <summary>Floors in the tower, 0 = endless (no tower).</summary>
    public int TowerFloorCount;
    /// <summary>True when the floor is a fixed, hand-painted layout (no director).</summary>
    public bool IsHandMade;
    public int Seed;
    public int Attempts;
    public bool UsedEmptyLayout;
    public FloorGrid Grid;
    public DirectorResult Director;
    public bool[] DangerCells;
    public List<Vector2Int> SafePath;
}

/// <summary>
/// The full PCG pipeline for one floor, with no scene side effects (so the Editor can preview it):
///   1. generate the layout, 2. knapsack director picks patterns, 3. place them under the density cap,
///   4. BFS validates a safe path. If no path, retry with the next seed; after maxAttempts,
///   fall back to a floor with no obstacles.
/// </summary>
public static class FloorPipeline
{
    public static GeneratedFloor Generate(int floor, int seed, FloorSettings template, RunSettings run,
        TowerRules rules, TowerSection section, bool noZombies)
    {
        var result = new GeneratedFloor { FloorNumber = floor, NoZombies = noZombies, Seed = seed, Template = template, Rules = rules,
            Environment = template != null ? template.environment : null };
        int zoneDensityCap = rules.ZoneDensityCapFor(floor, section);
        int budget = template.AdjustBudget(rules.BudgetFor(floor, section));

        for (int attempt = 0; attempt <= run.maxGenerateAttempts; attempt++)
        {
            bool fallback = attempt == run.maxGenerateAttempts;
            var rng = new System.Random(unchecked(seed * 486187739 + attempt * 16777619));
            var grid = FloorGenerator.Generate(template, rng, obstacles: !fallback, extraSpawnRooms: rules.ExtraSpawnRoomsFor(floor));

            DirectorResult picks = null;
            var active = new List<SpawnPoint>();
            if (!result.NoZombies)
            {
                picks = KnapsackDirector.Choose(grid, budget, zoneDensityCap, rules, rng, template);
                KnapsackDirector.Place(picks, grid, zoneDensityCap, rng);
                foreach (var point in grid.SpawnPoints)
                    if (point.InUse) active.Add(point);
            }

            var danger = PathValidator.DangerMap(grid, active, run.dangerRadius);
            var path = PathValidator.FindSafePath(grid, danger);

            result.Grid = grid;
            result.Director = picks;
            result.DangerCells = danger;
            result.SafePath = path;
            result.Attempts = attempt + 1;
            result.UsedEmptyLayout = fallback;
            if (path != null) break;
        }

        if (result.SafePath == null)
            Debug.LogWarning($"Floor {floor}: no safe path even with the fallback layout.");
        return result;
    }

    /// <summary>
    /// A fixed floor: the layout's own cells and spawns, and the patterns written on each spawn
    /// (whether or not the tower lists them). <paramref name="objects"/> = what was placed on it by hand. No director, no retries; a missing safe path is only warned.
    /// </summary>
    public static GeneratedFloor FromLayout(int floor, FloorLayout layout, FloorSettings template, RunSettings run,
        TowerRules rules, TowerSection section, bool noZombies, FloorObjects objects = null)
    {
        var grid = layout.ToGrid();
        if (objects != null) grid.ObjectCells.AddRange(objects.BlockedCells());
        var result = new GeneratedFloor
        {
            FloorNumber = floor, NoZombies = noZombies, Template = template, Rules = rules, Environment = template != null ? template.environment : null, Grid = grid, Attempts = 1, IsHandMade = true,
        };

        var active = new List<SpawnPoint>();
        if (!noZombies)
        {
            var picks = new DirectorResult { DensityCap = grid.Zones.Count * rules.ZoneDensityCapFor(floor, section) };
            for (int i = 0; i < layout.spawns.Count; i++)
            {
                var spec = layout.spawns[i];
                var pattern = spec.FindPattern(rules);
                if (pattern == null) continue;

                var point = grid.SpawnPoints[i];
                var partner = spec.partnerIndex >= 0 && spec.partnerIndex < grid.SpawnPoints.Count && spec.partnerIndex != i
                    ? grid.SpawnPoints[spec.partnerIndex] : null;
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

        result.DangerCells = PathValidator.DangerMap(grid, active, run.dangerRadius);
        result.SafePath = PathValidator.FindSafePath(grid, result.DangerCells);
        return result;
    }
}
