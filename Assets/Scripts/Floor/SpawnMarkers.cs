using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Places a <see cref="SpawnMarker"/> prefab on every spawn point of the current floor (doors, elevators,
/// windows, vents). Points the director assigned a pattern to pulse, so the player can read the floor.
/// </summary>
public class SpawnMarkers : MonoBehaviour
{
    [SerializeField] LevelGenerator level;
    [Tooltip("Markers used when the floor's look has none.")]
    [FormerlySerializedAs("prefabs")]
    [SerializeField] EnvironmentPrefabs defaultPrefabs;

    Transform root;

    void OnEnable()
    {
        if (level != null) level.Generated += Build;
    }

    void OnDisable()
    {
        if (level != null) level.Generated -= Build;
    }

    void Build(GeneratedFloor floor)
    {
        if (root != null) Destroy(root.gameObject);
        root = new GameObject("Spawn Markers").transform;
        root.SetParent(transform, false);

        foreach (var point in floor.Grid.SpawnPoints)
        {
            var kind = point.Kind;
            var prefab = EnvironmentPrefabs.Pick(floor.Environment, defaultPrefabs, p => p.MarkerFor(kind));
            if (prefab == null) continue;
            var marker = Instantiate(prefab, root);
            Place(marker, point);
            marker.SetWarning(point.InUse);
        }
    }

    static void Place(SpawnMarker marker, SpawnPoint point)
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
}
