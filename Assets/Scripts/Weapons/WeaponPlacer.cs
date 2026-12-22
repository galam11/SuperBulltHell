using System.Collections.Generic;
using UnityEngine;

/// <summary>A weapon chosen for a cell of the floor.</summary>
public struct WeaponPlacement
{
    public WeaponDefinition Weapon;
    public WeaponSurface Surface;
    public Vector2Int Cell;
}

/// <summary>
/// Picks random weapons for a floor from a <see cref="WeaponSpawnTable"/>: only cells the player can reach, away from
/// the entrance and stairwell and from each other. Plain C#, no scene side effects.
/// </summary>
public static class WeaponPlacer
{
    const int MinDistanceFromDoors = 3;
    const int MinDistanceBetween = 3;

    public static List<WeaponPlacement> Choose(FloorGrid grid, WeaponSpawnTable table, System.Random rng)
    {
        var placed = new List<WeaponPlacement>();
        if (table == null) return placed;
        var reachable = PathValidator.ReachableCells(grid);
        foreach (var entry in table.surfaces)
        {
            var cells = Cells(grid, entry.surface, reachable);
            int count = rng.Next(entry.weaponsMin, Mathf.Max(entry.weaponsMin, entry.weaponsMax) + 1);
            while (count > 0 && cells.Count > 0)
            {
                int index = rng.Next(cells.Count);
                var cell = cells[index];
                cells.RemoveAt(index);
                if (placed.Exists(p => Distance(p.Cell, cell) < MinDistanceBetween)) continue;
                var weapon = Pick(entry.weapons, rng);
                if (weapon == null) break;
                placed.Add(new WeaponPlacement { Weapon = weapon, Surface = entry.surface, Cell = cell });
                count--;
            }
        }
        return placed;
    }

    static List<Vector2Int> Cells(FloorGrid grid, WeaponSurface surface, bool[] reachable)
    {
        bool Reachable(int x, int y) => grid.InGrid(x, y) && reachable[y * grid.Width + x];
        var cells = new List<Vector2Int>();
        if (surface == WeaponSurface.Desk)
        {
            // The player stands next to the desk, so one free side is enough.
            foreach (var c in grid.DeskCells)
                if (Reachable(c.x + 1, c.y) || Reachable(c.x - 1, c.y) || Reachable(c.x, c.y + 1) || Reachable(c.x, c.y - 1))
                    cells.Add(c);
        }
        else
        {
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                    if (Reachable(x, y)) cells.Add(new Vector2Int(x, y));
            foreach (var spawn in grid.SpawnPoints)
                if (spawn.IsVent) cells.Remove(spawn.Cell);
        }
        cells.RemoveAll(c => Distance(c, grid.Entrance) < MinDistanceFromDoors || Distance(c, grid.Exit) < MinDistanceFromDoors);
        return cells;
    }

    static WeaponDefinition Pick(List<WeightedWeapon> weapons, System.Random rng)
    {
        float total = 0f;
        foreach (var choice in weapons)
            if (choice.weapon != null) total += choice.weight;
        if (total <= 0f) return null;
        double roll = rng.NextDouble() * total;
        WeaponDefinition last = null;
        foreach (var choice in weapons)
        {
            if (choice.weapon == null || choice.weight <= 0f) continue;
            last = choice.weapon;
            roll -= choice.weight;
            if (roll < 0) break;
        }
        return last;
    }

    static int Distance(Vector2Int a, Vector2Int b) => Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
}
