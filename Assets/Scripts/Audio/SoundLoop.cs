using UnityEngine;

/// <summary>A sound that never ends and only gets louder and quieter (heartbeat, horde, frozen air). Silent = stopped.</summary>
[RequireComponent(typeof(AudioSource))]
public class SoundLoop : MonoBehaviour
{
    [Tooltip("Real seconds from silent to full volume.")]
    [SerializeField, Min(0.01f)] float fadeSeconds = 0.4f;

    AudioSource source;

    /// <summary>The volume it fades to.</summary>
    public float TargetVolume { get; set; }

    void Awake() => source = GetComponent<AudioSource>();

    public void Use(AudioClip clip)
    {
        source.clip = clip;
        source.volume = 0f;
    }

    void Update()
    {
        source.volume = Mathf.MoveTowards(source.volume, TargetVolume, Time.unscaledDeltaTime / fadeSeconds);
        bool audible = source.volume > 0f && source.clip != null;
        if (audible && !source.isPlaying) source.Play();
        else if (!audible && source.isPlaying) source.Stop();
    }
}
