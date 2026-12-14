using UnityEngine;

/// <summary>
/// Plays one horde pattern from one spawn point (or a top/bottom pair for Crossfire).
/// Zombies are pooled bullets. Spacing is derived from the zombie size so neighbours never overlap:
/// shots in a stream are PitchAlong apart, and fans/rings start far enough back that
/// side-by-side zombies are PitchAcross apart by the time they enter the room.
/// Runs on scaled time (slowed by the time mechanic) times <see cref="FireRateMultiplier"/>.
/// </summary>
public class HordeEmitter : MonoBehaviour
{
    /// <summary>Linger speed-up, set by the RunManager. 1 = normal.</summary>
    public static float FireRateMultiplier = 1f;
    /// <summary>Depth speed-up for zombie movement, set by the RunManager.</summary>
    public static float ZombieSpeedMultiplier = 1f;

    const float MaxBackOffset = 2.2f;
    const int MaxStepsPerFrame = 8;

    HordePattern pattern;
    SpawnPoint point;
    SpawnPoint partner;
    Zone zone;
    Bullet zombiePrefab;
    HordeSettings tuning;

    float timer;
    int step;
    float spin;
    float lineAngle;
    int burstLength;

    public HordePattern Pattern => pattern;
    public SpawnPoint Point => point;

    public void Init(HordePattern horde, SpawnPoint spawn, SpawnPoint pairPoint, Zone spawnZone, Bullet prefab,
        HordeSettings settings, float startDelay)
    {
        pattern = horde;
        point = spawn;
        partner = pairPoint;
        zone = spawnZone;
        zombiePrefab = prefab;
        tuning = settings;
        timer = startDelay;
        step = 0;
        spin = Random.Range(0f, 360f);
        lineAngle = Random.Range(-25f, 25f);
        burstLength = Random.Range(4, 7);
        transform.position = spawn.Mouth;
    }

    void Update()
    {
        if (pattern == null || zombiePrefab == null) return;
        float dt = Time.deltaTime * FireRateMultiplier;
        if (dt <= 0f) return;

        if (pattern.type == PatternType.Spiral) spin = Mathf.Repeat(spin + 55f * dt, 360f);

        timer -= dt;
        int steps = 0;
        while (timer <= 0f && steps++ < MaxStepsPerFrame)
            timer += Mathf.Max(0.02f, FireStep());
        if (steps >= MaxStepsPerFrame && timer < 0f) timer = 0f;
    }

