using System.Collections.Generic;
using UnityEngine;

/// <summary>Plays <see cref="SoundCue"/>s on a fixed set of voices. Sounds with a place are quieter and to the side the farther they are from the player.</summary>
public class SoundPlayer : MonoBehaviour
{
    const float LoudestPan = 0.8f;

    struct LastPlay { public float Time; public int Clip; }

    [SerializeField] SoundSettings settings;
    [Tooltip("Sounds that can play at the same time. When all are busy, the next one in line is cut.")]
    [SerializeField] AudioSource[] voices;

    readonly Dictionary<SoundCue, LastPlay> lastPlays = new();
    int nextVoice;

    /// <summary>Play it as if it came from the player.</summary>
    public void Play(SoundCue cue) => Play(cue, 1f, 0f);

    /// <summary>Play it from a place in the world.</summary>
    public void Play(SoundCue cue, Vector2 place)
    {
        float loudness = LoudnessAt(place, out float pan);
        if (loudness > 0f) Play(cue, loudness, pan);
    }

    /// <summary>1 next to the player, 0 from the hearing distance on.</summary>
    public float LoudnessAt(Vector2 place, out float pan)
    {
        pan = 0f;
        var player = PlayerMovement.Instance;
        if (player == null) return 1f;
        Vector2 offset = place - (Vector2)player.transform.position;
        pan = Mathf.Clamp(offset.x / settings.hearingDistance, -1f, 1f) * LoudestPan;
        float closeness = Mathf.Clamp01(1f - offset.magnitude / settings.hearingDistance);
        return closeness * closeness;
    }

    void Play(SoundCue cue, float loudness, float pan)
    {
        if (cue == null || cue.clips == null || cue.clips.Length == 0 || voices.Length == 0) return;
        bool playedBefore = lastPlays.TryGetValue(cue, out var last);
        if (playedBefore && Time.unscaledTime - last.Time < cue.minSecondsBetween) return;

        int clip = Random.Range(0, cue.clips.Length);
        if (playedBefore && clip == last.Clip) clip = (clip + 1) % cue.clips.Length;
        lastPlays[cue] = new LastPlay { Time = Time.unscaledTime, Clip = clip };
        if (cue.clips[clip] == null) return;

        var voice = FreeVoice();
        voice.clip = cue.clips[clip];
        voice.volume = cue.volume * loudness * settings.effectsVolume;
        voice.pitch = Random.Range(cue.pitch.x, cue.pitch.y);
        voice.panStereo = pan;
        voice.Play();
    }

    AudioSource FreeVoice()
    {
        for (int i = 0; i < voices.Length; i++)
        {
            var voice = voices[(nextVoice + i) % voices.Length];
            if (voice.isPlaying) continue;
            nextVoice = (nextVoice + i + 1) % voices.Length;
            return voice;
        }
        var oldest = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        return oldest;
    }
}
