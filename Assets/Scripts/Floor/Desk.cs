using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A movable obstacle. Blocks the player and zombies. Each zombie (or shot) that hits it
/// shoves it a little and damages it; at 0 HP it breaks into debris and frees its space.
/// Lives on the desk prefab and on every other big object that blocks the way (chair, box...);
/// the footprint (<see cref="size"/>) is separate from the art.
/// </summary>
public class Desk : MonoBehaviour
{
    public static readonly List<Desk> All = new();

    [Tooltip("Renderer that darkens with damage and flashes on hits.")]
    [SerializeField] SpriteRenderer body;
    [Tooltip("Collision footprint in world units (independent of the sprite).")]
    [SerializeField] Vector2 size = new(0.9f, 0.9f);
    [Tooltip("Hits until it breaks. 0 = Desk Hp of the floor's template.")]
    [SerializeField, Min(0)] int ownHitPoints;
    [Tooltip("How far one hit moves it. 0 = Desk Shove of the floor's template.")]
    [SerializeField, Min(0f)] float ownShove;
    [Tooltip("Never moves and never breaks (a car, a stove). Zombies that hit it die, shots stop.")]
    [SerializeField] bool fixedInPlace;
    [Tooltip("Color of its debris. Transparent = the body's color.")]
    [SerializeField] Color debrisColor = Color.clear;

    /// <summary>Raised on every hit: the hit's direction, and whether it broke the desk.</summary>
    public event Action<Vector2, bool> Hit;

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

    /// <summary>The space it takes where it stands, turned and scaled. Also right on a prefab and before <see cref="Init"/>.</summary>
    public Rect Footprint
    {
        get
        {
            Vector2 scale = transform.lossyScale;
            var scaled = new Vector2(size.x * Mathf.Abs(scale.x), size.y * Mathf.Abs(scale.y));
            if (IsSideways(transform)) scaled = new Vector2(scaled.y, scaled.x);
            return new Rect((Vector2)transform.position - scaled * 0.5f, scaled);
        }
    }

    /// <summary>Set up a freshly placed desk for <paramref name="floor"/>. <paramref name="template"/> has the numbers it does not set itself.</summary>
    public void Init(FloorGrid floor, FloorSettings template)
    {
        grid = floor;
        if (body != null) baseColor = body.color;
        halfSize = Footprint.size * 0.5f;
        hp = maxHp = Mathf.Max(1, ownHitPoints > 0 ? ownHitPoints : template.deskHp);
        shove = ownShove > 0f ? ownShove : template.deskShove;
    }

    /// <summary>Turned closer to 90 or 270 degrees than to 0 or 180: width and height swap.</summary>
    public static bool IsSideways(Transform t) => Mathf.Abs(t.right.y) > Mathf.Abs(t.right.x);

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
    bool Overlaps(Vector2 point, float radius)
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
        if (fixedInPlace)
        {
            Hit?.Invoke(direction, false);
            return;
        }
        flashUntil = Time.unscaledTime + 0.06f;
        hp -= damage;
        if (hp <= 0)
        {
            Break(direction);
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
        Hit?.Invoke(direction, false);
    }

    void Break(Vector2 direction)
    {
        broken = true;
        All.Remove(this); // free the space this frame, Destroy happens at frame end
        if (DecalLayer.Instance != null) DecalLayer.Instance.AddDebris(Rect, debrisColor.a > 0f ? debrisColor : baseColor);
        Hit?.Invoke(direction, true);
        Destroy(gameObject);
    }
}
