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

    PatternDefinition pattern;
    SpawnPoint point;
    Bullet zombiePrefab;
    PatternPlayer player;

    public PatternDefinition Pattern => pattern;
    public SpawnPoint Point => point;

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
        if (player == null || zombiePrefab == null) return;
        var target = PlayerMovement.Instance;
        player.Advance(Time.deltaTime * FireRateMultiplier, Time.deltaTime * ZombieSpeedMultiplier,
            target != null ? (Vector2?)target.transform.position : null);
    }

    void SpawnZombie(ZombieLaunch launch)
    {
        // Curve and acceleration scale with the speed, so a pattern keeps its shape on deeper floors.
        float m = ZombieSpeedMultiplier;
        var zombie = BulletPool.Spawn(zombiePrefab, launch.Position, launch.Velocity * m, launch.Curve * m, launch.Acceleration * m * m);
        if (launch.Entry.Seconds <= 0f || zombie == null) return;
        launch.Entry.Seconds /= m;
        launch.Entry.Speed *= m;
        zombie.EnterAlong(launch.Entry);
    }

    void OnDrawGizmos()
    {
        if (point == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(point.Mouth, 0.3f);
    }
}
