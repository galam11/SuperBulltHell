using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>A prefab chosen for an object on the floor, and how it lies there.</summary>
public struct ObjectPlacement
{
    public GameObject Prefab;
    /// <summary>The object it lies on. Null = the floor beside the object that asked for it.</summary>
    public ObjectSpawn On;
    public Vector2 Position;
    public float Angle;
}

/// <summary>
/// Rolls the <see cref="ObjectSpawn"/>s of a floor: what appears, on which copy and where on it. Creates nothing itself.
/// Things that block the way (prefabs with a <see cref="Desk"/>) stay off the safe path and away from zombie entrances. Weapons and items
/// (<see cref="Pickup"/>) lie where the player can get to, away from the entrance, the stairwell and each other.
/// </summary>
public class ObjectPlacer
{
    const int SpotTries = 12;
    const float DefaultItemRadius = 0.15f;
    /// <summary>Items may cover each other a little: only this part of their radius counts.</summary>
    const float KeepApart = 0.75f;
    const float BlockerToSpawnPoint = 2.5f;
    const int BlockerToDoors = 1;
    const int PickupToDoors = 3;
    const int PickupToPickup = 3;
    static readonly Vector2 FloorSpotArea = new(0.7f, 0.7f);

    readonly FloorGrid grid;
    readonly System.Random rng;
    readonly float depth;
    readonly List<Vector2Int> floorCells = new();
    readonly HashSet<Vector2Int> noBlockers = new();
    readonly HashSet<Vector2Int> blockers = new();
    readonly List<Vector2Int> pickupCells = new();
    readonly HashSet<Vector2Int> covered = new();
    readonly Dictionary<Vector2Int, List<(Vector2 position, float radius)>> usedSpots = new();

    /// <param name="depth">0 on the first floor, 1 on the last: how much of what belongs beside something is scattered.</param>
    public ObjectPlacer(FloorGrid grid, List<Vector2Int> safePath, System.Random rng, float depth = 0f)
    {
        this.grid = grid;
        this.rng = rng;
        this.depth = depth;
        // A hand-made floor may have no safe path: keep at least the walkable way free.
        noBlockers.UnionWith(safePath ?? PathValidator.FindSafePath(grid, null) ?? new List<Vector2Int>());
        noBlockers.UnionWith(grid.DeskCells);
        covered.UnionWith(grid.DeskCells);
        covered.UnionWith(grid.KeepClear);
        blockers.UnionWith(grid.DeskCells);
        foreach (var point in grid.SpawnPoints)
            for (int i = 0; i < point.Width; i++)
                covered.Add(point.Cell + (point.IsSide ? Vector2Int.up : Vector2Int.right) * i);
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
                if (grid.Get(x, y) == CellType.Floor) floorCells.Add(new Vector2Int(x, y));
    }

    public List<ObjectPlacement> Choose(IEnumerable<ObjectSpawn> spawns)
    {
        // Objects of one kind share their groups (Tile Alt holds what Tile asks for). Sorted, so the same seed gives the same floor.
        var kinds = new SortedDictionary<string, List<ObjectSpawn>>(StringComparer.Ordinal);
        foreach (var spawn in spawns)
        {
            if (IsHidden(spawn)) continue;
            string kind = spawn.Kind;
            if (!kinds.TryGetValue(kind, out var copies)) kinds[kind] = copies = new List<ObjectSpawn>();
            copies.Add(spawn);
        }

        var placed = new List<ObjectPlacement>();
        foreach (var copies in kinds.Values) copies.Sort((a, b) => Order(a).CompareTo(Order(b)));
        // Pickups last: only then is it known which cells the blocking things leave open.
        ChooseGroups(kinds.Values, g => !HasPickup(g), placed);
        ChooseGroups(kinds.Values, HasPickup, placed);
        return placed;
    }

    void ChooseGroups(IEnumerable<List<ObjectSpawn>> kinds, Predicate<SpawnGroup> wanted, List<ObjectPlacement> placed)
    {
        foreach (var copies in kinds)
            foreach (var group in GroupsOf(copies))
            {
                if (!group.IsUsed || !wanted(group)) continue;
                if (group.amount == SpawnAmount.PerCopy)
                    foreach (var copy in copies)
                        for (int i = group.RollCount(rng); i > 0; i--)
                            TryPlace(group.Roll(rng), group, copy, placed);
                else
                    SpreadOverFloor(group, copies, placed);
            }
    }

