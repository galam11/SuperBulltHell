using UnityEngine;

/// <summary>
/// A floor's look: every prefab a floor is built from (tiles, walls, glass, desks, spawn point markers,
/// decals, debug cells). Floor views only place these; how they look lives in the prefabs.
/// One asset per look ("theme"): pick it on a <see cref="FloorSettings"/> template or a tower section.
/// Empty slots fall back to the scene's default set. New theme: right-click this asset >
/// SuperBulltHell > New Theme From This Prefab Set (makes prefab variants you can restyle).
/// </summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Settings/Environment Prefabs", fileName = "EnvironmentPrefabs")]
public class EnvironmentPrefabs : ScriptableObject
{
    [Header("Floor cells (1x1 world unit, centered)")]
    [Tooltip("Floor tile; alternates with Tile Alt in a checker pattern.")]
    public GameObject tile;
    [Tooltip("Second floor tile for the checker pattern. Empty = always Tile.")]
    public GameObject tileAlt;
    public GameObject wall;
    [Tooltip("Placed on top of a floor tile.")]
    public GameObject glass;
    public GameObject entrance;
    public GameObject stairwell;
    public Desk desk;

    [Header("Outside")]
    [Tooltip("Dark band around the floor (hides zombies before they enter). Must cover 1x1 world unit at its own scale: it is stretched to each band.")]
    public GameObject outside;

    [Header("Spawn points (drawn for the top wall; rotated for side walls)")]
    public SpawnMarker door;
    public SpawnMarker elevator;
    public SpawnMarker window;
    public SpawnMarker vent;

    [Header("Decals")]
    public SpriteRenderer splat;
    [Tooltip("One piece of a broken desk; tinted with the desk's color.")]
    public SpriteRenderer debris;
    public GameObject survivor;

    [Header("Debug overlay")]
    [Tooltip("A 1x1 square, tinted per use (zones, danger cells, desk cells). Scaled to each area.")]
    public SpriteRenderer debugCell;
    [Tooltip("A path dot.")]
    public SpriteRenderer debugDot;

    /// <summary>
    /// The prefab in one slot of <paramref name="theme"/>, or the same slot of <paramref name="fallback"/>
    /// when the theme is missing or leaves that slot empty.
    /// </summary>
    public static T Pick<T>(EnvironmentPrefabs theme, EnvironmentPrefabs fallback, System.Func<EnvironmentPrefabs, T> slot)
        where T : Object
    {
        T value = theme != null ? slot(theme) : null;
        if (value == null && fallback != null) value = slot(fallback);
        return value;
    }

    /// <summary>The marker prefab for a spawn kind.</summary>
    public SpawnMarker MarkerFor(SpawnKind kind) => kind switch
    {
        SpawnKind.Elevator => elevator,
        SpawnKind.Window => window,
        SpawnKind.Vent => vent,
        _ => door,
    };
}
