using System;
using UnityEngine;

/// <summary>
/// A bullet of the player's weapon. Travels on real time (so a shot is a reliable tool even when the world is frozen),
/// kills as many zombies as it can pierce, stops at walls, at the end of its range and at desks, which it damages.
/// Passes through glass. Only a handful exist at once, so they are not pooled.
/// </summary>
public class PlayerShot : MonoBehaviour
{
    const float BaseRadius = 0.1f;
    /// <summary>Longest move between two hit checks, so fast bullets don't skip zombies.</summary>
    const float MaxStep = 0.2f;

    /// <summary>Raised every frame a shot flies: from, to, velocity.</summary>
    public static event Action<Vector2, Vector2, Vector2> Moved;

    Vector2 velocity;
    float radius = BaseRadius;
    float rangeLeft;
    int pierceLeft;
    int deskDamage;

    public void Launch(Vector2 direction, WeaponDefinition weapon)
    {
        velocity = direction * weapon.bulletSpeed;
        rangeLeft = weapon.bulletRange;
        pierceLeft = weapon.bulletPierce;
        deskDamage = weapon.bulletDeskDamage;
        radius = BaseRadius * weapon.bulletScale;
        transform.localScale *= weapon.bulletScale;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg - 90f);
        if (TryGetComponent<SpriteRenderer>(out var art)) art.color = weapon.bulletColor;
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        float distance = Mathf.Min(velocity.magnitude * Time.unscaledDeltaTime, rangeLeft);
        rangeLeft -= distance;
        int steps = Mathf.Max(1, Mathf.CeilToInt(distance / MaxStep));
        Vector2 step = velocity.normalized * (distance / steps);
        for (int i = 0; i < steps; i++)
            if (!Move(step))
            {
                Destroy(gameObject);
                return;
            }
        if (rangeLeft <= 0f) Destroy(gameObject);
    }

    /// <summary>Move one step and hit what is there. False when the bullet is used up.</summary>
    bool Move(Vector2 step)
    {
        Vector2 from = transform.position, p = from + step;
        transform.position = p;
        Moved?.Invoke(from, p, velocity);

        var grid = CurrentFloor.Grid;
        if (grid == null || grid.Get(FloorGrid.CellOf(p)) == CellType.Wall) return false;

        var desk = Desk.FindOverlap(p, radius);
        if (desk != null)
        {
            desk.TakeHit(velocity, deskDamage);
            return false;
        }

        var target = ShotTarget.FindOverlap(p, radius);
        if (target != null)
        {
            target.TakeShot(velocity);
            return false;
        }

        // Iterate backwards: killing swap-removes from the list.
        var zombies = Zombie.All;
        for (int i = zombies.Count - 1; i >= 0 && i < zombies.Count; i--)
        {
            var z = zombies[i];
            float r = radius + z.Radius;
            if (((Vector2)z.transform.position - p).sqrMagnitude > r * r) continue;
            z.Kill();
            if (--pierceLeft <= 0) return false;
        }
        return true;
    }

    // Reset statics when domain reload is disabled (Enter Play Mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Moved = null;
}
