using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Keeps the player's body circle out of walls, glass and desks by pushing it out after it moves.
/// Runs after PlayerMovement and before TimeManager, so pushing into a wall does not count as moving.
/// </summary>
[DefaultExecutionOrder(50)]
public class PlayerGridCollider : MonoBehaviour
{
    [Tooltip("Optional. If set, the wallCollisionRadius comes from Wall Collision Radius.")]
    [SerializeField] PlayerSettings settings;
    [FormerlySerializedAs("radius")]
    [SerializeField, Min(0.05f)] float wallCollisionRadius = 0.22f;
    [SerializeField, Range(1, 4)] int iterations = 2;

    public float Radius
    {
        get => wallCollisionRadius;
        set => wallCollisionRadius = Mathf.Max(0.05f, value);
    }

    void Awake()
    {
        if (settings != null) wallCollisionRadius = settings.wallCollisionRadius;
    }

    void Update()
    {
        var grid = CurrentFloor.Grid;
        if (grid == null || Time.timeScale <= 0f) return;

        Vector2 p = transform.position;
        for (int i = 0; i < iterations; i++)
        {
            int minX = Mathf.FloorToInt(p.x - wallCollisionRadius), maxX = Mathf.FloorToInt(p.x + wallCollisionRadius);
            int minY = Mathf.FloorToInt(p.y - wallCollisionRadius), maxY = Mathf.FloorToInt(p.y + wallCollisionRadius);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    if (grid.Get(x, y) != CellType.Floor)
                        PushOut(ref p, new Rect(x, y, 1f, 1f));

            var desks = Desk.All;
            for (int d = 0; d < desks.Count; d++)
                PushOut(ref p, desks[d].Rect);
        }

        // Never leave the floor, whatever happened.
        p.x = Mathf.Clamp(p.x, 1f + wallCollisionRadius, grid.Width - 1f - wallCollisionRadius);
        p.y = Mathf.Clamp(p.y, 1f + wallCollisionRadius, grid.Height - 1f - wallCollisionRadius);
        transform.position = new Vector3(p.x, p.y, transform.position.z);
    }

    void PushOut(ref Vector2 p, Rect box)
    {
        Vector2 closest = new(Mathf.Clamp(p.x, box.xMin, box.xMax), Mathf.Clamp(p.y, box.yMin, box.yMax));
        Vector2 delta = p - closest;
        float dist2 = delta.sqrMagnitude;
        if (dist2 >= wallCollisionRadius * wallCollisionRadius) return;

        if (dist2 > 1e-8f)
        {
            float dist = Mathf.Sqrt(dist2);
            p += delta / dist * (wallCollisionRadius - dist);
            return;
        }

        // Center is inside the box: leave through the nearest side.
        float left = p.x - box.xMin, right = box.xMax - p.x;
        float down = p.y - box.yMin, up = box.yMax - p.y;
        float min = Mathf.Min(Mathf.Min(left, right), Mathf.Min(down, up));
        if (min == left) p.x = box.xMin - wallCollisionRadius;
        else if (min == right) p.x = box.xMax + wallCollisionRadius;
        else if (min == down) p.y = box.yMin - wallCollisionRadius;
        else p.y = box.yMax + wallCollisionRadius;
    }
}
