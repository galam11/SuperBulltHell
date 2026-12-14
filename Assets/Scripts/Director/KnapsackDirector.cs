using System.Collections.Generic;
using UnityEngine;

/// <summary>One chosen pattern instance.</summary>
public class DirectorPick
{
    public HordePattern Pattern;
    /// <summary>0 for the first copy of a pattern, 1 for the second...</summary>
    public int Copy;
    /// <summary>Interest after jitter and repeat decay (the knapsack value).</summary>
    public float Value;
    public bool Placed;
    public int Zone = -1;
    public SpawnPoint Point;
    public SpawnPoint Partner;
    /// <summary>Game seconds before the first zombie. Negative = random (HordeSettings.startDelay).</summary>
    public float StartDelay = -1f;
}

/// <summary>What the director chose for one floor: every pick, the budget it spent and the zone densities.</summary>
public class DirectorResult
{
    public int Budget;
    public int Spent;
    public int DensityCap;
    public int DensityUsed;
    public float TotalValue;
    public readonly List<DirectorPick> Picks = new();
    /// <summary>Patterns the director considered this floor and their jittered interest.</summary>
    public readonly List<(HordePattern pattern, float value)> Candidates = new();
}

/// <summary>
/// The PCG director. Chooses which horde patterns a floor gets with a 0/1 knapsack:
///   - capacity 1: the floor's budget (pattern cost),
///   - capacity 2: total density (zones x per-zone cap), so the floor can never be too crowded,
///   - value: pattern interest with random jitter; every extra copy of the same pattern is worth
///     repeatDecay times less, which rewards variety.
/// Because copy values are decreasing for identical weights, the DP always takes copies in order.
/// Then <see cref="Place"/> assigns picks to spawn points, keeping each zone under its density cap.
/// </summary>
public static class KnapsackDirector
{
    /// <param name="template">Optional: only patterns it allows are considered.</param>
    public static DirectorResult Choose(FloorGrid grid, int budget, DirectorSettings settings, System.Random rng,
        FloorSettings template = null)
    {
        var result = new DirectorResult
        {
            Budget = budget,
            DensityCap = grid.Zones.Count * settings.zoneDensityCap,
        };

        // Count what this floor can host so we never pick something impossible to place.
        int wallPoints = 0, ventPoints = 0;
        foreach (var p in grid.SpawnPoints)
        {
            if (p.IsVent) ventPoints++;
            else wallPoints++;
        }

        // Build the item list: each copy of a pattern is a separate 0/1 item.
        var items = new List<DirectorPick>();
        foreach (var pattern in settings.patterns)
        {
            if (template != null && !template.Allows(pattern.name)) continue;
            int available = pattern.placement switch
            {
                PatternPlacement.Wall => wallPoints,
                PatternPlacement.Vent => ventPoints,
                PatternPlacement.Pair => wallPoints / 2,
                _ => wallPoints + ventPoints,
            };
            int copies = Mathf.Min(settings.maxCopies, available);
            if (copies <= 0 || pattern.cost > budget || pattern.density > settings.zoneDensityCap) continue;

            float jitter = 1f + (float)(rng.NextDouble() * 2.0 - 1.0) * settings.interestJitter;
            float value = pattern.interest * jitter;
            result.Candidates.Add((pattern, value));

            for (int k = 0; k < copies; k++)
            {
                items.Add(new DirectorPick { Pattern = pattern, Copy = k, Value = value });
                value *= settings.repeatDecay;
            }
        }

        int B = budget, D = result.DensityCap;
        int n = items.Count;
        var best = new float[B + 1, D + 1];
        var keep = new bool[n, B + 1, D + 1];

        // Classic 0/1 knapsack with two capacities, iterating capacities downward.
        for (int i = 0; i < n; i++)
        {
            int w = items[i].Pattern.cost, d = items[i].Pattern.density;
            float v = items[i].Value;
            for (int b = B; b >= w; b--)
                for (int c = D; c >= d; c--)
                {
                    float candidate = best[b - w, c - d] + v;
                    if (candidate > best[b, c] + 1e-5f)
                    {
                        best[b, c] = candidate;
                        keep[i, b, c] = true;
                    }
                }
        }

        // Walk back from the full capacities to recover the chosen items.
        int rb = B, rc = D;
        for (int i = n - 1; i >= 0; i--)
        {
            if (!keep[i, rb, rc]) continue;
            var item = items[i];
            result.Picks.Add(item);
            rb -= item.Pattern.cost;
            rc -= item.Pattern.density;
        }

        result.Picks.Reverse();
        foreach (var pick in result.Picks)
        {
            result.Spent += pick.Pattern.cost;
            result.DensityUsed += pick.Pattern.density;
            result.TotalValue += pick.Value;
        }
        return result;
    }

