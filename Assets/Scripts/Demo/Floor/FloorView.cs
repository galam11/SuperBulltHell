using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Turns a <see cref="FloorGrid"/> into sprites: tiles, walls, glass, desks, entrance, stairwell,
/// spawn markers, decals and the debug overlay. Everything lives under this object and is
/// destroyed when the next floor is built.
/// </summary>
public class FloorView : MonoBehaviour
{
    public static FloorView Instance { get; private set; }

    static readonly Color TileA = new(0.16f, 0.17f, 0.2f);
    static readonly Color TileB = new(0.18f, 0.19f, 0.225f);
    static readonly Color WallColor = new(0.38f, 0.4f, 0.47f);
    static readonly Color GlassColor = new(0.55f, 0.82f, 1f, 0.42f);
    static readonly Color DeskColor = new(0.58f, 0.4f, 0.23f);
    static readonly Color EntranceColor = new(0.22f, 0.36f, 0.55f);
    static readonly Color ExitColor = new(0.95f, 0.78f, 0.2f);

    static readonly Color DoorColor = new(0.55f, 0.33f, 0.16f);
    static readonly Color ElevatorColor = new(0.66f, 0.67f, 0.72f);
    static readonly Color WindowColor = new(0.5f, 0.75f, 0.92f);
    static readonly Color VentColor = new(0.09f, 0.09f, 0.1f);
    static readonly Color ActiveTint = new(1f, 0.25f, 0.2f);

    Transform root;
    Transform decals;
    Transform debugRoot;
    readonly Dictionary<SpawnPoint, SpriteRenderer> markers = new();
    readonly List<(SpriteRenderer renderer, Color color)> activeMarkers = new();
    bool debugVisible;

