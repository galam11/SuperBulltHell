using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A movable obstacle. Blocks the player and zombies. Each zombie (or shot) that hits it
/// shoves it a little and damages it; at 0 HP it breaks into debris and frees its space.
/// Lives on the desk prefab; the footprint (<see cref="size"/>) is separate from the art.
/// </summary>
public class Desk : MonoBehaviour
{
    public static readonly List<Desk> All = new();

    [Tooltip("Renderer that darkens with damage and flashes on hits.")]
    [SerializeField] SpriteRenderer body;
    [Tooltip("Collision footprint in world units (independent of the sprite).")]
    [SerializeField] Vector2 size = new(0.9f, 0.9f);

    FloorGrid grid;
    Vector2 halfSize;
    Color baseColor;
    int hp, maxHp;
    float shove;
    float flashUntil;
    bool broken;

    public Rect Rect
    {
        get
        {
            Vector2 p = transform.position;
            return new Rect(p - halfSize, halfSize * 2f);
        }
    }

    /// <summary>Set up a freshly placed desk for <paramref name="floor"/>.</summary>
    public void Init(FloorGrid floor, int hitPoints, float shoveDistance)
    {
        grid = floor;
        if (body != null) baseColor = body.color;
        halfSize = size * 0.5f;
        hp = maxHp = Mathf.Max(1, hitPoints);
        shove = shoveDistance;
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Update()
    {
        if (body == null) return;
        float damage = 1f - hp / (float)maxHp;
        Color c = Color.Lerp(baseColor, baseColor * 0.45f, damage);
        c.a = 1f;
        if (Time.unscaledTime < flashUntil) c = Color.Lerp(c, Color.white, 0.6f);
        body.color = c;
    }

    /// <summary>True if a circle touches this desk.</summary>
    public bool Overlaps(Vector2 point, float radius)
    {
        Rect r = Rect;
        Vector2 closest = new(Mathf.Clamp(point.x, r.xMin, r.xMax), Mathf.Clamp(point.y, r.yMin, r.yMax));
        return (point - closest).sqrMagnitude <= radius * radius;
    }

    /// <summary>First desk touching the circle, or null.</summary>
    public static Desk FindOverlap(Vector2 point, float radius)
    {
        for (int i = 0; i < All.Count; i++)
            if (All[i].Overlaps(point, radius)) return All[i];
        return null;
    }

    /// <summary>Damage and shove the desk along <paramref name="direction"/>.</summary>
    public void TakeHit(Vector2 direction, int damage = 1)
    {
        if (broken) return;
        flashUntil = Time.unscaledTime + 0.06f;
        hp -= damage;
        if (hp <= 0)
        {
            Break();
            return;
        }

        if (shove > 0f && direction.sqrMagnitude > 1e-6f)
        {
            Vector2 step = direction.normalized * shove;
            Rect moved = Rect;
            moved.position += step;
            if (grid == null || !grid.RectBlocked(moved))
                transform.position += (Vector3)step;
        }
    }

    void Break()
    {
        if (broken) return;
        broken = true;
        All.Remove(this); // free the space this frame, Destroy happens at frame end
        if (DecalLayer.Instance != null) DecalLayer.Instance.AddDebris(transform.position, baseColor);
        Destroy(gameObject);
    }
}