    static bool HasPickup(SpawnGroup group) => group.choices.Exists(c => c.prefab != null && c.prefab.TryGetComponent<Pickup>(out _));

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
            // A copy that does not fit this thing may still fit the next one, so only used copies leave the list.
            var untried = new List<ObjectSpawn>(free);
            while (untried.Count > 0)
            {
                int index = rng.Next(untried.Count);
                var copy = untried[index];
                untried[index] = untried[^1];
                untried.RemoveAt(untried.Count - 1);
                if (!TryPlace(prefab, group, copy, placed)) continue;
                free.Remove(copy);
                break;
            }
        }
    }

    bool TryPlace(GameObject prefab, SpawnGroup group, ObjectSpawn source, List<ObjectPlacement> placed)
    {
        if (prefab == null) return false;
        if (group.place == SpawnPlace.BesideIt) return TryPlaceBeside(prefab, group, source.CellsOnFloor, placed);
        return !IsHidden(source) && TryPlaceAt(prefab, source.transform.position, source.AreaOnFloor, source, Turn(group), placed);
    }

    /// <summary>Put it on a random free floor cell next to the object, or anywhere when it is scattered.</summary>
    bool TryPlaceBeside(GameObject prefab, SpawnGroup group, RectInt source, List<ObjectPlacement> placed)
    {
        var rule = group.beside;
        bool scattered = rng.NextDouble() * 100.0 < rule.ScatteredPercent(depth);
        var cells = scattered ? new List<Vector2Int>(floorCells) : floorCells.FindAll(c => !source.Contains(c) && Steps(c, Nearest(source, c)) <= rule.distance);
        while (cells.Count > 0)
        {
            int index = rng.Next(cells.Count);
            var cell = cells[index];
            cells.RemoveAt(index);
            if (covered.Contains(cell)) continue;
            float angle = !rule.faceIt ? Turn(group)
                : scattered ? Between(-180f, 180f) // thrown around
                : Vector2.SignedAngle(Vector2.down, Nearest(source, cell) - cell) + Turn(group);
            if (TryPlaceAt(prefab, FloorGrid.Center(cell), FloorSpotArea, null, angle, placed)) return true;
        }
        return false;
    }

    bool TryPlaceAt(GameObject prefab, Vector2 center, Vector2 area, ObjectSpawn on, float angle, List<ObjectPlacement> placed)
    {
        var cell = FloorGrid.CellOf(center);
        bool blocks = prefab.TryGetComponent<Desk>(out _);
        if (blocks && !BlockerFits(cell)) return false;
        bool isLoose = prefab.TryGetComponent<LooseItem>(out var loose);
        // Loose things lie on open floor or on a desk, not inside a wall or glass (glass has a tile under it).
        if (isLoose && grid.Get(cell) != CellType.Floor) return false;
        bool isPickup = prefab.TryGetComponent<Pickup>(out _);
        if (isPickup && !PickupFits(cell)) return false;

        float radius = isLoose ? loose.Radius : DefaultItemRadius;
        if (!usedSpots.TryGetValue(cell, out var used)) usedSpots[cell] = used = new List<(Vector2, float)>();
        for (int i = 0; i < SpotTries; i++)
        {
            var spot = blocks ? center : center + new Vector2(Between(-0.5f, 0.5f) * area.x, Between(-0.5f, 0.5f) * area.y);
            if (used.Exists(u => (u.position - spot).magnitude < (u.radius + radius) * KeepApart)) continue;
            used.Add((spot, radius));
            if (blocks)
            {
                noBlockers.Add(cell);
                covered.Add(cell);
                blockers.Add(cell);
            }
            if (isPickup) pickupCells.Add(cell);
            placed.Add(new ObjectPlacement { Prefab = prefab, On = on, Position = spot, Angle = angle });
            return true;
        }
        return false;
    }

    float Turn(SpawnGroup group) => Between(-group.randomTurn, group.randomTurn);

    /// <summary>Cells to walk from one to the other: beside means sideways or up and down, not diagonal.</summary>
    static int Steps(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

    /// <summary>The cell of an object closest to <paramref name="from"/>.</summary>
    static Vector2Int Nearest(RectInt cells, Vector2Int from) =>
        new(Mathf.Clamp(from.x, cells.xMin, cells.xMax - 1), Mathf.Clamp(from.y, cells.yMin, cells.yMax - 1));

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

    /// <summary>The player can stand on the cell or beside it (a pickup on a desk is taken from the next cell).</summary>
    bool PickupFits(Vector2Int cell)
    {
        if (Distance(cell, grid.Entrance) < PickupToDoors || Distance(cell, grid.Exit) < PickupToDoors) return false;
        if (pickupCells.Exists(c => Distance(c, cell) < PickupToPickup)) return false;
        var reachable = PathValidator.ReachableCells(grid, blockers);
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
                if (reachable[y * grid.Width + x] && Steps(new Vector2Int(x, y), cell) <= 1) return true;
        return false;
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
