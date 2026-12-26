using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Owns the zombies on the current floor: creates one <see cref="HordeEmitter"/> per placed director pick,
/// scales their speed with depth, speeds them up the longer the player lingers, and clears everything.
/// </summary>
public class HordeManager : MonoBehaviour
{
    [SerializeField] HordeSettings hordeSettings;
    [Tooltip("Zombie prefab: SpriteRenderer + Bullet + Zombie.")]
    [SerializeField] Bullet zombiePrefab;
    [Tooltip("One emitter is placed per director pick.")]
    [SerializeField] HordeEmitter emitterPrefab;

    const float HeadStartStep = 1f / 30f;

    readonly List<HordeEmitter> emitters = new();
    TowerRules rules;
    FloorGrid grid;
    float floorTime;
    bool active;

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

    /// <summary>Start the floor's horde. Floors without zombies (no director result) spawn nothing.</summary>
    public void Spawn(GeneratedFloor floor)
    {
        Clear();
        rules = floor.Rules;
        grid = floor.Grid;
        HordeEmitter.ZombieSpeedMultiplier = rules.SpeedMultiplierFor(floor.FloorNumber);
        HordeEmitter.FireRateMultiplier = 1f;
        floorTime = 0f;
        active = floor.Special == null || floor.Special.hordeSpeedsUp;

        if (floor.Director == null) return;
        foreach (var pick in floor.Director.Picks)
        {
            if (!pick.Placed) continue;
            Play(pick.Pattern, pick.Point, pick.Partner, pick.StartDelay >= 0f
                ? pick.StartDelay
                : Random.Range(hordeSettings.startDelay.x, hordeSettings.startDelay.y), zone: pick.Zone);
        }
        // Special floors choose their own start delays, so they always begin as they were designed.
        if (floor.Special == null) GiveHeadStart(rules.HeadStartFor(floor.FloorNumber), FloorGrid.Center(grid.Entrance));
    }

    /// <summary>
    /// Let the horde walk for a while before the player is there, so the floor is already dangerous on arrival.
    /// Nothing is damaged meanwhile, and the area around the entrance is left free.
    /// </summary>
    void GiveHeadStart(float seconds, Vector2 entrance)
    {
        for (float time = 0f; time < seconds; time += HeadStartStep)
        {
            foreach (var emitter in emitters) emitter.Step(HeadStartStep, entrance);
            for (int i = Zombie.All.Count - 1; i >= 0; i--)
            {
                var zombie = Zombie.All[i];
                zombie.Body.Step(HeadStartStep, canHit: false);
                if (zombie.isActiveAndEnabled) zombie.ApplyFloorRules(damageDesks: false);
            }
        }
        if (seconds <= 0f) return;

        float clear = rules.clearRadiusAtEntrance;
        for (int i = Zombie.All.Count - 1; i >= 0; i--)
        {
            var body = Zombie.All[i].Body;
            if (((Vector2)body.transform.position - entrance).sqrMagnitude < clear * clear) body.Despawn();
        }
    }

    /// <summary>Start one more pattern on the current floor (a boss sends these from where it stands).</summary>
    /// <param name="zone">Negative = the zone of the point.</param>
    public HordeEmitter Play(PatternDefinition pattern, SpawnPoint point, SpawnPoint partner, float startDelay, float pace = 1f, int zone = -1)
    {
        var emitter = Instantiate(emitterPrefab, transform);
        emitter.name = $"Emitter {pattern.name}";
        emitter.Pace = pace;
        emitter.Init(pattern, new PatternStage
        {
            Point = point,
            Partner = partner,
            Zone = grid.Zones[Mathf.Clamp(zone >= 0 ? zone : point.Zone, 0, grid.Zones.Count - 1)],
            Grid = grid,
            Settings = hordeSettings,
        }, zombiePrefab, startDelay);
        emitters.Add(emitter);
        return emitter;
    }

    /// <summary>End one pattern. Its zombies keep walking.</summary>
    public void Stop(HordeEmitter emitter)
    {
        emitters.Remove(emitter);
        if (emitter != null) Destroy(emitter.gameObject);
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
        HordeEmitter.FireRateMultiplier = rules.LingerMultiplier(floorTime);
    }
}
