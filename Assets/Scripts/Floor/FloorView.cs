using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Builds the static layout of the current floor from the floor's <see cref="EnvironmentPrefabs"/> look
/// (<see cref="GeneratedFloor.Environment"/>, else <see cref="defaultPrefabs"/>): tiles, walls,
/// glass, entrance, stairwell, the dark outside band (hides zombies before they pour in), the desks and the furniture.
/// Rebuilds itself whenever the <see cref="LevelGenerator"/> generates a floor.
/// </summary>
public class FloorView : MonoBehaviour
{
    [SerializeField] LevelGenerator level;
    [Tooltip("Look used when a floor's template / section has none, and for any slot a look leaves empty.")]
    [FormerlySerializedAs("prefabs")]
    [SerializeField] EnvironmentPrefabs defaultPrefabs;
    [Tooltip("How far the outside band reaches past the floor, in world units.")]
    [FormerlySerializedAs("outsideBand")]
    [SerializeField, Min(1f)] float outsideBandWidth = 40f;

    Transform root;
    EnvironmentPrefabs look; // the current floor's set

    void OnEnable()
    {
        if (level != null) level.Generated += Build;
    }

    void OnDisable()
    {
        if (level != null) level.Generated -= Build;
    }

    public void Clear()
    {
        Desk.All.Clear();
        if (root != null) Destroy(root.gameObject);
        root = null;
    }

    void Build(GeneratedFloor floor)
    {
        Clear();
        look = floor.Environment;
        var grid = floor.Grid;
        root = new GameObject("Layout").transform;
        root.SetParent(transform, false);
        var tiles = Child("Tiles");
        var walls = Child("Walls");
        var desks = Child("Desks");

        BuildOutside(grid);

        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                var cell = new Vector2Int(x, y);
                switch (grid.Get(x, y))
                {
                    case CellType.Wall:
                        Place(Get(p => p.wall), walls, cell);
                        break;
                    case CellType.Glass:
                        Place(Tile(x, y), tiles, cell);
                        Place(Get(p => p.glass), walls, cell);
                        break;
                    default:
                        Place(Tile(x, y), tiles, cell);
                        break;
                }
            }

        Place(Get(p => p.entrance), root, grid.Entrance);
        Place(Get(p => p.stairwell), root, grid.Exit);

        var settings = floor.Template != null ? floor.Template : level.FallbackFloorSettings;
        foreach (var piece in grid.Furniture)
        {
            var item = Instantiate(piece.prefab, piece.Center, piece.Rotation, desks);
            if (piece.mirrored) item.transform.localScale = Vector3.Scale(item.transform.localScale, new Vector3(-1f, 1f, 1f));
            if (item.TryGetComponent<Desk>(out var blocker)) blocker.Init(grid, settings.deskHp, settings.deskShove);
        }

        var deskPrefab = Get(p => p.desk);
        if (deskPrefab != null)
            foreach (var cell in grid.DeskCells)
            {
                if (grid.IsFurniture(cell)) continue;
                var desk = Instantiate(deskPrefab, FloorGrid.Center(cell), Quaternion.identity, desks);
                desk.Init(grid, settings.deskHp, settings.deskShove);
            }
    }

    void BuildOutside(FloorGrid grid)
    {
        var outside = Get(p => p.outside);
        if (outside == null) return;
        float band = outsideBandWidth, w = grid.Width, h = grid.Height;
        Band(outside, new Vector2(-band * 0.5f, h * 0.5f), new Vector2(band, h + band * 2f));
        Band(outside, new Vector2(w + band * 0.5f, h * 0.5f), new Vector2(band, h + band * 2f));
        Band(outside, new Vector2(w * 0.5f, h + band * 0.5f), new Vector2(w, band));
        Band(outside, new Vector2(w * 0.5f, -band * 0.5f), new Vector2(w, band));
    }

    void Band(GameObject prefab, Vector2 center, Vector2 size)
    {
        var band = Instantiate(prefab, center, Quaternion.identity, root);
        band.transform.localScale = Vector3.Scale(band.transform.localScale, new Vector3(size.x, size.y, 1f));
    }

    static void Place(GameObject prefab, Transform parent, Vector2Int cell)
    {
        if (prefab != null) Instantiate(prefab, FloorGrid.Center(cell), Quaternion.identity, parent);
    }

    Transform Child(string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(root, false);
        return t;
    }

    GameObject Tile(int x, int y)
    {
        var alt = Get(p => p.tileAlt);
        return ((x + y) & 1) == 1 && alt != null ? alt : Get(p => p.tile);
    }

    /// <summary>A slot from the current floor's look, falling back to the default set.</summary>
    T Get<T>(System.Func<EnvironmentPrefabs, T> slot) where T : Object => EnvironmentPrefabs.Pick(look, defaultPrefabs, slot);
}