    /// <summary>Fire the next step of the pattern. Returns game seconds until the following step.</summary>
    float FireStep()
    {
        float speedBase = tuning.baseSpeed;
        switch (pattern.type)
        {
            case PatternType.Line:
            {
                // Straight stream of 4-6 zombies, then a pause.
                float speed = speedBase * 1.2f;
                Vector2 dir = Rotate(point.Inward, lineAngle);
                Spawn(Behind(point, 0.6f), dir, speed);
                step++;
                if (step < burstLength) return tuning.PitchAlong / speed;
                step = 0;
                burstLength = Random.Range(4, 7);
                lineAngle = Mathf.Clamp(lineAngle + Random.Range(-15f, 15f), -30f, 30f);
                return 1.0f;
            }

            case PatternType.Fan:
            {
                // 4 zombies over 60 degrees, aimed at the player but kept pointing into the room.
                const int count = 4;
                const float spread = 60f;
                float stepDeg = spread / (count - 1);
                float back = Mathf.Min(tuning.PitchAcross / (stepDeg * Mathf.Deg2Rad), MaxBackOffset);
                Vector2 origin = Behind(point, back);
                Vector2 center = ClampedAim(origin, point.Inward, 55f);
                for (int i = 0; i < count; i++)
                    Spawn(origin, Rotate(center, -spread * 0.5f + stepDeg * i), speedBase);
                return 1.5f;
            }

            case PatternType.WallGap:
            {
                // A full row with one gap, marching into the room: across the zone from the top/bottom
                // walls, across the room height from the side walls.
                float speed = speedBase * 0.7f;
                bool side = point.IsSide;
                Vector2 line = point.Mouth - point.Inward * 0.6f;
                var grid = CurrentFloor.Grid;
                float min = side ? 1.4f : zone.MinX + 0.4f;
                float max = side ? (grid != null ? grid.Height - 1.4f : point.Mouth.y + 4f) : zone.MaxX + 0.6f;
                float gapCenter = Random.Range(min + tuning.wallGapWidth * 0.5f, max - tuning.wallGapWidth * 0.5f);
                float halfGap = tuning.wallGapWidth * 0.5f + tuning.bodySize.x * 0.5f;
                for (float t = min; t <= max; t += tuning.PitchAcross)
                    if (Mathf.Abs(t - gapCenter) > halfGap)
                        Spawn(side ? new Vector2(line.x, t) : new Vector2(t, line.y), point.Inward, speed);
                return 2.8f;
            }

            case PatternType.Spiral:
            {
                // 3 rotating arms from a vent.
                const int arms = 3;
                float speed = speedBase * 0.9f;
                for (int i = 0; i < arms; i++)
                {
                    Vector2 dir = Rotate(Vector2.right, spin + 360f / arms * i);
                    Spawn(point.Mouth + dir * 0.35f, dir, speed);
                }
                return tuning.PitchAlong / speed * 1.15f;
            }

            case PatternType.Burst:
            {
                float speed = speedBase * 0.9f;
                if (point.IsVent)
                {
                    // Full ring.
                    const int count = 10;
                    float stepRad = Mathf.PI * 2f / count;
                    float radius = Mathf.Max(0.35f, tuning.PitchAcross / stepRad);
                    float offset = Random.Range(0f, 360f);
                    for (int i = 0; i < count; i++)
                    {
                        Vector2 dir = Rotate(Vector2.right, offset + 360f / count * i);
                        Spawn(point.Mouth + dir * radius, dir, speed);
                    }
                }
                else
                {
                    // Half ring pouring out of a door.
                    const int count = 6;
                    const float spread = 150f;
                    float stepDeg = spread / (count - 1);
                    float back = Mathf.Min(tuning.PitchAcross / (stepDeg * Mathf.Deg2Rad), MaxBackOffset);
                    Vector2 origin = Behind(point, back);
                    for (int i = 0; i < count; i++)
                        Spawn(origin, Rotate(point.Inward, -spread * 0.5f + stepDeg * i), speed);
                }
                return 2.0f;
            }

            case PatternType.Crossfire:
            {
                // Aimed volleys of 3, alternating between the top and bottom spawn.
                const int volley = 3;
                float speed = speedBase * 1.25f;
                var from = (step / volley) % 2 == 0 || partner == null ? point : partner;
                Vector2 origin = Behind(from, 0.6f);
                Spawn(origin, ClampedAim(origin, from.Inward, 70f), speed);
                step++;
                if (step % volley != 0) return tuning.PitchAlong / speed;
                return 0.7f;
            }
        }
        return 1f;
    }

    void Spawn(Vector2 position, Vector2 direction, float speed)
    {
        BulletPool.Spawn(zombiePrefab, position, direction.normalized * (speed * ZombieSpeedMultiplier));
    }

    /// <summary>A point behind the wall (outside the room) so zombies are hidden as they spread out.</summary>
    static Vector2 Behind(SpawnPoint spawn, float distance) => spawn.Mouth - spawn.Inward * distance;

    /// <summary>Direction toward the player, clamped to within maxDegrees of the inward direction.</summary>
    static Vector2 ClampedAim(Vector2 from, Vector2 inward, float maxDegrees)
    {
        var player = PlayerMovement.Instance;
        if (player == null) return inward;
        Vector2 toPlayer = (Vector2)player.transform.position - from;
        if (toPlayer.sqrMagnitude < 1e-4f) return inward;
        float angle = Mathf.Clamp(Vector2.SignedAngle(inward, toPlayer), -maxDegrees, maxDegrees);
        return Rotate(inward, angle);
    }

    static Vector2 Rotate(Vector2 v, float degrees)
    {
        float r = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(r), s = Mathf.Sin(r);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }

    void OnDrawGizmos()
    {
        if (point == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(point.Mouth, 0.3f);
    }
}
