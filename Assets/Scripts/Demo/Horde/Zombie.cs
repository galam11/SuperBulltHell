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
    /// <summary>The floor zombies interact with. Set by the RunManager.</summary>
    public static FloorGrid Grid;
    /// <summary>Base color; each zombie gets a small random variation.</summary>
    public static Color BaseColor = new(0.47f, 0.78f, 0.32f);

    public Bullet Body { get; private set; }
    public float Radius => Body.HitRadius;

    SpriteRenderer sprite;
    int index = -1;
    bool entered;

    void Awake()
    {
        Body = GetComponent<Bullet>();
        sprite = GetComponent<SpriteRenderer>();
    }

    void OnEnable()
    {
        index = All.Count;
        All.Add(this);
        entered = false;
        if (sprite != null)
        {
            float v = Random.Range(0.82f, 1.08f);
            sprite.color = new Color(BaseColor.r * v, BaseColor.g * Random.Range(0.9f, 1.05f), BaseColor.b * v, 1f);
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

    void Update()
    {
        var grid = Grid;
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
            desk.TakeHit(Body.Velocity);
            Body.Despawn();
        }
    }

    /// <summary>Killed by the player: leave a splat and despawn.</summary>
    public void Kill()
    {
        var view = FloorView.Instance;
        if (view != null)
        {
            var splat = view.AddDecal(transform.position, DemoArt.Circle, Vector2.one * Random.Range(0.35f, 0.5f),
                new Color(0.2f, 0.35f, 0.12f, 0.8f));
            if (splat != null) splat.transform.localScale = Vector3.Scale(splat.transform.localScale, new Vector3(1f, 0.7f, 1f));
        }
        Body.Despawn();
    }
}
