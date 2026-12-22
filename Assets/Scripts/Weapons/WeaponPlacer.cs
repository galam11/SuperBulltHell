using System.Collections.Generic;
using UnityEngine;

/// <summary>A weapon chosen for an object on the floor.</summary>
public struct WeaponPlacement
{
    public WeaponDefinition Weapon;
    public WeaponSpawn On;
}

/// <summary>
/// Picks random weapons for a floor from the <see cref="WeaponSpawn"/>s on its objects: only where the player can get to,
/// away from the entrance and stairwell and from each other. Places nothing itself.
/// </summary>
public static class WeaponPlacer
{
    const int MinDistanceFromDoors = 3;
    const int MinDistanceBetween = 3;

    public static List<WeaponPlacement> Choose(FloorGrid grid, IEnumerable<WeaponSpawn> spawns, System.Random rng)
    {
        // Copies of one prefab share its numbers. Sorted, so the same seed gives the same weapons.
        var kinds = new SortedDictionary<string, List<WeaponSpawn>>(System.StringComparer.Ordinal);
        foreach (var spawn in spawns)
        {
            if (!kinds.TryGetValue(spawn.name, out var copies)) kinds[spawn.name] = copies = new List<WeaponSpawn>();
            copies.Add(spawn);
        }

        var placed = new List<WeaponPlacement>();
        var reachable = PathValidator.ReachableCells(grid);
        foreach (var copies in kinds.Values)
        {
            var rules = copies[0];
            int count = rng.Next(rules.weaponsMin, Mathf.Max(rules.weaponsMin, rules.weaponsMax) + 1);
            var free = copies.FindAll(s => CanHold(s, grid, reachable));
            free.Sort((a, b) => Order(CellOf(a), grid).CompareTo(Order(CellOf(b), grid)));
            while (count > 0 && free.Count > 0)
            {
                int index = rng.Next(free.Count);
                var spawn = free[index];
                free.RemoveAt(index);
                if (placed.Exists(p => Distance(CellOf(p.On), CellOf(spawn)) < MinDistanceBetween)) continue;
                count--;
                var weapon = Pick(rules, rng);
                if (weapon != null) placed.Add(new WeaponPlacement { Weapon = weapon, On = spawn });
            }
        }
        return placed;
    }

    static bool CanHold(WeaponSpawn spawn, FloorGrid grid, bool[] reachable)
    {
        bool Reachable(int x, int y) => grid.InGrid(x, y) && reachable[y * grid.Width + x];
        var c = CellOf(spawn);
        bool canReach = spawn.isSolid
            ? Reachable(c.x + 1, c.y) || Reachable(c.x - 1, c.y) || Reachable(c.x, c.y + 1) || Reachable(c.x, c.y - 1)
            : Reachable(c.x, c.y);
        if (!canReach) return false;

        // Not on the floor over a vent; a vent's own prefab may still hold weapons.
        foreach (var point in grid.SpawnPoints)
            if (point.IsVent && point.Cell == c && !spawn.TryGetComponent<SpawnMarker>(out _)) return false;
        return Distance(c, grid.Entrance) >= MinDistanceFromDoors && Distance(c, grid.Exit) >= MinDistanceFromDoors;
    }

    /// <summary>One roll over the chances; null when the roll lands on "nothing".</summary>
    static WeaponDefinition Pick(WeaponSpawn rules, System.Random rng)
    {
        double roll = rng.NextDouble() * Mathf.Max(100f, rules.TotalPercent);
        foreach (var choice in rules.weapons)
        {
            if (choice.weapon == null) continue;
            roll -= choice.percent;
            if (roll < 0) return choice.weapon;
        }
        return null;
    }

    static Vector2Int CellOf(WeaponSpawn spawn) => FloorGrid.CellOf(spawn.transform.position);
    static int Order(Vector2Int c, FloorGrid grid) => c.y * grid.Width + c.x;
    static int Distance(Vector2Int a, Vector2Int b) => Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
}
