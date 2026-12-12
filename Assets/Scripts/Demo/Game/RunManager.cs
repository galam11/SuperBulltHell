using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The endless-descent loop: build floor -> player crosses -> stairwell -> next floor with a bigger budget.
/// Death sends the run back to the roof. Every Nth floor is a safe survivors floor.
/// Keys: R regenerates the current floor, Tab toggles the debug overlay.
/// </summary>
public class RunManager : MonoBehaviour
{
    public static RunManager Instance { get; private set; }

    enum State { Playing, Descending, Dying }

    FloorConfig floorCfg;
    RunConfig runCfg;
    DirectorConfig directorCfg;
    HordeTuning horde;
    HordePattern[] catalog;

    PlayerMovement player;
    PlayerHitbox hitbox;
    PlayerShooter shooter;
    FloorView view;
    CameraRig cameraRig;
    Bullet zombiePrefab;
    Transform emitterRoot;
    readonly List<HordeEmitter> emitters = new();

    State state;
    float stateUntil;
    int runSeed;
    int regenerations;
    float floorTime;

    public int Floor { get; private set; } = 1;
    public int Hp { get; private set; }
    public int MaxHp => runCfg.maxHp;
    public int BestFloor { get; private set; } = 1;
    public GeneratedFloor Current { get; private set; }
    public bool DebugVisible { get; private set; }
    /// <summary>P toggles: the player walks the BFS safe path by itself.</summary>
    public bool Autopilot { get; set; }
    int autopilotIndex;
    const float autopilotSpeed = 4.5f;
    public float LingerMultiplier => HordeEmitter.RateMultiplier;
    public PlayerShooter Shooter => shooter;
    public string Banner { get; private set; }
    public string SubBanner { get; private set; }
    public float BannerUntil { get; private set; }

