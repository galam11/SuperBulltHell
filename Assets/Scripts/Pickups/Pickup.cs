using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Something lying in the world that the player takes with the pick-up key (<see cref="PickupCollector"/>). There is one prefab per
/// weapon or item, so an <see cref="ObjectSpawn"/> can hold it; its <see cref="LooseItem"/> makes it ride a desk and slide.
/// </summary>
public abstract class Pickup : MonoBehaviour
{
    public static readonly List<Pickup> All = new();

    [SerializeField] protected SpriteRenderer art;
    [Tooltip("Shown while the player is close enough to pick it up.")]
    [SerializeField] GameObject highlight;

    /// <summary>False when its asset was deleted.</summary>
    public abstract bool HasContent { get; }
    /// <summary>Name shown above it.</summary>
    public abstract string Title { get; }
    /// <summary>Smaller line under the name, may be empty.</summary>
    public virtual string Details => "";

    /// <summary>False when taking it would change nothing.</summary>
    public virtual bool CanBeTakenBy(PickupCollector player) => true;

    /// <summary>Give it to the player. What the player had to put down for it stays here, else this disappears.</summary>
    public abstract void GiveTo(PickupCollector player);

    protected virtual void OnEnable() => All.Add(this);
    protected virtual void OnDisable() => All.Remove(this);

    public void SetHighlighted(bool on)
    {
        if (highlight != null && highlight.activeSelf != on) highlight.SetActive(on);
    }

    // Reset statics when domain reload is disabled (Enter Play Mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();
}
