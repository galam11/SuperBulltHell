using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>A prefab chosen for an object on the floor, and how it lies there.</summary>
public struct ObjectPlacement
{
    public GameObject Prefab;
    public ObjectSpawn On;
    public Vector2 Position;
    public float Angle;
}

/// <summary>
/// Rolls the <see cref="ObjectSpawn"/>s of a floor: what appears, on which copy and where on it. Creates nothing itself.
/// Things that block the way (prefabs with a <see cref="Desk"/>) stay off the safe path and away from zombie entrances.
/// </summary>
public class ObjectPlacer
{
    const int SpotTries = 12;
    const float DefaultItemRadius = 0.15f;
    /// <summary>Items may cover each other a little: only this part of their radius counts.</summary>
    const float KeepApart = 0.75f;
    const float BlockerToSpawnPoint = 2.5f;
    const int BlockerToDoors = 1;

    readonly FloorGrid grid;
    readonly System.Random rng;
    readonly HashSet<Vector2Int> noBlockers = new();
    readonly HashSet<Vector2Int> covered = new();
    readonly Dictionary<ObjectSpawn, List<(Vector2 position, float radius)>> usedSpots = new();

    public ObjectPlacer(FloorGrid grid, List<Vector2Int> safePath, System.Random rng)
    {
        this.grid = grid;
        this.rng = rng;
        // A hand-made floor may have no safe path: keep at least the walkable way free.
        noBlockers.UnionWith(safePath ?? PathValidator.FindSafePath(grid, null) ?? new List<Vector2Int>());
        noBlockers.UnionWith(grid.DeskCells);
        covered.UnionWith(grid.DeskCells);
        foreach (var point in grid.SpawnPoints)
            for (int i = 0; i < point.Width; i++)
                covered.Add(point.Cell + (point.IsSide ? Vector2Int.up : Vector2Int.right) * i);
    }

    public List<ObjectPlacement> Choose(IEnumerable<ObjectSpawn> spawns)
    {
        // Copies of one prefab share its groups. Sorted, so the same seed gives the same floor.
        var kinds = new SortedDictionary<string, List<ObjectSpawn>>(StringComparer.Ordinal);
        foreach (var spawn in spawns)
        {
            if (IsHidden(spawn)) continue;
            if (!kinds.TryGetValue(spawn.name, out var copies)) kinds[spawn.name] = copies = new List<ObjectSpawn>();
            copies.Add(spawn);
        }

        var placed = new List<ObjectPlacement>();
        foreach (var copies in kinds.Values)
        {
            copies.Sort((a, b) => Order(a).CompareTo(Order(b)));
            foreach (var group in copies[0].groups)
            {
                if (!group.IsUsed) continue;
                if (group.amount == SpawnAmount.PerCopy)
                    foreach (var copy in copies)
                        for (int i = group.RollCount(rng); i > 0; i--)
                            TryPlace(group.Roll(rng), group, copy, placed);
                else
                    SpreadOverFloor(group, copies, placed);
            }
        }
        return placed;
    }

    void SpreadOverFloor(SpawnGroup group, List<ObjectSpawn> copies, List<ObjectPlacement> placed)
    {
        var free = new List<ObjectSpawn>(copies);
        for (int i = group.RollCount(rng); i > 0; i--)
        {
            var prefab = group.Roll(rng);
            bool done = prefab == null;
            while (!done && free.Count > 0)
            {
                int index = rng.Next(free.Count);
                done = TryPlace(prefab, group, free[index], placed);
                free.RemoveAt(index);
            }
        }
    }

    bool TryPlace(GameObject prefab, SpawnGroup group, ObjectSpawn on, List<ObjectPlacement> placed)
    {
        if (prefab == null) return false;
        Vector2 center = on.transform.position;
        var cell = FloorGrid.CellOf(center);
        bool blocks = prefab.TryGetComponent<Desk>(out _);
        if (blocks && !BlockerFits(cell)) return false;

        bool isLoose = prefab.TryGetComponent<LooseItem>(out var loose);
        // Loose things lie on open floor or on a desk, not inside a wall or glass (glass has a tile under it).
        if (isLoose && grid.Get(cell) != CellType.Floor) return false;
        float radius = isLoose ? loose.Radius : DefaultItemRadius;
        if (!usedSpots.TryGetValue(on, out var used)) usedSpots[on] = used = new List<(Vector2, float)>();
        for (int i = 0; i < SpotTries; i++)
        {
            var spot = blocks ? center : center + new Vector2(Between(-0.5f, 0.5f) * on.area.x, Between(-0.5f, 0.5f) * on.area.y);
            if (used.Exists(u => (u.position - spot).magnitude < (u.radius + radius) * KeepApart)) continue;
            used.Add((spot, radius));
            if (blocks)
            {
                noBlockers.Add(cell);
                covered.Add(cell);
            }
            placed.Add(new ObjectPlacement { Prefab = prefab, On = on, Position = spot, Angle = Between(-group.randomTurn, group.randomTurn) });
            return true;
        }
        return false;
    }

    /// <summary>Floor under a desk or a vent, wall under a door: nothing placed on it could be seen.</summary>
    bool IsHidden(ObjectSpawn spawn) =>
        covered.Contains(FloorGrid.CellOf(spawn.transform.position))
        && !spawn.TryGetComponent<Desk>(out _) && !spawn.TryGetComponent<SpawnMarker>(out _);

    bool BlockerFits(Vector2Int cell)
    {
        if (grid.Get(cell) != CellType.Floor || noBlockers.Contains(cell)) return false;
        if (Distance(cell, grid.Entrance) <= BlockerToDoors || Distance(cell, grid.Exit) <= BlockerToDoors) return false;
        foreach (var point in grid.SpawnPoints)
            if ((point.Mouth - FloorGrid.Center(cell)).magnitude < BlockerToSpawnPoint) return false;
        return true;
    }

    float Between(float from, float to) => Mathf.Lerp(from, to, (float)rng.NextDouble());

    int Order(ObjectSpawn spawn)
    {
        var cell = FloorGrid.CellOf(spawn.transform.position);
        return cell.y * grid.Width + cell.x;
    }

    static int Distance(Vector2Int a, Vector2Int b) => Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
}