    public void Setup(FloorConfig floor, RunConfig run, DirectorConfig director, HordeTuning tuning,
        HordePattern[] patterns, PlayerMovement playerMovement, PlayerShooter playerShooter, FloorView floorView,
        CameraRig rig, Bullet zombie)
    {
        floorCfg = floor;
        runCfg = run;
        directorCfg = director;
        horde = tuning;
        catalog = patterns;
        player = playerMovement;
        hitbox = playerMovement.GetComponent<PlayerHitbox>();
        shooter = playerShooter;
        view = floorView;
        cameraRig = rig;
        zombiePrefab = zombie;

        emitterRoot = new GameObject("Emitters").transform;
        emitterRoot.SetParent(transform, false);

        if (hitbox != null) hitbox.Hit += OnPlayerHit;
        StartRun();
    }

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (hitbox != null) hitbox.Hit -= OnPlayerHit;
        HordeEmitter.RateMultiplier = 1f;
        HordeEmitter.SpeedMultiplier = 1f;
    }

    void StartRun()
    {
        Floor = 1;
        Hp = runCfg.maxHp;
        runSeed = Random.Range(1, int.MaxValue);
        regenerations = 0;
        BuildFloor();
        ShowBanner("ROOF", "Helicopter drop. Get to the stairwell.", 2.2f);
    }

    void BuildFloor()
    {
        ClearHorde();

        int seed = unchecked(runSeed + Floor * 7919 + regenerations * 104729);
        Current = FloorPipeline.Generate(Floor, seed, floorCfg, runCfg, directorCfg, catalog);
        var grid = Current.Grid;

        Zombie.Grid = grid;
        PlayerGridCollider.Grid = grid;
        view.Build(grid, floorCfg);
        view.BuildDebug(grid, Current.Danger, Current.Path);
        view.SetDebugVisible(DebugVisible);

        if (Current.Director != null)
        {
            foreach (var pick in Current.Director.Picks)
            {
                if (!pick.Placed) continue;
                var go = new GameObject($"Emitter {pick.Pattern.name}");
                go.transform.SetParent(emitterRoot, false);
                var emitter = go.AddComponent<HordeEmitter>();
                emitter.Init(pick.Pattern, pick.Point, pick.Partner, grid.Zones[pick.Zone], zombiePrefab, horde,
                    Random.Range(0.4f, 1.2f));
                emitters.Add(emitter);
                view.SetActive(pick.Point);
                if (pick.Partner != null) view.SetActive(pick.Partner);
            }
        }

        if (Current.IsSafe) BuildSurvivors(grid);

        HordeEmitter.SpeedMultiplier = Mathf.Min(runCfg.maxSpeedMultiplier, 1f + runCfg.speedPerFloor * (Floor - 1));
        HordeEmitter.RateMultiplier = 1f;
        floorTime = 0f;

        // Teleport without the jump counting as movement for the time-slow mechanic.
        player.enabled = false;
        player.transform.position = FloorGrid.Center(grid.Entrance);
        player.enabled = true;

        autopilotIndex = 0;
        shooter.Refill();
        shooter.CanShoot = true;
        cameraRig.Frame(grid.Bounds, player.transform);
        state = State.Playing;
    }

    void BuildSurvivors(FloorGrid grid)
    {
        // A barricaded group waiting next to the stairwell (the pad there is always clear).
        Vector2 exit = FloorGrid.Center(grid.Exit);
        for (int i = 0; i < 5; i++)
        {
            float y = Mathf.Clamp(exit.y + (i - 2) * 0.8f, 1.6f, grid.Height - 1.6f);
            float x = exit.x - 1.6f - (i % 2) * 0.6f;
            view.AddDecal(new Vector2(x, y), DemoArt.Capsule, horde.bodySize, new Color(1f, 0.85f, 0.35f));
        }
        Hp = runCfg.maxHp;
    }

    void ClearHorde()
    {
        foreach (var emitter in emitters)
            if (emitter != null) Destroy(emitter.gameObject);
        emitters.Clear();
        BulletPool.Instance.ClearAll();
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.tabKey.wasPressedThisFrame)
            {
                DebugVisible = !DebugVisible;
                view.SetDebugVisible(DebugVisible);
            }
            if (keyboard.pKey.wasPressedThisFrame)
                Autopilot = !Autopilot;
            if (keyboard.rKey.wasPressedThisFrame && state == State.Playing)
            {
                regenerations++;
                BuildFloor();
                ShowBanner($"FLOOR {Floor}", "Regenerated", 1f);
                return;
            }
        }

        if (state != State.Playing)
        {
            if (Time.unscaledTime < stateUntil) return;
            if (state == State.Descending)
            {
                Floor++;
                BestFloor = Mathf.Max(BestFloor, Floor);
                BuildFloor();
                if (Current.IsSafe) ShowBanner($"FLOOR {Floor}  -  SAFE", "Survivors resupply you: HP and ammo restored.", 2.4f);
                else ShowBanner($"FLOOR {Floor}", $"Budget {Current.Director?.Budget ?? 0}", 1.4f);
            }
            else
            {
                StartRun();
            }
            return;
        }

        if (Autopilot) StepAutopilot();

        // Linger speed-up: the longer you stay, the faster emitters fire.
        floorTime += Time.unscaledDeltaTime;
        float linger = 1f + Mathf.Max(0f, floorTime - runCfg.lingerGrace) / runCfg.lingerRamp;
        HordeEmitter.RateMultiplier = Mathf.Min(runCfg.lingerMax, linger);

        // Reached the stairwell?
        var grid = Current.Grid;
        Vector2 exit = FloorGrid.Center(grid.Exit);
        if (((Vector2)player.transform.position - exit).sqrMagnitude < 0.45f * 0.45f)
        {
            state = State.Descending;
            stateUntil = Time.unscaledTime + runCfg.descendDelay;
            shooter.CanShoot = false;
            ClearHorde();
            ShowBanner("DESCENDING...", "", runCfg.descendDelay);
        }
    }

    /// <summary>Showcase / test mode: walk the validated safe path. Moving the transform counts as moving, so time runs.</summary>
    void StepAutopilot()
    {
        var path = Current.Path;
        if (path == null || autopilotIndex >= path.Count) return;

        Vector2 p = player.transform.position;
        Vector2 target = FloorGrid.Center(path[autopilotIndex]);
        float step = autopilotSpeed * Time.unscaledDeltaTime;
        Vector2 next = Vector2.MoveTowards(p, target, step);
        player.transform.position = new Vector3(next.x, next.y, player.transform.position.z);
        if ((next - target).sqrMagnitude < 0.01f) autopilotIndex++;
    }

    void OnPlayerHit(int _)
    {
        if (state != State.Playing) return;
        Hp--;
        if (Hp > 0) return;

        state = State.Dying;
        stateUntil = Time.unscaledTime + runCfg.deathDelay;
        shooter.CanShoot = false;
        ClearHorde();
        ShowBanner("YOU WENT DOWN", $"Reached floor {Floor}. The helicopter takes you back to the roof.", runCfg.deathDelay);
    }

    void ShowBanner(string title, string subtitle, float seconds)
    {
        Banner = title;
        SubBanner = subtitle;
        BannerUntil = Time.unscaledTime + seconds;
    }

    void OnDrawGizmos()
    {
        if (Current != null)
            FloorDebugGizmos.Draw(Current.Grid, Current.Danger, Current.Path, Current.Director);
    }
}
