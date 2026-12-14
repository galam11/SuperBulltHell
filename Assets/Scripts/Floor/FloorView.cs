using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Builds the static layout of the current floor from <see cref="EnvironmentPrefabs"/>: tiles, walls,
/// glass, entrance, stairwell, the dark outside band (hides zombies before they pour in) and the desks.
/// Rebuilds itself whenever the <see cref="LevelGenerator"/> generates a floor.
/// </summary>
public class FloorView : MonoBehaviour
{
    [SerializeField] LevelGenerator level;
    [SerializeField] EnvironmentPrefabs prefabs;
    [Tooltip("How far the outside band reaches past the floor, in world units.")]
    [FormerlySerializedAs("outsideBand")]
    [SerializeField, Min(1f)] float outsideBandWidth = 40f;

    Transform root;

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
                        Place(prefabs.wall, walls, cell);
                        break;
                    case CellType.Glass:
                        Place(Tile(x, y), tiles, cell);
                        Place(prefabs.glass, walls, cell);
                        break;
                    default:
                        Place(Tile(x, y), tiles, cell);
                        break;
                }
            }

        Place(prefabs.entrance, root, grid.Entrance);
        Place(prefabs.stairwell, root, grid.Exit);

        var settings = floor.Template != null ? floor.Template : level.FallbackFloorSettings;
        if (prefabs.desk != null)
            foreach (var cell in grid.DeskCells)
            {
                var desk = Instantiate(prefabs.desk, FloorGrid.Center(cell), Quaternion.identity, desks);
                desk.Init(grid, settings.deskHp, settings.deskShove);
            }
    }

    void BuildOutside(FloorGrid grid)
    {
        if (prefabs.outside == null) return;
        float band = outsideBandWidth, w = grid.Width, h = grid.Height;
        Band(new Vector2(-band * 0.5f, h * 0.5f), new Vector2(band, h + band * 2f));
        Band(new Vector2(w + band * 0.5f, h * 0.5f), new Vector2(band, h + band * 2f));
        Band(new Vector2(w * 0.5f, h + band * 0.5f), new Vector2(w, band));
        Band(new Vector2(w * 0.5f, -band * 0.5f), new Vector2(w, band));
    }

    void Band(Vector2 center, Vector2 size)
    {
        var band = Instantiate(prefabs.outside, center, Quaternion.identity, root);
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

    GameObject Tile(int x, int y) => ((x + y) & 1) == 1 && prefabs.tileAlt != null ? prefabs.tileAlt : prefabs.tile;
}
