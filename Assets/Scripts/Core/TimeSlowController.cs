using UnityEngine;

/// <summary>
/// Drives Time.timeScale from an <see cref="ISpeedSource"/> (the player by default).
/// Default: world slows when the player stands still and runs at full speed when moving.
/// Anything using Time.deltaTime / physics (bullets, enemies) is slowed automatically.
/// </summary>
[DefaultExecutionOrder(100)] // run after the player has measured its speed this frame
public class TimeSlowController : MonoBehaviour
{
    [Tooltip("Component implementing ISpeedSource. Empty = PlayerMovement.Instance.")]
    [SerializeField] MonoBehaviour speedSource;

    [Header("Time Scale")]
    [SerializeField, Range(0.01f, 1f)] float slowTimeScale = 0.1f;
    [SerializeField, Range(0.01f, 2f)] float fullTimeScale = 1f;
    [Tooltip("On: still = slow, moving = full. Off: moving = slow, still = full.")]
    [SerializeField] bool slowWhenStill = true;
    [Tooltip("Maps normalized speed (x) to slow..full blend (y).")]
    [SerializeField] AnimationCurve response = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Tooltip("How fast time scale follows the target. Higher = snappier.")]
    [SerializeField, Min(0f)] float blendSpeed = 12f;

    [Header("Physics")]
    [Tooltip("Shrink the physics step with time scale so slowed physics stays smooth.")]
    [SerializeField] bool scalePhysicsStep = true;

    ISpeedSource source;
    float baseFixedDeltaTime;

    /// <summary>Current world time scale (same as Time.timeScale).</summary>
    public float CurrentTimeScale => Time.timeScale;

    /// <summary>0 = fully slowed, 1 = full speed.</summary>
    public float TimeFactor => Mathf.InverseLerp(slowTimeScale, fullTimeScale, Time.timeScale);

    void OnValidate()
    {
        if (speedSource != null && speedSource is not ISpeedSource)
        {
            Debug.LogWarning($"{speedSource.GetType().Name} does not implement ISpeedSource.", this);
            speedSource = null;
        }
    }

    void Awake()
    {
        baseFixedDeltaTime = Time.fixedDeltaTime;
    }

    void OnDisable()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = baseFixedDeltaTime;
    }

    void Update()
    {
        // timeScale 0 = paused by something else (pause menu); leave it alone.
        if (Time.timeScale <= 0f) return;

        source ??= speedSource as ISpeedSource ?? PlayerMovement.Instance;
        if (source == null) return;

        float t = source.NormalizedSpeed;
        if (!slowWhenStill) t = 1f - t;
        float target = Mathf.LerpUnclamped(slowTimeScale, fullTimeScale, response.Evaluate(t));

        float scale = blendSpeed > 0f
            ? Mathf.Lerp(Time.timeScale, target, 1f - Mathf.Exp(-blendSpeed * Time.unscaledDeltaTime))
            : target;

        Time.timeScale = Mathf.Max(0.01f, scale);
        if (scalePhysicsStep) Time.fixedDeltaTime = baseFixedDeltaTime * Time.timeScale;
    }
}
