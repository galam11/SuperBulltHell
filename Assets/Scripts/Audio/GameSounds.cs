using UnityEngine;

/// <summary>Decides which sound belongs to what happens in the game. It only listens; <see cref="SoundPlayer"/> and the <see cref="SoundLoop"/>s make the noise.</summary>
[RequireComponent(typeof(SoundPlayer), typeof(MusicPlayer))]
public class GameSounds : MonoBehaviour
{
    [SerializeField] SoundSettings settings;
    [SerializeField] SoundLoop heartbeat;
    [SerializeField] SoundLoop frozenAir;
    [SerializeField] SoundLoop horde;

    [Header("Set in the scene")]
    [SerializeField] RunManager run;
    [SerializeField] SpecialFloorRunner specialFloors;
    [SerializeField] PlayerMonitor player;

    SoundPlayer sounds;
    MusicPlayer music;
    PlayerHealth health;
    PlayerMovement movement;
    PickupCollector collector;
    bool playing; // between the start of a floor and its end
    int knownHp;
    float untilFootstep, untilGroan;
    string shownLine = "";

    void Awake()
    {
        sounds = GetComponent<SoundPlayer>();
        music = GetComponent<MusicPlayer>();
        if (player == null) return;
        health = player.GetComponent<PlayerHealth>();
        movement = player.GetComponent<PlayerMovement>();
        collector = player.GetComponent<PickupCollector>();
    }

    void Start()
    {
        heartbeat.Use(settings.heartbeatLoop);
        frozenAir.Use(settings.frozenAirLoop);
        horde.Use(settings.hordeLoop);
    }

    void OnEnable()
    {
        if (run == null || player == null)
        {
            Debug.LogWarning("GameSounds needs the Run and the Player of the scene. Drag them in on its Sound object, under Set In The Scene.", this);
            enabled = false;
            return;
        }
        run.FloorStarted += OnFloorStarted;
        run.Descending += OnStairs;
        run.Won += OnStairs;
        run.Downed += OnDowned;
        player.Happened += OnHappened;
        health.Changed += OnHpChanged;
        collector.PickedUp += OnPickedUp;
        Zombie.Killed += OnZombieKilled;
        HordeEmitter.Opened += OnSpawnOpened;
        Boss.Appeared += OnBossAppeared;
        Boss.WasShot += OnBossShot;
        Boss.Died += OnBossDied;
    }

    void OnDisable()
    {
        if (run == null || player == null) return;
        run.FloorStarted -= OnFloorStarted;
        run.Descending -= OnStairs;
        run.Won -= OnStairs;
        run.Downed -= OnDowned;
        player.Happened -= OnHappened;
        health.Changed -= OnHpChanged;
        collector.PickedUp -= OnPickedUp;
        Zombie.Killed -= OnZombieKilled;
        HordeEmitter.Opened -= OnSpawnOpened;
        Boss.Appeared -= OnBossAppeared;
        Boss.WasShot -= OnBossShot;
        Boss.Died -= OnBossDied;
    }

    void OnFloorStarted(GeneratedFloor floor, FloorStartReason reason)
    {
        playing = true;
        knownHp = health.Hp;
        untilFootstep = settings.cellsPerFootstep;
        untilGroan = NextGroan();
    }

    void OnStairs(int _)
    {
        playing = false;
        sounds.Play(settings.stairwellDoor);
    }

    void OnDowned(int _)
    {
        playing = false;
        sounds.Play(settings.playerDeath);
    }

    void OnHappened(PlayerEvent what)
    {
        switch (what)
        {
            case PlayerEvent.Shot: sounds.Play(settings.shot); break;
            case PlayerEvent.WeaponRanOut: sounds.Play(settings.weaponRanOut); break;
            case PlayerEvent.LostHp:
            case PlayerEvent.ArmorBroke:
                sounds.Play(settings.zombieHitsPlayer);
                if (!health.IsDead) sounds.Play(settings.hurt);
                break;
        }
    }

    void OnHpChanged(int hp)
    {
        if (playing && hp > knownHp) sounds.Play(settings.heal);
        knownHp = hp;
    }

    void OnPickedUp() => sounds.Play(settings.pickUp);
    void OnZombieKilled(Zombie zombie) => sounds.Play(settings.zombieDeath, zombie.transform.position);
    void OnSpawnOpened(SpawnPoint point) => sounds.Play(settings.OpeningOf(point.Kind), point.Mouth);
    void OnBossAppeared(Boss boss) => sounds.Play(settings.bossAppears);
    void OnBossShot(Boss boss) => sounds.Play(settings.bossHit);
    void OnBossDied(Boss boss) => sounds.Play(settings.bossDeath);

    void Update()
    {
        bool paused = Time.timeScale <= 0f;
        UpdateLoops(paused);
        if (paused) return;
        UpdateTextLine();
        if (!playing) return;
        UpdateFootsteps();
        UpdateGroans();
    }

    void UpdateLoops(bool paused)
    {
        float volume = paused ? 0f : settings.effectsVolume;
        heartbeat.TargetVolume = playing && health.Hp == 1 ? settings.heartbeatVolume * volume : 0f;
        frozenAir.TargetVolume = playing ? music.Frozen * settings.frozenAirVolume * volume : 0f;

        float near = 0f;
        foreach (var zombie in Zombie.All) near += sounds.LoudnessAt(zombie.transform.position, out _);
        horde.TargetVolume = (1f - Mathf.Exp(-near / settings.zombiesForLoudHorde)) * settings.hordeVolume * volume;
    }

    void UpdateTextLine()
    {
        string line = specialFloors != null ? specialFloors.Message : "";
        if (line == shownLine) return;
        shownLine = line;
        if (line != "") sounds.Play(settings.textLine);
    }

    void UpdateFootsteps()
    {
        if (!movement.IsMoving) return;
        untilFootstep -= movement.Speed * Time.unscaledDeltaTime;
        if (untilFootstep > 0f) return;
        untilFootstep = settings.cellsPerFootstep;
        sounds.Play(settings.footstep);
    }

    /// <summary>On game time: a world that nearly stands still hardly groans.</summary>
    void UpdateGroans()
    {
        untilGroan -= Time.deltaTime;
        if (untilGroan > 0f || Zombie.All.Count == 0) return;
        untilGroan = NextGroan();
        sounds.Play(settings.groan, Zombie.All[Random.Range(0, Zombie.All.Count)].transform.position);
    }

    float NextGroan() => Random.Range(settings.groanEvery.x, settings.groanEvery.y);
}
