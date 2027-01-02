using System;
using UnityEngine;

/// <summary>
/// Plays one horde pattern in the scene: feeds game time and the player's position to a
/// <see cref="PatternPlayer"/> and spawns the zombies it asks for from the bullet pool.
/// Runs on scaled time (slowed by the time mechanic) times <see cref="FireRateMultiplier"/>.
/// </summary>
public class HordeEmitter : MonoBehaviour
{
    /// <summary>Linger speed-up, set by the HordeManager. 1 = normal.</summary>
    public static float FireRateMultiplier = 1f;
    /// <summary>Depth speed-up for zombie movement, set by the HordeManager.</summary>
    public static float ZombieSpeedMultiplier = 1f;

    /// <summary>The first zombie that comes out while the player is on the floor (the ones of the head start do not count).</summary>
    public static event Action<SpawnPoint> Opened;

    PatternDefinition pattern;
    SpawnPoint point;
    Bullet zombiePrefab;
    PatternPlayer player;
    bool zombieCameOut, opened;

    public PatternDefinition Pattern => pattern;
    public SpawnPoint Point => point;

    /// <summary>1 = the pattern's own pace.</summary>
    public float Pace { get; set; } = 1f;

    public void Init(PatternDefinition horde, PatternStage stage, Bullet prefab, float startDelay)
    {
        pattern = horde;
        point = stage.Point;
        zombiePrefab = prefab;
        transform.position = point.Mouth;
        player = new PatternPlayer(horde, stage, startDelay, SpawnZombie);
    }

    void Update()
    {
        var target = PlayerMovement.Instance;
        zombieCameOut = false;
        Step(Time.deltaTime, target != null ? (Vector2?)target.transform.position : null);
        if (opened || !zombieCameOut) return;
        opened = true;
        Opened?.Invoke(point);
    }

    /// <summary>Advance by <paramref name="dt"/> game seconds. <paramref name="target"/> = where the player is.</summary>
    public void Step(float dt, Vector2? target)
    {
        if (player == null || zombiePrefab == null) return;
        player.Advance(dt * FireRateMultiplier * Pace, target);
    }

    void SpawnZombie(ZombieLaunch launch)
    {
        // Curve and acceleration scale with the speed, so a pattern keeps its shape on deeper floors.
        zombieCameOut = true;
        float m = ZombieSpeedMultiplier;
        var zombie = BulletPool.Spawn(zombiePrefab, launch.Position, launch.Velocity * m, launch.Curve * m, launch.Acceleration * m * m);
        if (launch.Entry.Seconds > 0f && zombie != null) zombie.EnterAlong(launch.Entry.Faster(m));
    }

    // Reset statics when domain reload is disabled (Enter Play Mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Opened = null;

    void OnDrawGizmos()
    {
        if (point == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(point.Mouth, 0.3f);
    }
}
