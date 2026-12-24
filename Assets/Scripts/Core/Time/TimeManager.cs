using UnityEngine;

/// <summary>
/// Owns Time.timeScale. Every frame it asks all <see cref="TimeEffector"/>s for their influence,
/// takes the strongest one, and blends time between <c>slowTimeScale</c> (nothing pushing)
/// and <c>fullTimeScale</c> (full push). Anything on Time.deltaTime (zombies, emitters) slows with it.
/// Also scales the physics step so slowed physics stays smooth.
/// </summary>
[DefaultExecutionOrder(100)] // after effectors have measured this frame
public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance { get; private set; }

    [Header("Time Scale")]
    [Tooltip("Time scale when no effector pushes (the near-freeze).")]
    [SerializeField, Range(0.01f, 1f)] float slowTimeScale = 0.1f;
    [Tooltip("Time scale at full push.")]
    [SerializeField, Range(0.01f, 2f)] float fullTimeScale = 1f;
    [Tooltip("How fast time scale follows the target. Higher = snappier.")]
    [SerializeField, Min(0f)] float blendSpeed = 12f;

    [Header("Physics")]
    [Tooltip("Shrink the physics step with time scale so slowed physics stays smooth.")]
    [SerializeField] bool scalePhysicsStep = true;

    float baseFixedDeltaTime;

    /// <summary>Strongest influence this frame, 0..1.</summary>
    public float Influence { get; private set; }
    /// <summary>The effector that won this frame (null if none pushes).</summary>
    public TimeEffector Strongest { get; private set; }

    public float SlowTimeScale => slowTimeScale;
    public float FullTimeScale => fullTimeScale;
    /// <summary>Multiplies the time scale while nothing pushes (an item can freeze the world more).</summary>
    public float StillFactor { get; set; } = 1f;
    /// <summary>Multiplies the time scale at full push (an item can slow the world while the player runs).</summary>
    public float MovingFactor { get; set; } = 1f;
    public float BlendSpeed => blendSpeed;

    void Awake()
    {
        Instance = this;
        baseFixedDeltaTime = Time.fixedDeltaTime;
    }

    void OnDisable()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = baseFixedDeltaTime;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        // timeScale 0 = paused by something else (pause menu); leave it alone.
        if (Time.timeScale <= 0f) return;

        // Strongest wins: effects never add up past full speed.
        float strongest = 0f;
        TimeEffector winner = null;
        var effectors = TimeEffector.Active;
        for (int i = 0; i < effectors.Count; i++)
        {
            float influence = effectors[i].Influence;
            if (influence > strongest)
            {
                strongest = influence;
                winner = effectors[i];
            }
        }
        Influence = strongest;
        Strongest = winner;

        float moving = fullTimeScale * MovingFactor;
        float still = Mathf.Min(slowTimeScale * StillFactor, moving); // moving is never slower than standing still
        float target = Mathf.Lerp(still, moving, strongest);
        float scale = Blend(Time.timeScale, target, blendSpeed, Time.unscaledDeltaTime);

        Time.timeScale = Mathf.Max(0.01f, scale);
        if (scalePhysicsStep) Time.fixedDeltaTime = baseFixedDeltaTime * Time.timeScale;
    }

    /// <summary>One step of the time scale following its target (also used by the weapon preview).</summary>
    public static float Blend(float current, float target, float blendSpeed, float realSeconds) =>
        blendSpeed > 0f ? Mathf.Lerp(current, target, 1f - Mathf.Exp(-blendSpeed * realSeconds)) : target;
}
