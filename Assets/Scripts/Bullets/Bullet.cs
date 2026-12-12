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

    /// <summary>Set the hit radius (used when building bullet templates at runtime).</summary>
    public void SetHitRadius(float radius) => hitRadius = Mathf.Max(0f, radius);

    internal IObjectPool<Bullet> Pool { get; set; }

    float age;
    bool despawned;

    internal void Launch(Vector2 position, Vector2 velocity, float angularVelocity, float acceleration)
    {
        transform.position = position;
        Velocity = velocity;
        AngularVelocity = angularVelocity;
        Acceleration = acceleration;
        age = 0f;
        despawned = false;
        FaceVelocity();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;

        if (AngularVelocity != 0f)
            Velocity = Quaternion.Euler(0f, 0f, AngularVelocity * dt) * Velocity;

        if (Acceleration != 0f)
        {
            float speed = Mathf.Max(0f, Velocity.magnitude + Acceleration * dt);
            Velocity = Velocity.normalized * speed;
        }

        Vector2 position = (Vector2)transform.position + Velocity * dt;
        transform.position = position;
        FaceVelocity();

        var hitbox = PlayerHitbox.Instance;
        if (hitbox != null && hitbox.Overlaps(position, hitRadius) && hitbox.TakeHit())
        {
            Despawn();
            return;
        }

        if (age > maxLifetime || !BulletPool.InBounds(position))
            Despawn();
    }

    void FaceVelocity()
    {
        if (!rotateToVelocity || Velocity.sqrMagnitude < 1e-6f) return;
        float angle = Mathf.Atan2(Velocity.y, Velocity.x) * Mathf.Rad2Deg - 90f;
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
