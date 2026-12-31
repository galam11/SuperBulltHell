using UnityEngine;

/// <summary>Every sound of the game and how loud it is. The music of a floor is set on its <see cref="FloorSettings"/> or <see cref="SpecialFloor"/>.</summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Settings/Sound", fileName = "SoundSettings")]
public class SoundSettings : ScriptableObject
{
    [Header("Volume")]
    [Range(0f, 1f)] public float musicVolume = 0.6f;
    [Range(0f, 1f)] public float effectsVolume = 0.8f;

    [Header("Music")]
    [Tooltip("Real seconds one track takes to fade into the next.")]
    [Min(0.01f)] public float musicFadeSeconds = 1f;
    [Tooltip("Real seconds without walking or moving the mouse before the frozen music and the frozen air start.")]
    [Min(0f)] public float frozenAfterSeconds = 3f;
    [Tooltip("Real seconds the frozen music takes to fade in.")]
    [Min(0.01f)] public float frozenFadeInSeconds = 1.5f;
    [Tooltip("Real seconds the normal music takes to come back when the player walks or moves the mouse.")]
    [Min(0.01f)] public float frozenFadeSeconds = 0.25f;
    [Tooltip("How loud the floor's music stays under the stairs music.")]
    [Range(0f, 1f)] public float musicUnderStairs = 0.3f;
    [Tooltip("A run starts. The floor's music starts when it ends.")]
    public AudioClip runStartMusic;
    public AudioClip stairsMusic;
    public AudioClip deathMusic;
    public AudioClip winMusic;

    [Header("Player")]
    public SoundCue shot = new();
    public SoundCue weaponRanOut = new();
    public SoundCue pickUp = new();
    public SoundCue heal = new();
    public SoundCue hurt = new();
    public SoundCue playerDeath = new();
    public SoundCue footstep = new();
    [Tooltip("Cells the player walks between two footsteps.")]
    [Min(0.1f)] public float cellsPerFootstep = 1.9f;
    [Tooltip("Heard at 1 HP.")]
    public AudioClip heartbeatLoop;
    [Range(0f, 1f)] public float heartbeatVolume = 0.7f;

    [Header("Standing still")]
    public AudioClip frozenAirLoop;
    [Range(0f, 1f)] public float frozenAirVolume = 0.35f;

    [Header("Zombies")]
    public SoundCue zombieHitsPlayer = new();
    public SoundCue zombieDeath = new();
    public SoundCue groan = new();
    [Tooltip("Game seconds between groans, random between these two. Slow time makes them rarer.")]
    public Vector2 groanEvery = new(1.5f, 4f);
    public AudioClip hordeLoop;
    [Range(0f, 1f)] public float hordeVolume = 0.5f;
    [Tooltip("Zombies in hearing distance that make the horde loop about two thirds of its full volume.")]
    [Min(1f)] public float zombiesForLoudHorde = 8f;
    [Tooltip("Cells from the player where a sound of the world is no longer heard.")]
    [Min(1f)] public float hearingDistance = 14f;

    [Header("First zombie out of a spawn point")]
    public SoundCue doorOpens = new();
    public SoundCue elevatorOpens = new();
    public SoundCue windowBreaks = new();
    public SoundCue ventBursts = new();

    [Header("Floors")]
    public SoundCue stairwellDoor = new();
    [Tooltip("A new line of text appears.")]
    public SoundCue textLine = new();

    [Header("Boss")]
    public SoundCue bossAppears = new();
    public SoundCue bossHit = new();
    public SoundCue bossDeath = new();

    public SoundCue OpeningOf(SpawnKind kind) => kind switch
    {
        SpawnKind.Elevator => elevatorOpens,
        SpawnKind.Window => windowBreaks,
        SpawnKind.Vent => ventBursts,
        _ => doorOpens,
    };
}