    /// <summary>
    /// Assign picks to spawn points. Hardest placements first (pairs, vents), then by density.
    /// Each pick goes to the least crowded zone that still has room under the cap and a free point.
    /// </summary>
    public static void Place(DirectorResult result, FloorGrid grid, DirectorSettings settings, System.Random rng)
    {
        foreach (var zone in grid.Zones) zone.Density = 0;
        foreach (var point in grid.SpawnPoints) point.InUse = false;

        var order = new List<DirectorPick>(result.Picks);
        order.Sort((a, b) =>
        {
            int pa = PlacementRank(a.Pattern.placement), pb = PlacementRank(b.Pattern.placement);
            return pa != pb ? pa.CompareTo(pb) : b.Pattern.density.CompareTo(a.Pattern.density);
        });

        var zones = new List<Zone>(grid.Zones);
        foreach (var pick in order)
        {
            // Least crowded zones first, random tie-break.
            Shuffle(zones, rng);
            zones.Sort((a, b) => a.Density.CompareTo(b.Density));

            foreach (var zone in zones)
            {
                if (zone.Density + pick.Pattern.density > settings.zoneDensityCap) continue;
                if (!TryAssign(pick, grid, zone, rng)) continue;

                zone.Density += pick.Pattern.density;
                pick.Placed = true;
                pick.Zone = zone.Index;
                break;
            }
        }

        // Refund what could not be placed so the numbers on the HUD are honest.
        result.Spent = 0;
        result.DensityUsed = 0;
        result.TotalValue = 0f;
        foreach (var pick in result.Picks)
        {
            if (!pick.Placed) continue;
            result.Spent += pick.Pattern.cost;
            result.DensityUsed += pick.Pattern.density;
            result.TotalValue += pick.Value;
        }
    }

    static bool TryAssign(DirectorPick pick, FloorGrid grid, Zone zone, System.Random rng)
    {
        SpawnPoint top = null, bottom = null, side = null, vent = null;
        foreach (var p in grid.SpawnPoints)
        {
            if (p.Zone != zone.Index || p.InUse) continue;
            if (p.IsVent) vent ??= p;
            else if (p.IsTop) top ??= p;
            else if (p.IsBottom) bottom ??= p;
            else side ??= p;
        }

        // Any free wall spawn of the zone, picked at random.
        SpawnPoint wall = null;
        int seen = 0;
        foreach (var candidate in new[] { top, bottom, side })
            if (candidate != null && rng.Next(++seen) == 0) wall = candidate;

        switch (pick.Pattern.placement)
        {
            case PatternPlacement.Pair:
                if (top == null || bottom == null) return false;
                pick.Point = top;
                pick.Partner = bottom;
                top.InUse = bottom.InUse = true;
                return true;
            case PatternPlacement.Vent:
                if (vent == null) return false;
                pick.Point = vent;
                break;
            case PatternPlacement.Wall:
                if (wall == null) return false;
                pick.Point = wall;
                break;
            default:
                pick.Point = vent != null && (wall == null || rng.NextDouble() < 0.5) ? vent : wall;
                if (pick.Point == null) return false;
                break;
        }
        pick.Point.InUse = true;
        return true;
    }

    static int PlacementRank(PatternPlacement placement) => placement switch
    {
        PatternPlacement.Pair => 0,
        PatternPlacement.Vent => 1,
        PatternPlacement.Wall => 2,
        _ => 3,
    };

    static void Shuffle<T>(List<T> list, System.Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
