using System.Collections.Generic;
using UnityEngine;

/// <summary>Something besides zombies and desks that stops the player's bullets and feels them (a boss).</summary>
public abstract class ShotTarget : MonoBehaviour
{
    static readonly List<ShotTarget> All = new();

    [Tooltip("In cells. Bullets stop here.")]
    [SerializeField, Min(0.1f)] float radius = 0.9f;

    public float Radius => radius;

    public abstract void TakeShot(Vector2 velocity);

    protected virtual void OnEnable() => All.Add(this);
    protected virtual void OnDisable() => All.Remove(this);

    public static ShotTarget FindOverlap(Vector2 point, float otherRadius)
    {
        foreach (var target in All)
        {
            float reach = target.radius + otherRadius;
            if (((Vector2)target.transform.position - point).sqrMagnitude <= reach * reach) return target;
        }
        return null;
    }

    // Reset statics when domain reload is disabled (Enter Play Mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();
}