    public Transform DecalRoot => decals;

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        // Pulse active spawn points (real time, so they pulse even when the world is slowed).
        float t = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
        foreach (var (renderer, color) in activeMarkers)
            if (renderer != null)
                renderer.color = Color.Lerp(color, ActiveTint, 0.45f + 0.4f * t);
    }

    public void Clear()
    {
        markers.Clear();
        activeMarkers.Clear();
        Desk.All.Clear();
        if (root != null) Destroy(root.gameObject);
        root = decals = debugRoot = null;
    }

    public void Build(FloorGrid grid, FloorConfig cfg)
    {
        Clear();
        root = new GameObject("Floor").transform;
        root.SetParent(transform, false);
        decals = new GameObject("Decals").transform;
        decals.SetParent(root, false);

        var tiles = new GameObject("Tiles").transform;
        tiles.SetParent(root, false);
        var walls = new GameObject("Walls").transform;
        walls.SetParent(root, false);

        BuildOutside(grid);

        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                var cell = new Vector2Int(x, y);
                Vector2 c = FloorGrid.Center(cell);
                switch (grid.Get(x, y))
                {
                    case CellType.Wall:
                        DemoArt.Make($"Wall {x},{y}", DemoArt.Square, walls, c, Vector2.one, WallColor, DemoArt.OrderWall);
                        break;
                    case CellType.Glass:
                        DemoArt.Make($"Tile {x},{y}", DemoArt.Square, tiles, c, Vector2.one, Tile(x, y), DemoArt.OrderFloor);
                        DemoArt.Make($"Glass {x},{y}", DemoArt.Square, walls, c, new Vector2(0.86f, 0.86f), GlassColor, DemoArt.OrderGlass);
                        break;
                    default:
                        DemoArt.Make($"Tile {x},{y}", DemoArt.Square, tiles, c, Vector2.one, Tile(x, y), DemoArt.OrderFloor);
                        break;
                }
            }

        // Entrance pad and stairwell.
        DemoArt.Make("Entrance", DemoArt.Square, root, FloorGrid.Center(grid.Entrance), new Vector2(0.9f, 0.9f),
            EntranceColor, DemoArt.OrderDecal);
        DemoArt.Make("Stairwell", DemoArt.Square, root, FloorGrid.Center(grid.Exit), new Vector2(0.94f, 0.94f),
            ExitColor, DemoArt.OrderDecal);
        var arrow = DemoArt.Make("Stairwell Arrow", DemoArt.Triangle, root, FloorGrid.Center(grid.Exit),
            new Vector2(0.55f, 0.45f), new Color(0.2f, 0.15f, 0.05f), DemoArt.OrderDecal + 1);
        arrow.transform.rotation = Quaternion.Euler(0f, 0f, 180f); // points down: stairs go down

        // Desks.
        foreach (var cell in grid.DeskCells)
        {
            var size = new Vector2(0.9f, 0.9f);
            var sr = DemoArt.Make($"Desk {cell.x},{cell.y}", DemoArt.Square, root, FloorGrid.Center(cell), size,
                DeskColor, DemoArt.OrderDesk);
            sr.gameObject.AddComponent<Desk>().Init(grid, sr, size, cfg.deskHp, cfg.deskShove);
        }

        // Spawn markers (drawn on top of walls).
        foreach (var point in grid.SpawnPoints)
            markers[point] = BuildMarker(point);
    }

    void BuildOutside(FloorGrid grid)
    {
        // Big dark bands around the floor hide zombies before they pour in.
        const float band = 40f;
        float w = grid.Width, h = grid.Height;
        DemoArt.Make("Outside L", DemoArt.Square, root, new Vector2(-band * 0.5f, h * 0.5f), new Vector2(band, h + band * 2f), DemoArt.Outside, DemoArt.OrderOutside);
        DemoArt.Make("Outside R", DemoArt.Square, root, new Vector2(w + band * 0.5f, h * 0.5f), new Vector2(band, h + band * 2f), DemoArt.Outside, DemoArt.OrderOutside);
        DemoArt.Make("Outside T", DemoArt.Square, root, new Vector2(w * 0.5f, h + band * 0.5f), new Vector2(w, band), DemoArt.Outside, DemoArt.OrderOutside);
        DemoArt.Make("Outside B", DemoArt.Square, root, new Vector2(w * 0.5f, -band * 0.5f), new Vector2(w, band), DemoArt.Outside, DemoArt.OrderOutside);
    }

    SpriteRenderer BuildMarker(SpawnPoint point)
    {
        switch (point.Kind)
        {
            case SpawnKind.Vent:
            {
                var sr = DemoArt.Make("Vent", DemoArt.Square, root, point.Mouth, new Vector2(0.7f, 0.7f), VentColor, DemoArt.OrderDecal);
                // Grate slats.
                for (int i = -1; i <= 1; i++)
                    DemoArt.Make("Slat", DemoArt.Square, sr.transform.parent, point.Mouth + new Vector2(0f, i * 0.18f),
                        new Vector2(0.56f, 0.06f), new Color(0.3f, 0.3f, 0.32f), DemoArt.OrderDecal + 1);
                return sr;
            }
            default:
            {
                Color color = point.Kind switch
                {
                    SpawnKind.Elevator => ElevatorColor,
                    SpawnKind.Window => WindowColor,
                    _ => DoorColor,
                };
                Vector2 center = new(point.Cell.x + point.Width * 0.5f, point.Cell.y + 0.5f);
                var size = new Vector2(point.Width - 0.12f, point.Kind == SpawnKind.Window ? 0.35f : 0.8f);
                var sr = DemoArt.Make(point.Kind.ToString(), DemoArt.Square, root, center, size, color, DemoArt.OrderSpawnMarker);
                if (point.Kind == SpawnKind.Elevator) // door seam
                    DemoArt.Make("Seam", DemoArt.Square, root, center, new Vector2(0.05f, 0.8f), new Color(0.3f, 0.3f, 0.34f), DemoArt.OrderSpawnMarker + 1);
                return sr;
            }
        }
    }

    /// <summary>Make an assigned spawn point pulse red.</summary>
    public void SetActive(SpawnPoint point)
    {
        if (markers.TryGetValue(point, out var sr))
            activeMarkers.Add((sr, sr.color));
    }

    /// <summary>Flat decoration on the floor (debris, splats). Cleared with the floor.</summary>
    public SpriteRenderer AddDecal(Vector2 position, Sprite sprite, Vector2 size, Color color)
    {
        if (decals == null) return null;
        return DemoArt.Make("Decal", sprite, decals, position, size, color, DemoArt.OrderDecal);
    }

    /// <summary>Build the debug overlay: zones, unsafe cells and the BFS path.</summary>
    public void BuildDebug(FloorGrid grid, bool[] danger, List<Vector2Int> path)
    {
        if (root == null) return;
        debugRoot = new GameObject("Debug Overlay").transform;
        debugRoot.SetParent(root, false);

        Color[] zoneColors = { new(0.3f, 0.6f, 1f, 0.05f), new(1f, 0.6f, 0.2f, 0.04f) };
        foreach (var zone in grid.Zones)
        {
            float width = zone.MaxX - zone.MinX + 1;
            DemoArt.Make($"Zone {zone.Index}", DemoArt.Square, debugRoot,
                new Vector2(zone.MinX + width * 0.5f, grid.Height * 0.5f), new Vector2(width, grid.Height - 2f),
                zoneColors[zone.Index % 2], DemoArt.OrderDebug);
        }

        if (danger != null)
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                    if (danger[y * grid.Width + x])
                        DemoArt.Make("Danger", DemoArt.Square, debugRoot, FloorGrid.Center(new Vector2Int(x, y)),
                            new Vector2(0.96f, 0.96f), new Color(1f, 0.15f, 0.1f, 0.22f), DemoArt.OrderDebug);

        foreach (var initial in grid.DeskCells)
            DemoArt.Make("Desk Cell", DemoArt.Square, debugRoot, FloorGrid.Center(initial),
                new Vector2(0.96f, 0.96f), new Color(0f, 0f, 0f, 0.25f), DemoArt.OrderDebug);

        if (path != null)
            foreach (var cell in path)
                DemoArt.Make("Path", DemoArt.Circle, debugRoot, FloorGrid.Center(cell), new Vector2(0.3f, 0.3f),
                    new Color(0.3f, 1f, 0.4f, 0.85f), DemoArt.OrderDebug + 1);

        debugRoot.gameObject.SetActive(debugVisible);
    }

    public void SetDebugVisible(bool visible)
    {
        debugVisible = visible;
        if (debugRoot != null) debugRoot.gameObject.SetActive(visible);
    }

    static Color Tile(int x, int y) => ((x + y) & 1) == 0 ? TileA : TileB;
}
