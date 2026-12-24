using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Shows the static layout of the current floor (<see cref="FloorBuilder"/>): tiles, walls, glass, entrance, stairwell, the dark outside
/// band (hides zombies before they pour in), the desks and the furniture.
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
        root = new GameObject("Layout").transform;
        root.SetParent(transform, false);
        var template = floor.Template != null ? floor.Template : level.FallbackFloorSettings;
        new FloorBuilder(floor, defaultPrefabs, root).BuildLayout(template, outsideBandWidth);
    }
}
