using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Draws the floor's spawn points (doors, elevators, windows, vents). Points the director
/// assigned a pattern to pulse red, so the player can read where zombies will come from.
/// </summary>
public class SpawnMarkers : MonoBehaviour
{
    [SerializeField] LevelGenerator level;
    [SerializeField] ArtSettings art;
    [SerializeField, Min(0f)] float pulseSpeed = 6f;

    Transform root;
    readonly List<(SpriteRenderer sprite, Color color)> active = new();

    void OnEnable()
    {
        if (level != null) level.Generated += Build;
    }

    void OnDisable()
    {
        if (level != null) level.Generated -= Build;
    }

    void Update()
    {
        // Real time, so markers pulse even while the world is slowed.
        float t = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed);
        foreach (var (sprite, color) in active)
            if (sprite != null)
                sprite.color = Color.Lerp(color, art.activeSpawnTint, 0.45f + 0.4f * t);
    }

    void Build(GeneratedFloor floor)
    {
        active.Clear();
        if (root != null) Destroy(root.gameObject);
        root = new GameObject("Spawn Markers").transform;
        root.SetParent(transform, false);

        foreach (var point in floor.Grid.SpawnPoints)
        {
            var sprite = BuildMarker(point);
            if (point.InUse) active.Add((sprite, sprite.color));
        }
    }

    SpriteRenderer BuildMarker(SpawnPoint point)
    {
        if (point.Kind == SpawnKind.Vent)
        {
            var vent = SpriteFactory.Make("Vent", art.square, root, point.Mouth, new Vector2(0.7f, 0.7f), art.vent, SortingOrders.Decal);
            for (int i = -1; i <= 1; i++) // grate slats
                SpriteFactory.Make("Slat", art.square, root, point.Mouth + new Vector2(0f, i * 0.18f),
                    new Vector2(0.56f, 0.06f), new Color(0.3f, 0.3f, 0.32f), SortingOrders.Decal + 1);
            return vent;
        }

        Color color = point.Kind switch
        {
            SpawnKind.Elevator => art.elevator,
            SpawnKind.Window => art.window,
            _ => art.door,
        };
        Vector2 center = new(point.Cell.x + point.Width * 0.5f, point.Cell.y + 0.5f);
        var size = new Vector2(point.Width - 0.12f, point.Kind == SpawnKind.Window ? 0.35f : 0.8f);
        var sr = SpriteFactory.Make(point.Kind.ToString(), art.square, root, center, size, color, SortingOrders.SpawnMarker);
        if (point.Kind == SpawnKind.Elevator) // door seam
            SpriteFactory.Make("Seam", art.square, root, center, new Vector2(0.05f, 0.8f), new Color(0.3f, 0.3f, 0.34f), SortingOrders.SpawnMarker + 1);
        return sr;
    }
}
