using UnityEngine;

/// <summary>
/// A short burst of time that fades out (e.g. firing a shot makes the world lurch forward).
/// Call <see cref="Pulse()"/>. A new pulse only replaces the current one if it is stronger right now,
/// in keeping with "strongest wins".
/// </summary>
public class TimePulseEffector : TimeEffector
{
    [SerializeField, Range(0f, 1f)] float defaultStrength = 0.6f;
    [Tooltip("Real seconds the pulse takes to fade out.")]
    [SerializeField, Min(0.01f)] float defaultDuration = 0.5f;
    [Tooltip("Fade shape over the pulse (x: 0..1 of duration, y: 1 = full strength).")]
    [SerializeField] AnimationCurve falloff = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
    [SerializeField] string label = "Pulse";

    float strength;
    float duration = 1f;
    float startTime = float.NegativeInfinity;

    public override string Label => label;

    public void Pulse() => Pulse(defaultStrength, defaultDuration);

    public void Pulse(float pulseStrength, float pulseDuration)
    {
        if (pulseStrength < Current) return;
        strength = Mathf.Clamp01(pulseStrength);
        duration = Mathf.Max(0.01f, pulseDuration);
        startTime = Time.unscaledTime;
    }

    float Current
    {
        get
        {
            return At(Time.unscaledTime - startTime, strength, duration, falloff);
        }
    }

    public AnimationCurve Falloff => falloff;

    /// <summary>Push of a pulse <paramref name="age"/> real seconds after it started (also used by the weapon preview).</summary>
    public static float At(float age, float strength, float duration, AnimationCurve falloff)
    {
        float t = age / duration;
        return t >= 0f && t < 1f ? strength * falloff.Evaluate(t) : 0f;
    }

    protected override float RawInfluence => Current;
}
