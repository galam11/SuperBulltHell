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
    readonly float depth;
    /// <summary>Cells of everything on the floor, by <see cref="ObjectSpawn.KindOf"/>.</summary>
    readonly Dictionary<string, List<Vector2Int>> cellsByKind = new();
    readonly HashSet<Vector2Int> noBlockers = new();
    readonly HashSet<Vector2Int> covered = new();
    readonly Dictionary<ObjectSpawn, List<(Vector2 position, float radius)>> usedSpots = new();

    /// <param name="depth">0 on the first floor, 1 on the last: how far <see cref="NearRule"/>s have fallen apart.</param>
    public ObjectPlacer(FloorGrid grid, List<Vector2Int> safePath, System.Random rng, float depth = 0f)
    {
        this.grid = grid;
        this.rng = rng;
        this.depth = depth;
        // A hand-made floor may have no safe path: keep at least the walkable way free.
        noBlockers.UnionWith(safePath ?? PathValidator.FindSafePath(grid, null) ?? new List<Vector2Int>());
        noBlockers.UnionWith(grid.DeskCells);
        covered.UnionWith(grid.DeskCells);
        foreach (var point in grid.SpawnPoints)
            for (int i = 0; i < point.Width; i++)
                covered.Add(point.Cell + (point.IsSide ? Vector2Int.up : Vector2Int.right) * i);
    }

    /// <summary>Tell the placer about an object that is already on the floor, for <see cref="NearRule"/>s.</summary>
    public void Remember(ObjectSpawn existing) => Remember(ObjectSpawn.KindOf(existing.gameObject), CellOf(existing));

    void Remember(string kind, Vector2Int cell)
    {
        if (!cellsByKind.TryGetValue(kind, out var cells)) cellsByKind[kind] = cells = new List<Vector2Int>();
        cells.Add(cell);
    }

    public List<ObjectPlacement> Choose(IEnumerable<ObjectSpawn> spawns)
    {
        // Objects of one kind share their groups (Tile Alt holds what Tile asks for). Sorted, so the same seed gives the same floor.
        var kinds = new SortedDictionary<string, List<ObjectSpawn>>(StringComparer.Ordinal);
        foreach (var spawn in spawns)
        {
            if (IsHidden(spawn)) continue;
            string kind = ObjectSpawn.KindOf(spawn.gameObject);
            if (!kinds.TryGetValue(kind, out var copies)) kinds[kind] = copies = new List<ObjectSpawn>();
            copies.Add(spawn);
        }

        var placed = new List<ObjectPlacement>();
        foreach (var copies in kinds.Values)
        {
            copies.Sort((a, b) => Order(a).CompareTo(Order(b)));
            foreach (var group in GroupsOf(copies))
            {
                if (!group.IsUsed) continue;
                if (group.amount == SpawnAmount.PerCopy)
                    foreach (var copy in copies)
                        for (int i = group.RollCount(rng); i > 0; i--)
                            TryPlace(group.Roll(rng), group, copy, IsScattered(group), placed);
                else
                    SpreadOverFloor(group, copies, placed);
            }
        }
        return placed;
    }

    /// <summary>The groups of every different prefab among the copies, each once.</summary>
    static List<SpawnGroup> GroupsOf(List<ObjectSpawn> copies)
    {
        var byPrefab = new SortedDictionary<string, List<SpawnGroup>>(StringComparer.Ordinal);
        foreach (var copy in copies)
            if (copy.IsUsed) byPrefab.TryAdd(copy.name, copy.groups);
        var groups = new List<SpawnGroup>();
        foreach (var list in byPrefab.Values) groups.AddRange(list);
        return groups;
    }

    void SpreadOverFloor(SpawnGroup group, List<ObjectSpawn> copies, List<ObjectPlacement> placed)
    {
        var free = new List<ObjectSpawn>(copies);
        for (int i = group.RollCount(rng); i > 0; i--)
        {
            var prefab = group.Roll(rng);
            if (prefab == null) continue;
            bool scattered = IsScattered(group);
            // A copy that does not fit this thing may still fit the next one, so only used copies leave the list.
            var untried = new List<ObjectSpawn>(free);
            while (untried.Count > 0)
            {
                int index = rng.Next(untried.Count);
                var copy = untried[index];
                untried[index] = untried[^1];
                untried.RemoveAt(untried.Count - 1);
                if (!TryPlace(prefab, group, copy, scattered, placed)) continue;
                free.Remove(copy);
                break;
            }
        }
    }

    /// <summary>True if this thing goes anywhere, ignoring the group's <see cref="NearRule"/> (or there is none).</summary>
    bool IsScattered(SpawnGroup group) => !group.near.IsUsed || rng.NextDouble() * 100.0 < group.near.ScatteredPercent(depth);

    bool TryPlace(GameObject prefab, SpawnGroup group, ObjectSpawn on, bool scattered, List<ObjectPlacement> placed)
    {
        if (prefab == null) return false;
        Vector2 center = on.transform.position;
        var cell = FloorGrid.CellOf(center);
        bool blocks = prefab.TryGetComponent<Desk>(out _);
        if (blocks && !BlockerFits(cell)) return false;
        Vector2Int neighbour = default;
        if (!scattered && !FindNear(group.near, cell, out neighbour)) return false;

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
            Remember(ObjectSpawn.KindOf(prefab), cell);
            placed.Add(new ObjectPlacement { Prefab = prefab, On = on, Position = spot, Angle = AngleFor(group, scattered, cell, neighbour) });
            return true;
        }
        return false;
    }

    /// <summary>The closest object the rule asks for, if one is close enough (sideways or up and down, not diagonal).</summary>
    bool FindNear(NearRule rule, Vector2Int cell, out Vector2Int found)
    {
        found = default;
        int best = rule.distance + 1;
        foreach (var wanted in rule.objects)
        {
            if (wanted == null || !cellsByKind.TryGetValue(ObjectSpawn.KindOf(wanted), out var cells)) continue;
            foreach (var other in cells)
            {
                int steps = Mathf.Abs(other.x - cell.x) + Mathf.Abs(other.y - cell.y);
                if (steps >= best) continue;
                best = steps;
                found = other;
            }
        }
        return best <= rule.distance;
    }

    float AngleFor(SpawnGroup group, bool scattered, Vector2Int cell, Vector2Int neighbour)
    {
        if (!group.near.IsUsed || !group.near.faceIt) return Between(-group.randomTurn, group.randomTurn);
        if (scattered) return Between(-180f, 180f); // thrown around
        return Vector2.SignedAngle(Vector2.down, neighbour - cell) + Between(-group.randomTurn, group.randomTurn);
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

    static Vector2Int CellOf(ObjectSpawn spawn) => FloorGrid.CellOf(spawn.transform.position);

    int Order(ObjectSpawn spawn)
    {
        var cell = CellOf(spawn);
        return cell.y * grid.Width + cell.x;
    }

    static int Distance(Vector2Int a, Vector2Int b) => Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
}
