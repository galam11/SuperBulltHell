using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base class for anything that pushes the world's time forward (player movement, a gunshot,
/// a zombie getting close...). Each effector reports an <see cref="Influence"/> from 0 (no push)
/// to 1 (full speed). The <see cref="TimeManager"/> takes the STRONGEST effector, so effects never stack
/// beyond full speed.
/// Subclasses only measure; turning influence into Time.timeScale is the TimeManager's job.
/// Influence is read on real time (unscaled), so effectors keep working while the world is slowed.
/// </summary>
public abstract class TimeEffector : MonoBehaviour
{
    /// <summary>All enabled effectors.</summary>
    public static readonly List<TimeEffector> Active = new();

    [Tooltip("Caps how much this effector can push time (1 = can reach full speed).")]
    [SerializeField, Range(0f, 1f)] float weight = 1f;

    /// <summary>Raw push, 0..1. Implemented by each effector.</summary>
    protected abstract float RawInfluence { get; }

    /// <summary>Push after the weight cap, 0..1.</summary>
    public float Influence => Mathf.Clamp01(RawInfluence) * weight;

    /// <summary>Short name for HUD / debug.</summary>
    public virtual string Label => GetType().Name.Replace("Effector", "");

    public float Weight
    {
        get => weight;
        set => weight = Mathf.Clamp01(value);
    }

    protected virtual void OnEnable() => Active.Add(this);
    protected virtual void OnDisable() => Active.Remove(this);

    // Reset statics when domain reload is disabled (Enter Play Mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Active.Clear();
}
