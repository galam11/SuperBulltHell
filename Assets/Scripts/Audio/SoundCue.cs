using System;
using UnityEngine;

/// <summary>One sound of the game as data: its recordings (a random one plays each time), volume and pitch.</summary>
[Serializable]
public class SoundCue
{
    [Tooltip("One of these plays each time, never the same one twice in a row.")]
    public AudioClip[] clips = Array.Empty<AudioClip>();
    [Range(0f, 1f)] public float volume = 1f;
    [Tooltip("Random pitch between these two (1 = as recorded).")]
    public Vector2 pitch = Vector2.one;
    [Tooltip("Real seconds before it may play again, so many at once do not pile up.")]
    [Min(0f)] public float minSecondsBetween = 0.05f;
}
