using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Owns the zombies on the current floor: creates one <see cref="HordeEmitter"/> per placed director pick,
/// scales their speed with depth, speeds them up the longer the player lingers, and clears everything.
/// </summary>
public class HordeManager : MonoBehaviour
{
    [SerializeField] HordeSettings hordeSettings;
    [SerializeField] RunSettings runSettings;
    [Tooltip("Zombie prefab: SpriteRenderer + Bullet + Zombie.")]
    [SerializeField] Bullet zombiePrefab;
    [Tooltip("One emitter is placed per director pick.")]
    [SerializeField] HordeEmitter emitterPrefab;

    readonly List<HordeEmitter> emitters = new();
    float floorTime;
    bool active;

    public int EmitterCount => emitters.Count;
    /// <summary>Current linger fire-rate multiplier (1 = normal).</summary>
    public float LingerMultiplier => HordeEmitter.FireRateMultiplier;

    void OnDisable()
    {
        // Only drop emitters here: touching BulletPool.Instance while quitting would create a new pool.
        foreach (var emitter in emitters)
            if (emitter != null) Destroy(emitter.gameObject);
        emitters.Clear();
        active = false;
    }

    /// <summary>Start the floor's horde. Safe floors (no director result) spawn nothing.</summary>
    public void Spawn(GeneratedFloor floor)
    {
        Clear();
        HordeEmitter.ZombieSpeedMultiplier = runSettings.SpeedMultiplierFor(floor.FloorNumber);
        HordeEmitter.FireRateMultiplier = 1f;
        floorTime = 0f;
        active = true;

        if (floor.Director == null) return;
        foreach (var pick in floor.Director.Picks)
        {
            if (!pick.Placed) continue;
            var emitter = Instantiate(emitterPrefab, transform);
            emitter.name = $"Emitter {pick.Pattern.name}";
            var stage = new PatternStage
            {
                Point = pick.Point,
                Partner = pick.Partner,
                Zone = floor.Grid.Zones[Mathf.Clamp(pick.Zone, 0, floor.Grid.Zones.Count - 1)],
                Grid = floor.Grid,
                Settings = hordeSettings,
            };
            emitter.Init(pick.Pattern, stage, zombiePrefab, pick.StartDelay >= 0f
                ? pick.StartDelay
                : Random.Range(hordeSettings.startDelay.x, hordeSettings.startDelay.y));
            emitters.Add(emitter);
        }
    }

    /// <summary>Remove all emitters and every zombie on screen.</summary>
    public void Clear()
    {
        foreach (var emitter in emitters)
            if (emitter != null) Destroy(emitter.gameObject);
        emitters.Clear();
        active = false;
        HordeEmitter.FireRateMultiplier = 1f;
        BulletPool.Instance.ClearAll();
    }

    void Update()
    {
        if (!active) return;
        // Linger speed-up runs on real time: standing still to wait it out is never safe.
        floorTime += Time.unscaledDeltaTime;
        HordeEmitter.FireRateMultiplier = runSettings.LingerMultiplier(floorTime);
    }
}
