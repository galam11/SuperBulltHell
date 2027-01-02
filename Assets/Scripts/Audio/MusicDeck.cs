using System;
using UnityEngine;

/// <summary>Plays one <see cref="MusicTrack"/>: the loop and its frozen twin run in step, and only their volumes change.</summary>
[Serializable]
public class MusicDeck
{
    /// <summary>Gives both sources time to get ready, so they start on the same sample.</summary>
    const double StartDelay = 0.1;

    [SerializeField] AudioSource loop;
    [SerializeField] AudioSource frozenLoop;

    float level;

    public MusicTrack Track { get; private set; }

    /// <summary>Start a track from its beginning, silent until <see cref="Advance"/> raises it.</summary>
    public void Start(MusicTrack track, double secondsFromNow)
    {
        Stop();
        Track = track;
        double when = AudioSettings.dspTime + StartDelay + secondsFromNow;
        Schedule(loop, track.loop, when);
        Schedule(frozenLoop, track.frozenLoop, when);
    }

    /// <param name="target">Level to fade to, 0..1. A deck that reaches 0 stops.</param>
    /// <param name="frozen">0 = only the loop, 1 = only its frozen twin.</param>
    public void Advance(float target, float step, float frozen, float volume)
    {
        if (Track == null) return;
        level = Mathf.MoveTowards(level, target, step);
        if (level <= 0f && target <= 0f)
        {
            Stop();
            return;
        }
        if (Track.frozenLoop == null) frozen = 0f;
        float loudness = level * volume * Track.volume;
        // Equal power, so the music does not dip half way.
        loop.volume = loudness * Mathf.Cos(frozen * Mathf.PI * 0.5f);
        frozenLoop.volume = loudness * Mathf.Sin(frozen * Mathf.PI * 0.5f);
    }

    void Stop()
    {
        loop.Stop();
        frozenLoop.Stop();
        Track = null;
        level = 0f;
    }

    static void Schedule(AudioSource source, AudioClip clip, double when)
    {
        source.clip = clip;
        source.volume = 0f;
        if (clip != null) source.PlayScheduled(when);
    }
}
