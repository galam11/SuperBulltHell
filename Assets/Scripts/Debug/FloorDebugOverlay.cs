using UnityEngine;

/// <summary>
/// In-game debug overlay (Game view): zones, unsafe cells near spawn mouths, starting desk cells
/// and the BFS safe path. Shown while <see cref="DebugView.Visible"/> is on.
/// </summary>
public class FloorDebugOverlay : MonoBehaviour
{
    [SerializeField] LevelGenerator level;
    [SerializeField] ArtSettings art;

    Transform root;

    void OnEnable()
    {
        if (level != null) level.Generated += Build;
        DebugView.Changed += OnDebugChanged;
    }

    void OnDisable()
    {
        if (level != null) level.Generated -= Build;
        DebugView.Changed -= OnDebugChanged;
    }

    void OnDebugChanged(bool visible)
    {
        if (root != null) root.gameObject.SetActive(visible);
    }

    void Build(GeneratedFloor floor)
    {
        if (root != null) Destroy(root.gameObject);
        root = new GameObject("Debug Overlay").transform;
        root.SetParent(transform, false);
        var grid = floor.Grid;

        Color[] zoneColors = { new(0.3f, 0.6f, 1f, 0.05f), new(1f, 0.6f, 0.2f, 0.04f) };
        foreach (var zone in grid.Zones)
        {
            float width = zone.MaxX - zone.MinX + 1;
            SpriteFactory.Make($"Zone {zone.Index}", art.square, root,
                new Vector2(zone.MinX + width * 0.5f, grid.Height * 0.5f), new Vector2(width, grid.Height - 2f),
                zoneColors[zone.Index % 2], SortingOrders.Debug);
        }

        if (floor.Danger != null)
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                    if (floor.Danger[y * grid.Width + x])
                        SpriteFactory.Make("Danger", art.square, root, FloorGrid.Center(new Vector2Int(x, y)),
                            new Vector2(0.96f, 0.96f), new Color(1f, 0.15f, 0.1f, 0.22f), SortingOrders.Debug);

        foreach (var cell in grid.DeskCells)
            SpriteFactory.Make("Desk Cell", art.square, root, FloorGrid.Center(cell),
                new Vector2(0.96f, 0.96f), new Color(0f, 0f, 0f, 0.25f), SortingOrders.Debug);

        if (floor.Path != null)
            foreach (var cell in floor.Path)
                SpriteFactory.Make("Path", art.circle, root, FloorGrid.Center(cell), new Vector2(0.3f, 0.3f),
                    new Color(0.3f, 1f, 0.4f, 0.85f), SortingOrders.Debug + 1);

        root.gameObject.SetActive(DebugView.Visible);
    }
}
