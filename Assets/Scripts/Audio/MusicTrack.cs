using UnityEngine;

/// <summary>One looping piece of music and its frozen-time twin. Both have the same length, so they can play together and fade into each other.</summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Music Track", fileName = "New Music Track")]
public class MusicTrack : ScriptableObject
{
    [Tooltip("Heard while the player moves.")]
    public AudioClip loop;
    [Tooltip("Heard once the player has stood still for a while. Same length as the loop. Empty = the loop plays all the time.")]
    public AudioClip frozenLoop;
    [Range(0f, 1f)] public float volume = 1f;
}
