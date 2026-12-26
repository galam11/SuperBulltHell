using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// A pooled projectile. Moves on scaled time, so it is slowed by the time-slow mechanic.
/// Spawn with <see cref="BulletPool.Spawn"/>, never Instantiate directly.
/// Hits are a cheap circle-vs-circle check against <see cref="PlayerHitbox"/> (no colliders needed).
/// </summary>
public class Bullet : MonoBehaviour
{
    [SerializeField, Min(0f)] float hitRadius = 0.1f;
    [Tooltip("Seconds of game time before the bullet despawns on its own.")]
    [SerializeField, Min(0.1f)] float maxLifetime = 15f;
    [Tooltip("Rotate the sprite to face its direction (sprite should point up).")]
    [SerializeField] bool rotateToVelocity = true;

    /// <summary>Units/second.</summary>
    public Vector2 Velocity { get; set; }
    /// <summary>Degrees/second the heading turns (curving bullets).</summary>
    public float AngularVelocity { get; set; }
    /// <summary>Units/second^2 along the heading (negative slows down, stops at 0).</summary>
    public float Acceleration { get; set; }
    public float HitRadius => hitRadius;
    /// <summary>Still on its <see cref="EntryPath"/>.</summary>
    public bool IsEntering => age < entry.Seconds;

    internal IObjectPool<Bullet> Pool { get; set; }

    float age;
    bool despawned;
    EntryPath entry;

    internal void Launch(Vector2 position, Vector2 velocity, float angularVelocity, float acceleration)
    {
        transform.position = position;
        Velocity = velocity;
        AngularVelocity = angularVelocity;
        Acceleration = acceleration;
        age = 0f;
        despawned = false;
        entry = default;
        Face(Velocity);
    }

    /// <summary>Follow <paramref name="path"/> first, then fly on with <see cref="Velocity"/>. Call right after spawning.</summary>
    public void EnterAlong(EntryPath path)
    {
        entry = path;
        if (entry.Seconds <= 0f) return;
        entry.At(0f, out var direction);
        Face(direction);
    }

    void Update() => Step(Time.deltaTime);

    /// <summary>Move by <paramref name="dt"/> game seconds. <paramref name="canHit"/> false = passes through the player.</summary>
    public void Step(float dt, bool canHit = true)
    {
        age += dt;
        if (age < entry.Seconds)
        {
            var position = entry.At(age, out var direction);
            MoveTo(position, direction, canHit);
            return;
        }
        Vector2 from = transform.position;
        if (entry.Seconds > 0f)
        {
            // The walk ended during this frame: only the rest of the frame is normal flight.
            from = entry.At(entry.Seconds, out _);
            dt = age - entry.Seconds;
            entry = default;
        }

        if (AngularVelocity != 0f)
            Velocity = Quaternion.Euler(0f, 0f, AngularVelocity * dt) * Velocity;

        if (Acceleration != 0f)
        {
            float speed = Mathf.Max(0f, Velocity.magnitude + Acceleration * dt);
            Velocity = Velocity.normalized * speed;
        }

        MoveTo(from + Velocity * dt, Velocity, canHit);
    }

    void MoveTo(Vector2 position, Vector2 direction, bool canHit)
    {
        transform.position = position;
        Face(direction);

        var hitbox = PlayerHitbox.Instance;
        if (canHit && hitbox != null && hitbox.Overlaps(position, hitRadius) && hitbox.TakeHit())
        {
            Despawn();
            return;
        }

        if (age > maxLifetime || !BulletPool.InBounds(position))
            Despawn();
    }

    void Face(Vector2 direction)
    {
        if (!rotateToVelocity || direction.sqrMagnitude < 1e-6f) return;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    /// <summary>Return the bullet to its pool. Safe to call more than once.</summary>
    public void Despawn()
    {
        if (despawned) return;
        despawned = true;

        if (Pool != null) Pool.Release(this);
        else Destroy(gameObject);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, hitRadius);
    }
}
