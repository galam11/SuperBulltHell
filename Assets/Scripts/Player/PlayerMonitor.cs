using System;
using UnityEngine;

/// <summary>
/// Watches the player for the items: reports what happens (<see cref="Happened"/>) and counts it (<see cref="Count"/>). It only
/// measures; what follows is up to <see cref="PlayerItems"/>. A new event or count is added here and in its enum.
/// </summary>
[DefaultExecutionOrder(-110)] // before PlayerStats, which can depend on the counts
[RequireComponent(typeof(PlayerMovement), typeof(PlayerHealth), typeof(PlayerShooter))]
public class PlayerMonitor : MonoBehaviour
{
    [Tooltip("Set in the scene.")]
    [SerializeField] RunManager run;

    /// <summary>Raised in the middle of whatever caused it, so listeners should only take note and act later.</summary>
    public event Action<PlayerEvent> Happened;

    PlayerMovement movement;
    PlayerHealth health;
    PlayerShooter shooter;
    PlayerItems items;
    int hitsThisFloor, killsThisFloor, killsThisRun;
    float secondsStill, secondsMoving, secondsOnFloor, untilNextSecond = 1f;
    bool wasMoving;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        health = GetComponent<PlayerHealth>();
        shooter = GetComponent<PlayerShooter>();
        items = GetComponent<PlayerItems>();
    }

    void OnEnable()
    {
        health.LostHp += OnLostHp;
        health.ArmorBroke += OnArmorBroke;
        shooter.Fired += OnFired;
        shooter.RanOut += OnRanOut;
        Zombie.Killed += OnKilled;
        if (run == null) return;
        run.FloorStarted += OnFloorStarted;
        run.Descending += OnFloorCleared;
    }

    void OnDisable()
    {
        health.LostHp -= OnLostHp;
        health.ArmorBroke -= OnArmorBroke;
        shooter.Fired -= OnFired;
        shooter.RanOut -= OnRanOut;
        Zombie.Killed -= OnKilled;
        if (run == null) return;
        run.FloorStarted -= OnFloorStarted;
        run.Descending -= OnFloorCleared;
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        float dt = Time.unscaledDeltaTime;
        bool moving = movement.IsMoving;
        if (moving != wasMoving)
        {
            wasMoving = moving;
            secondsStill = secondsMoving = 0f;
            Raise(moving ? PlayerEvent.StartedMoving : PlayerEvent.Stopped);
        }
        if (moving) secondsMoving += dt;
        else secondsStill += dt;
        secondsOnFloor += dt;
        untilNextSecond -= dt;
        if (untilNextSecond > 0f) return;
        untilNextSecond += 1f;
        Raise(PlayerEvent.SecondPassed);
    }

    public float Count(PlayerCount what) => what switch
    {
        PlayerCount.Hp => health.Hp,
        PlayerCount.MissingHp => Mathf.Max(0, health.MaxHp - health.Hp),
        PlayerCount.Armor => health.Armor,
        PlayerCount.HitsThisFloor => hitsThisFloor,
        PlayerCount.KillsThisFloor => killsThisFloor,
        PlayerCount.KillsThisRun => killsThisRun,
        PlayerCount.SecondsStill => secondsStill,
        PlayerCount.SecondsMoving => secondsMoving,
        PlayerCount.SecondsOnFloor => secondsOnFloor,
        PlayerCount.Ammo => shooter.Ammo,
        PlayerCount.WorkingItems => items != null ? items.Active.Count : 0,
        PlayerCount.FloorNumber => run != null ? run.FloorNumber : 1,
        _ => 0f,
    };

    /// <summary>Also called by <see cref="PlayerItems"/> for what it does itself (items taken and used).</summary>
    public void Raise(PlayerEvent what) => Happened?.Invoke(what);

    void OnLostHp()
    {
        hitsThisFloor++;
        Raise(PlayerEvent.LostHp);
    }

    void OnArmorBroke()
    {
        hitsThisFloor++;
        Raise(PlayerEvent.ArmorBroke);
    }

    void OnKilled(Zombie _)
    {
        killsThisFloor++;
        killsThisRun++;
        Raise(PlayerEvent.KilledZombie);
    }

    void OnFired() => Raise(PlayerEvent.Shot);
    void OnRanOut() => Raise(PlayerEvent.WeaponRanOut);
    void OnFloorCleared(int _) => Raise(PlayerEvent.FloorCleared);

    void OnFloorStarted(GeneratedFloor floor, FloorStartReason reason)
    {
        hitsThisFloor = killsThisFloor = 0;
        secondsOnFloor = 0f;
        if (reason == FloorStartReason.RunStart) killsThisRun = 0;
        if (reason != FloorStartReason.Regenerate) Raise(PlayerEvent.FloorStarted); // the developer key is not a new floor
    }
}
