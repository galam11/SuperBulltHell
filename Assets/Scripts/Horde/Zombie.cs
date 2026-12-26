using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Floor rules for a zombie (a pooled <see cref="Bullet"/>): zombies spawn hidden outside the room,
/// and once inside they die on walls, smash into desks and pass through glass.
/// Keeps a registry of live zombies for separation and shooting.
/// </summary>
[DefaultExecutionOrder(10)] // after Bullet has moved this frame
[RequireComponent(typeof(Bullet))]
public class Zombie : MonoBehaviour
{
    /// <summary>Every active zombie. Order changes when zombies die (swap-remove).</summary>
    public static readonly List<Zombie> All = new();

    /// <summary>A zombie was killed by the player or an item (not by a wall or a desk).</summary>
    public static event Action<Zombie> Killed;

    public Bullet Body { get; private set; }
    public float Radius => Body.HitRadius;

    SpriteRenderer sprite;
    /// <summary>How well the player sees it now: 1 = fully, 0 = not at all.</summary>
    public float Visibility { get; private set; }

    Color baseColor;
    int index = -1;
    bool entered;

    void Awake()
    {
        Body = GetComponent<Bullet>();
        sprite = GetComponent<SpriteRenderer>();
        if (sprite != null) baseColor = sprite.color; // prefab color is the base, each zombie varies it
    }

    void OnEnable()
    {
        index = All.Count;
        All.Add(this);
        entered = false;
        Visibility = 0f; // from the pool: nobody has seen this one yet
        if (sprite != null)
        {
            float v = UnityEngine.Random.Range(0.82f, 1.08f);
            sprite.color = new Color(baseColor.r * v, baseColor.g * UnityEngine.Random.Range(0.9f, 1.05f), baseColor.b * v, baseColor.a);
        }
    }

    void OnDisable()
    {
        if (index < 0) return;
        int last = All.Count - 1;
        if (index <= last && All[index] == this)
        {
            var moved = All[last];
            All[index] = moved;
            moved.index = index;
            All.RemoveAt(last);
        }
        else
        {
            All.Remove(this);
        }
        index = -1;
    }

    void Update() => ApplyFloorRules(damageDesks: true);

    /// <summary>Die on walls and desks at the current position. Call after the body moved.</summary>
    public void ApplyFloorRules(bool damageDesks)
    {
        var grid = CurrentFloor.Grid;
        if (grid == null) return;

        Vector2 p = transform.position;
        var cell = FloorGrid.CellOf(p);
        bool interior = grid.IsInterior(cell.x, cell.y);
        CellType type = grid.Get(cell);

        if (!entered)
        {
            // Still pouring in through the wall: ignore walls until we reach the room.
            if (interior && type != CellType.Wall) entered = true;
            return;
        }

        if (!interior || type == CellType.Wall)
        {
            Body.Despawn();
            return;
        }

        var desk = Desk.FindOverlap(p, Radius);
        if (desk != null)
        {
            if (damageDesks) desk.TakeHit(Body.Velocity);
            Body.Despawn();
        }
    }

    /// <summary>How well the player sees it: 1 = fully, 0 = not at all.</summary>
    public void SetVisibility(float visibility)
    {
        Visibility = visibility;
        if (sprite == null) return;
        var color = sprite.color;
        color.a = baseColor.a * visibility;
        sprite.color = color;
    }

    /// <summary>Turn around and walk away from a point. Zombies still coming in through a wall are not affected.</summary>
    public void PushFrom(Vector2 center, float speed)
    {
        if (!entered || Body.IsEntering) return;
        Vector2 away = (Vector2)transform.position - center;
        if (away.sqrMagnitude < 1e-6f) away = -Body.Velocity;
        Body.Velocity = away.normalized * Mathf.Max(speed, Body.Velocity.magnitude);
        Body.AngularVelocity = 0f;
        Body.Acceleration = 0f;
    }

    /// <summary>Killed by the player: leave a splat and despawn.</summary>
    public void Kill()
    {
        if (DecalLayer.Instance != null) DecalLayer.Instance.AddSplat(transform.position);
        Body.Despawn();
        Killed?.Invoke(this);
    }

    // Reset statics when domain reload is disabled (Enter Play Mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Killed = null;
}
