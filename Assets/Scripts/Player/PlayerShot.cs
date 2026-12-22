using System;
using UnityEngine;

/// <summary>
/// The player's bullet. Travels on real time (so a shot is a reliable tool even when the world is frozen),
/// kills up to N zombies, stops at walls and damages desks. Passes through glass.
/// Only a handful exist at once, so they are not pooled.
/// </summary>
public class PlayerShot : MonoBehaviour
{
    const float Radius = 0.1f;
    const float MaxLifetime = 1.5f;

    /// <summary>Raised every frame a shot flies: from, to, velocity.</summary>
    public static event Action<Vector2, Vector2, Vector2> Moved;

    Vector2 velocity;
    int pierceLeft;
    int deskDamage = 2;
    float age;

    public void Launch(Vector2 shotVelocity, int pierce, int damageToDesks)
    {
        velocity = shotVelocity;
        pierceLeft = pierce;
        deskDamage = damageToDesks;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg - 90f);
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        float dt = Time.unscaledDeltaTime;
        age += dt;

        Vector2 from = transform.position, p = from + velocity * dt;
        transform.position = p;
        Moved?.Invoke(from, p, velocity);

        var grid = CurrentFloor.Grid;
        if (age > MaxLifetime || grid == null || grid.Get(FloorGrid.CellOf(p)) == CellType.Wall)
        {
            Destroy(gameObject);
            return;
        }

        var desk = Desk.FindOverlap(p, Radius);
        if (desk != null)
        {
            desk.TakeHit(velocity, deskDamage);
            Destroy(gameObject);
            return;
        }

        // Iterate backwards: killing swap-removes from the list.
        var zombies = Zombie.All;
        for (int i = zombies.Count - 1; i >= 0 && i < zombies.Count; i--)
        {
            var z = zombies[i];
            float r = Radius + z.Radius;
            if (((Vector2)z.transform.position - p).sqrMagnitude > r * r) continue;
            z.Kill();
            if (--pierceLeft <= 0)
            {
                Destroy(gameObject);
                return;
            }
        }
    }

    // Reset statics when domain reload is disabled (Enter Play Mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Moved = null;
}
