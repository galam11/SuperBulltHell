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
        new FloorBuilder(floor, defaultPrefabs, root).BuildSpawnMarkers();
    }
}
