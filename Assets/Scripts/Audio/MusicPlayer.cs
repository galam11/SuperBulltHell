using UnityEngine;

/// <summary>The music: each floor's own track, its frozen version once the player has stood still for a while, and short pieces when a run starts, a floor ends, or the player dies or wins.</summary>
public class MusicPlayer : MonoBehaviour
{
    [SerializeField] SoundSettings settings;
    [Tooltip("Two, so one track can fade into the next.")]
    [SerializeField] MusicDeck[] decks = new MusicDeck[2];
    [Tooltip("Plays the short pieces.")]
    [SerializeField] AudioSource shortPieces;
    [Tooltip("Set in the scene.")]
    [SerializeField] RunManager run;

    int current;
    bool playing;
    float secondsStill;
    float underStairs = 1f;

    /// <summary>0 = normal music, 1 = frozen music.</summary>
    public float Frozen { get; private set; }

    void OnEnable()
    {
        if (run == null) return;
        run.FloorStarted += OnFloorStarted;
        run.Descending += OnDescending;
        run.Downed += OnDowned;
        run.Won += OnWon;
    }

    void OnDisable()
    {
        if (run == null) return;
        run.FloorStarted -= OnFloorStarted;
        run.Descending -= OnDescending;
        run.Downed -= OnDowned;
        run.Won -= OnWon;
    }

    void OnFloorStarted(GeneratedFloor floor, FloorStartReason reason)
    {
        double wait = 0;
        if (reason == FloorStartReason.RunStart)
        {
            PlayShort(settings.runStartMusic);
            if (settings.runStartMusic != null) wait = settings.runStartMusic.length;
        }

        var track = floor.Music;
        bool goesOn = playing && track == decks[current].Track && reason != FloorStartReason.RunStart;
        playing = track != null && track.loop != null;
        if (goesOn || !playing) return;
        current = (current + 1) % decks.Length;
        decks[current].Start(track, wait);
    }

    void OnDescending(int _) => PlayShort(settings.stairsMusic);

    void OnDowned(int _)
    {
        playing = false;
        PlayShort(settings.deathMusic);
    }

    void OnWon(int _)
    {
        playing = false;
        PlayShort(settings.winMusic);
    }

    void PlayShort(AudioClip clip)
    {
        shortPieces.Stop();
        shortPieces.clip = clip;
        shortPieces.volume = settings.musicVolume;
        if (clip != null) shortPieces.Play();
    }

    /// <summary>Walking or moving the mouse. A shaking hand does not count (<see cref="MouseMoveEffector"/> ignores it).</summary>
    static bool PlayerMoves()
    {
        var player = PlayerMovement.Instance;
        if (player == null || player.IsMoving) return true;
        return player.TryGetComponent<MouseMoveEffector>(out var mouse) && mouse.isActiveAndEnabled && mouse.Influence > 0f;
    }

    void UpdateFrozen(float dt)
    {
        secondsStill = PlayerMoves() ? 0f : secondsStill + dt;
        bool freeze = secondsStill > settings.frozenAfterSeconds;
        Frozen = Mathf.MoveTowards(Frozen, freeze ? 1f : 0f, dt / (freeze ? settings.frozenFadeInSeconds : settings.frozenFadeSeconds));
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float fade = dt / settings.musicFadeSeconds;
        UpdateFrozen(dt);
        bool onStairs = shortPieces.isPlaying && shortPieces.clip == settings.stairsMusic;
        underStairs = Mathf.MoveTowards(underStairs, onStairs ? settings.musicUnderStairs : 1f, fade);
        for (int i = 0; i < decks.Length; i++)
            decks[i].Advance(playing && i == current ? 1f : 0f, fade, Frozen, settings.musicVolume * underStairs);
    }
}
