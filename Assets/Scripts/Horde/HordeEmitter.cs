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

    HordePattern pattern;
    SpawnPoint point;
    Bullet zombiePrefab;
    PatternPlayer player;

    public HordePattern Pattern => pattern;
    public SpawnPoint Point => point;

    public void Init(HordePattern horde, PatternStage stage, Bullet prefab, float startDelay)
    {
        pattern = horde;
        point = stage.Point;
        zombiePrefab = prefab;
        transform.position = point.Mouth;
        if (horde.definition == null)
        {
            Debug.LogWarning($"Horde pattern '{horde.name}' has no definition in the director catalog: nothing spawns.", this);
            return;
        }
        player = new PatternPlayer(horde.definition, stage, startDelay, SpawnZombie);
    }

    void Update()
    {
        if (player == null || zombiePrefab == null) return;
        var target = PlayerMovement.Instance;
        player.Advance(Time.deltaTime * FireRateMultiplier, target != null ? (Vector2?)target.transform.position : null);
    }

    void SpawnZombie(Vector2 position, Vector2 velocity, float curve, float acceleration)
    {
        // Curve and acceleration scale with the speed, so a pattern keeps its shape on deeper floors.
        float m = ZombieSpeedMultiplier;
        BulletPool.Spawn(zombiePrefab, position, velocity * m, curve * m, acceleration * m * m);
    }

    void OnDrawGizmos()
    {
        if (point == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(point.Mouth, 0.3f);
    }
}
