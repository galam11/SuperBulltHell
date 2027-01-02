using System;
using UnityEngine;

/// <summary>Why a floor (re)started. Lets listeners (banner, analytics, audio) react differently.</summary>
public enum FloorStartReason { RunStart, Descend, Regenerate }

/// <summary>
/// The run loop and nothing else: which floor we are on, when to descend, what happens on death.
/// It coordinates the other systems in order:
///   LevelGenerator.Generate -> HordeManager.Spawn -> PlayerSpawner.Spawn
/// Views and UI listen to its events instead of being called directly.
/// </summary>
public class RunManager : MonoBehaviour
{
    enum State { Playing, Descending, Dying, Won, Stopped }

    [SerializeField] RunSettings settings;
    [SerializeField] LevelGenerator level;
    [SerializeField] HordeManager horde;
    [SerializeField] PlayerSpawner spawner;
    [SerializeField] PlayerHealth health;
    [SerializeField] PlayerShooter shooter;
    [SerializeField] PlayerItems items;
    [SerializeField] SpecialFloorRunner specialFloors;
    [Tooltip("Distance from the stairwell center that counts as reaching it.")]
    [SerializeField, Min(0.05f)] float exitRadius = 0.45f;

    public int FloorNumber { get; private set; } = 1;
    public int TotalFloors => level != null ? level.TotalFloors : 0;
    public int BestFloor { get; private set; } = 1;
    public GeneratedFloor Current => level != null ? level.Current : null;
    public RunSettings Settings => settings;
    public PlayerShooter Shooter => shooter;

    /// <summary>A floor is ready and play begins on it.</summary>
    public event Action<GeneratedFloor, FloorStartReason> FloorStarted;
    /// <summary>The player reached the stairwell. Argument: the floor just cleared.</summary>
    public event Action<int> Descending;
    /// <summary>The player died. Argument: the floor reached.</summary>
    public event Action<int> Downed;
    /// <summary>The player cleared the tower's last floor. Argument: that floor.</summary>
    public event Action<int> Won;

    State state;
    float stateUntil;
    int runSeed;
    int regenerations;
    int startFloor = 1;

    void OnEnable()
    {
        if (health != null) health.Died += OnDied;
    }

    void OnDisable()
    {
        if (health != null) health.Died -= OnDied;
    }

    void Start()
    {
        // Tower Builder "Play from here": this Play session starts (and restarts) on that floor.
        int requested = DevStartFloor.Consume();
        if (requested > 0) startFloor = Mathf.Min(requested, TotalFloors);
        StartRun();
    }

    public void StartRun()
    {
        FloorNumber = startFloor;
        BestFloor = Mathf.Max(BestFloor, FloorNumber);
        runSeed = UnityEngine.Random.Range(1, int.MaxValue);
        regenerations = 0;
        if (items != null) items.Clear();
        health.ResetForRun();
        if (shooter != null) shooter.EquipStartingWeapon();
        EnterFloor(FloorStartReason.RunStart);
    }

    /// <summary>Build the current floor again with a new seed (debug / designer tool).</summary>
    public void Regenerate()
    {
        if (state != State.Playing) return;
        regenerations++;
        EnterFloor(FloorStartReason.Regenerate);
    }

    void EnterFloor(FloorStartReason reason)
    {
        int seed = unchecked(runSeed + FloorNumber * 7919 + regenerations * 104729);
        var floor = level.Generate(FloorNumber, seed);
        if (floor == null)
        {
            StopPlaying();
            return;
        }
        horde.Spawn(floor);
        spawner.Spawn(floor.Grid);

        health.Invincible = false;
        state = State.Playing;
        FloorStarted?.Invoke(floor, reason);
    }

    /// <summary>The tower is not set up (the LevelGenerator said what is wrong): nothing goes on until Play is started again.</summary>
    void StopPlaying()
    {
        state = State.Stopped;
        health.Invincible = true;
        if (shooter != null) shooter.CanShoot = false;
        horde.Clear();
    }

    void Update()
    {
        if (state == State.Stopped) return;
        if (state != State.Playing)
        {
            if (Time.unscaledTime < stateUntil) return;
            if (state == State.Descending)
            {
                if (items != null) items.EndFloor();
                FloorNumber++;
                BestFloor = Mathf.Max(BestFloor, FloorNumber);
                EnterFloor(FloorStartReason.Descend);
            }
            else
            {
                StartRun();
            }
            return;
        }

        var grid = level.Current?.Grid;
        if (grid == null || specialFloors != null && !specialFloors.ExitIsOpen) return;
        Vector2 exit = FloorGrid.Center(grid.Exit);
        if (((Vector2)spawner.Player.transform.position - exit).sqrMagnitude < exitRadius * exitRadius)
        {
            // The tower's last floor ends the run with a win; any other stairwell goes one floor down.
            if (level.IsLastFloor(FloorNumber)) BeginTransition(State.Won, settings.winDelay);
            else BeginTransition(State.Descending, settings.descendDelay);
        }
    }

    void OnDied()
    {
        if (state != State.Playing) return;
        BeginTransition(State.Dying, settings.deathDelay);
    }

    void BeginTransition(State next, float seconds)
    {
        state = next;
        stateUntil = Time.unscaledTime + seconds;
        health.Invincible = true;
        if (shooter != null) shooter.CanShoot = false;
        horde.Clear();

        switch (next)
        {
            case State.Descending: Descending?.Invoke(FloorNumber); break;
            case State.Won: Won?.Invoke(FloorNumber); break;
            default: Downed?.Invoke(FloorNumber); break;
        }
    }
}
