using UnityEngine;

public enum SpreadShape
{
    /// <summary>Bullets spread across Spread Angle, centered on the aim direction.</summary>
    Fan,
    /// <summary>Bullets spread evenly around 360 degrees.</summary>
    Ring,
}

/// <summary>
/// Fires bullet patterns. Combine settings to get classic patterns:
///   Aimed shot  = Fan, 1 bullet, Aim At Player
///   Spread shot = Fan, 5 bullets, 60 deg, Aim At Player
///   Ring burst  = Ring, 16 bullets, low fire rate
///   Spiral      = Ring (2-6 bullets) or Fan (1 bullet), Spin Speed 90+
///   Flower      = Ring + Bullet Angular Velocity (curving bullets)
/// Runs on scaled time, so fire rate is slowed by the time-slow mechanic.
/// </summary>
public class BulletEmitter : MonoBehaviour
{
    [SerializeField] Bullet bulletPrefab;

    [Header("Timing")]
    [Tooltip("Shots per second (each shot fires Bullets Per Shot bullets).")]
    [SerializeField, Min(0.01f)] float fireRate = 4f;
    [Tooltip("Seconds before the first shot.")]
    [SerializeField, Min(0f)] float startDelay = 0f;

    [Header("Shape")]
    [SerializeField] SpreadShape shape = SpreadShape.Fan;
    [SerializeField, Min(1)] int bulletsPerShot = 1;
    [Tooltip("Fan only: total angle covered by the fan.")]
    [SerializeField, Range(0f, 360f)] float spreadAngle = 30f;

    [Header("Direction")]
    [Tooltip("Aim each shot at the player.")]
    [SerializeField] bool aimAtPlayer = false;
    [Tooltip("Base direction in degrees when not aiming. -90 = straight down.")]
    [SerializeField] float baseAngle = -90f;
    [Tooltip("Degrees/second the pattern rotates (spirals).")]
    [SerializeField] float spinSpeed = 0f;

    [Header("Bullet Motion")]
    [SerializeField, Min(0f)] float bulletSpeed = 4f;
    [Tooltip("Degrees/second each bullet curves after firing.")]
    [SerializeField] float bulletAngularVelocity = 0f;
    [Tooltip("Units/second^2 each bullet speeds up (negative = slows).")]
    [SerializeField] float bulletAcceleration = 0f;

    const int MaxShotsPerFrame = 8; // avoid bursts after a frame hitch

    float timer;
    float spin;

    void OnEnable()
    {
        timer = -startDelay;
        spin = 0f;
    }

    void Update()
    {
        if (bulletPrefab == null) return;

        float dt = Time.deltaTime;
        spin = Mathf.Repeat(spin + spinSpeed * dt, 360f);
        timer += dt;

        float interval = 1f / fireRate;
        int shots = 0;
        while (timer >= interval && shots < MaxShotsPerFrame)
        {
            timer -= interval;
            Fire();
            shots++;
        }
        if (shots == MaxShotsPerFrame) timer = 0f;
    }

    /// <summary>Fire one shot right now.</summary>
    public void Fire()
    {
        Vector2 origin = transform.position;
        float center = AimAngle(origin) + spin;
        int count = Mathf.Max(1, bulletsPerShot);

        for (int i = 0; i < count; i++)
        {
            float angle = center + OffsetFor(i, count);
            float rad = angle * Mathf.Deg2Rad;
            Vector2 velocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * bulletSpeed;
            BulletPool.Spawn(bulletPrefab, origin, velocity, bulletAngularVelocity, bulletAcceleration);
        }
    }

    float AimAngle(Vector2 origin)
    {
        var player = PlayerMovement.Instance;
        if (!aimAtPlayer || player == null) return baseAngle;

        Vector2 toPlayer = (Vector2)player.transform.position - origin;
        return toPlayer.sqrMagnitude > 1e-6f
            ? Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg
            : baseAngle;
    }

    float OffsetFor(int index, int count)
    {
        if (shape == SpreadShape.Ring) return 360f / count * index;
        if (count == 1) return 0f;
        return -spreadAngle * 0.5f + spreadAngle * index / (count - 1);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        float rad = baseAngle * Mathf.Deg2Rad;
        Gizmos.DrawLine(transform.position, transform.position + new Vector3(Mathf.Cos(rad), Mathf.Sin(rad)) * 1.5f);
    }
}
