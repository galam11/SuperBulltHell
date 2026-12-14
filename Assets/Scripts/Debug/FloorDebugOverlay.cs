using UnityEngine;

/// <summary>
/// In-game debug overlay (Game view), built from the debug prefabs: zones, unsafe cells near spawn mouths, starting desk cells
/// and the BFS safe path. Shown while <see cref="DebugView.Visible"/> is on.
/// </summary>
public class FloorDebugOverlay : MonoBehaviour
{
    [SerializeField] LevelGenerator level;
    [SerializeField] EnvironmentPrefabs prefabs;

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
            Cell(new Vector2(zone.MinX + width * 0.5f, grid.Height * 0.5f), new Vector2(width, grid.Height - 2f),
                zoneColors[zone.Index % 2]);
        }

        if (floor.DangerCells != null)
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                    if (floor.DangerCells[y * grid.Width + x])
                        Cell(FloorGrid.Center(new Vector2Int(x, y)), new Vector2(0.96f, 0.96f), new Color(1f, 0.15f, 0.1f, 0.22f));

        foreach (var cell in grid.DeskCells)
            Cell(FloorGrid.Center(cell), new Vector2(0.96f, 0.96f), new Color(0f, 0f, 0f, 0.25f));

        if (floor.SafePath != null)
            foreach (var cell in floor.SafePath)
                if (prefabs.debugDot != null)
                    Instantiate(prefabs.debugDot, FloorGrid.Center(cell), Quaternion.identity, root);

        root.gameObject.SetActive(DebugView.Visible);
    }

    /// <summary>A tinted debug square stretched over <paramref name="size"/> world units.</summary>
    void Cell(Vector2 center, Vector2 size, Color color)
    {
        if (prefabs.debugCell == null) return;
        var cell = Instantiate(prefabs.debugCell, center, Quaternion.identity, root);
        cell.transform.localScale = Vector3.Scale(cell.transform.localScale, new Vector3(size.x, size.y, 1f));
        cell.color = color;
    }
}
