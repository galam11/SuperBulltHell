using UnityEngine;

/// <summary>
/// Draws the static layout of the current floor: tiles, walls, glass, entrance, stairwell,
/// the dark outside band (hides zombies before they pour in) and the desks.
/// Rebuilds itself whenever the <see cref="LevelGenerator"/> generates a floor.
/// </summary>
public class FloorView : MonoBehaviour
{
    [SerializeField] LevelGenerator level;
    [SerializeField] ArtSettings art;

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
                Vector2 c = FloorGrid.Center(new Vector2Int(x, y));
                switch (grid.Get(x, y))
                {
                    case CellType.Wall:
                        SpriteFactory.Make($"Wall {x},{y}", art.square, walls, c, Vector2.one, art.wall, SortingOrders.Wall);
                        break;
                    case CellType.Glass:
                        SpriteFactory.Make($"Tile {x},{y}", art.square, tiles, c, Vector2.one, Tile(x, y), SortingOrders.Floor);
                        SpriteFactory.Make($"Glass {x},{y}", art.square, walls, c, new Vector2(0.86f, 0.86f), art.glass, SortingOrders.Glass);
                        break;
                    default:
                        SpriteFactory.Make($"Tile {x},{y}", art.square, tiles, c, Vector2.one, Tile(x, y), SortingOrders.Floor);
                        break;
                }
            }

        SpriteFactory.Make("Entrance", art.square, root, FloorGrid.Center(grid.Entrance), new Vector2(0.9f, 0.9f),
            art.entrance, SortingOrders.Decal);
        SpriteFactory.Make("Stairwell", art.square, root, FloorGrid.Center(grid.Exit), new Vector2(0.94f, 0.94f),
            art.exit, SortingOrders.Decal);
        var arrow = SpriteFactory.Make("Stairwell Arrow", art.triangle, root, FloorGrid.Center(grid.Exit),
            new Vector2(0.55f, 0.45f), new Color(0.2f, 0.15f, 0.05f), SortingOrders.Decal + 1);
        arrow.transform.rotation = Quaternion.Euler(0f, 0f, 180f); // stairs go down

        var settings = floor.Template != null ? floor.Template : level.FloorSettings;
        foreach (var cell in grid.DeskCells)
        {
            var size = new Vector2(0.9f, 0.9f);
            var sr = SpriteFactory.Make($"Desk {cell.x},{cell.y}", art.square, desks, FloorGrid.Center(cell), size,
                art.desk, SortingOrders.Desk);
            sr.gameObject.AddComponent<Desk>().Init(grid, sr, size, settings.deskHp, settings.deskShove);
        }
    }

    void BuildOutside(FloorGrid grid)
    {
        const float band = 40f;
        float w = grid.Width, h = grid.Height;
        SpriteFactory.Make("Outside L", art.square, root, new Vector2(-band * 0.5f, h * 0.5f), new Vector2(band, h + band * 2f), art.outside, SortingOrders.Outside);
        SpriteFactory.Make("Outside R", art.square, root, new Vector2(w + band * 0.5f, h * 0.5f), new Vector2(band, h + band * 2f), art.outside, SortingOrders.Outside);
        SpriteFactory.Make("Outside T", art.square, root, new Vector2(w * 0.5f, h + band * 0.5f), new Vector2(w, band), art.outside, SortingOrders.Outside);
        SpriteFactory.Make("Outside B", art.square, root, new Vector2(w * 0.5f, -band * 0.5f), new Vector2(w, band), art.outside, SortingOrders.Outside);
    }

    Transform Child(string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(root, false);
        return t;
    }

    Color Tile(int x, int y) => ((x + y) & 1) == 0 ? art.tileA : art.tileB;
}
