using System;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Places the prefabs a floor is built from under a parent: tiles, walls, glass, entrance, stairwell, the outside band, desks, furniture
/// and spawn markers. Used by the game (<see cref="FloorView"/>, <see cref="SpawnMarkers"/>) and by the editor, which shows the same floor.
/// </summary>
public class FloorBuilder
{
    readonly GeneratedFloor floor;
    readonly FloorGrid grid;
    readonly EnvironmentPrefabs defaultPrefabs;
    readonly Transform root;

    /// <param name="defaultPrefabs">Used for every slot the floor's look leaves empty.</param>
    public FloorBuilder(GeneratedFloor floor, EnvironmentPrefabs defaultPrefabs, Transform root)
    {
        this.floor = floor;
        this.defaultPrefabs = defaultPrefabs;
        this.root = root;
        grid = floor.Grid;
    }

    /// <param name="template">Hit points and shove of the desks.</param>
    public void BuildLayout(FloorSettings template, float outsideBandWidth)
    {
        var tiles = Child("Tiles");
        var walls = Child("Walls");
        var desks = Child("Desks");
        BuildOutside(outsideBandWidth);

        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                var cell = new Vector2Int(x, y);
                var surface = grid.SurfaceAt(cell);
                var type = grid.Get(x, y);
                if (type == CellType.Wall)
                {
                    Place(Get(p => p.wall, surface), walls, cell);
                    continue;
                }
                var tile = Place(Tile(cell, surface), tiles, cell);
                if (tile != null) surface?.ApplyTo(tile);
                if (type == CellType.Glass) Place(Get(p => p.glass, surface), walls, cell);
            }

        Place(Get(p => p.entrance), root, grid.Entrance);
        Place(Get(p => p.stairwell), root, grid.Exit);

        foreach (var piece in grid.Furniture)
        {
            var item = Object.Instantiate(piece.prefab, piece.Center, piece.Rotation, desks);
            if (piece.mirrored) item.transform.localScale = Vector3.Scale(item.transform.localScale, new Vector3(-1f, 1f, 1f));
            if (item.TryGetComponent<Desk>(out var blocker)) blocker.Init(grid, template.deskHp, template.deskShove);
        }

        foreach (var cell in grid.DeskCells)
        {
            var deskPrefab = Get(p => p.desk, grid.SurfaceAt(cell));
            if (deskPrefab == null || grid.IsFurniture(cell)) continue;
            var desk = Object.Instantiate(deskPrefab, FloorGrid.Center(cell), Quaternion.identity, desks);
            desk.Init(grid, template.deskHp, template.deskShove);
        }
    }

    /// <summary>Doors, elevators, windows and vents. Points with a pattern pulse, so the player can read the floor.</summary>
    public void BuildSpawnMarkers()
    {
        foreach (var point in grid.SpawnPoints)
        {
            var kind = point.Kind;
            var prefab = Get(p => p.MarkerFor(kind));
            if (prefab == null) continue;
            var marker = Object.Instantiate(prefab, root);
            PlaceMarker(marker, point);
            marker.SetWarning(point.InUse);
        }
    }

    static void PlaceMarker(SpawnMarker marker, SpawnPoint point)
    {
        var t = marker.transform;
        if (point.Kind == SpawnKind.Vent)
        {
            t.position = point.Mouth;
            return;
        }

        // Prefabs lie in the top wall; side walls turn them a quarter, wider points stretch them.
        bool side = point.IsSide;
        t.position = side
            ? new Vector2(point.Cell.x + 0.5f, point.Cell.y + point.Width * 0.5f)
            : new Vector2(point.Cell.x + point.Width * 0.5f, point.Cell.y + 0.5f);
        if (side) t.rotation = Quaternion.Euler(0f, 0f, 90f);
        if (point.Width != marker.WidthInCells)
            t.localScale = Vector3.Scale(t.localScale, new Vector3(point.Width / (float)marker.WidthInCells, 1f, 1f));
    }

    void BuildOutside(float band)
    {
        var outside = Get(p => p.outside);
        if (outside == null) return;
        float w = grid.Width, h = grid.Height;
        Band(outside, new Vector2(-band * 0.5f, h * 0.5f), new Vector2(band, h + band * 2f));
        Band(outside, new Vector2(w + band * 0.5f, h * 0.5f), new Vector2(band, h + band * 2f));
        Band(outside, new Vector2(w * 0.5f, h + band * 0.5f), new Vector2(w, band));
        Band(outside, new Vector2(w * 0.5f, -band * 0.5f), new Vector2(w, band));
    }

    void Band(GameObject prefab, Vector2 center, Vector2 size)
    {
        var band = Object.Instantiate(prefab, center, Quaternion.identity, root);
        band.transform.localScale = Vector3.Scale(band.transform.localScale, new Vector3(size.x, size.y, 1f));
    }

    static GameObject Place(GameObject prefab, Transform parent, Vector2Int cell) =>
        prefab != null ? Object.Instantiate(prefab, FloorGrid.Center(cell), Quaternion.identity, parent) : null;

    Transform Child(string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(root, false);
        return t;
    }

    GameObject Tile(Vector2Int cell, FloorSurface surface)
    {
        var alt = Get(p => p.tileAlt, surface);
        return ((cell.x + cell.y) & 1) == 1 && alt != null ? alt : Get(p => p.tile, surface);
    }

    /// <summary>A slot from the cell's own look, else the floor's look, else the default set.</summary>
    T Get<T>(Func<EnvironmentPrefabs, T> slot, FloorSurface surface = null) where T : Object
    {
        var own = surface != null && surface.look != null ? slot(surface.look) : null;
        return own != null ? own : EnvironmentPrefabs.Pick(floor.Environment, defaultPrefabs, slot);
    }
}
