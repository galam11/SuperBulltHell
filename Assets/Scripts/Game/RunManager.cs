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
    enum State { Playing, Descending, Dying }

    [SerializeField] RunSettings settings;
    [SerializeField] LevelGenerator level;
    [SerializeField] HordeManager horde;
    [SerializeField] PlayerSpawner spawner;
    [SerializeField] PlayerHealth health;
    [SerializeField] PlayerShooter shooter;
    [Tooltip("Distance from the stairwell center that counts as reaching it.")]
    [SerializeField, Min(0.05f)] float exitRadius = 0.45f;

    public int Floor { get; private set; } = 1;
    public int BestFloor { get; private set; } = 1;
    public GeneratedFloor Current => level != null ? level.Current : null;
    public bool IsPlaying => state == State.Playing;
    public RunSettings Settings => settings;

    /// <summary>A floor is ready and play begins on it.</summary>
    public event Action<GeneratedFloor, FloorStartReason> FloorStarted;
    /// <summary>The player reached the stairwell. Argument: the floor just cleared.</summary>
    public event Action<int> Descending;
    /// <summary>The player died. Argument: the floor reached.</summary>
    public event Action<int> Downed;

    State state;
    float stateUntil;
    int runSeed;
    int regenerations;

    void OnEnable()
    {
        if (health != null) health.Died += OnDied;
    }

    void OnDisable()
    {
        if (health != null) health.Died -= OnDied;
    }

    void Start() => StartRun();

    public void StartRun()
    {
        Floor = 1;
        runSeed = UnityEngine.Random.Range(1, int.MaxValue);
        regenerations = 0;
        health.Restore();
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
        int seed = unchecked(runSeed + Floor * 7919 + regenerations * 104729);
        var floor = level.Generate(Floor, seed);
        horde.Spawn(floor);
        spawner.Spawn(floor.Grid);
        if (floor.IsSafe) health.Restore(); // survivors resupply you

        health.Invincible = false;
        state = State.Playing;
        FloorStarted?.Invoke(floor, reason);
    }

    void Update()
    {
        if (state != State.Playing)
        {
            if (Time.unscaledTime < stateUntil) return;
            if (state == State.Descending)
            {
                Floor++;
                BestFloor = Mathf.Max(BestFloor, Floor);
                EnterFloor(FloorStartReason.Descend);
            }
            else
            {
                StartRun();
            }
            return;
        }

        var grid = level.Current?.Grid;
        if (grid == null) return;
        Vector2 exit = FloorGrid.Center(grid.Exit);
        if (((Vector2)spawner.Player.transform.position - exit).sqrMagnitude < exitRadius * exitRadius)
            BeginTransition(State.Descending, settings.descendDelay);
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

        if (next == State.Descending) Descending?.Invoke(Floor);
        else Downed?.Invoke(Floor);
    }
}
