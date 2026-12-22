using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A weapon lying in the world with its remaining ammo. It moves with the object it lies on, and drops to the floor
/// when that object breaks. <see cref="WeaponPicker"/> takes it.
/// </summary>
public class WeaponPickup : MonoBehaviour
{
    public static readonly List<WeaponPickup> All = new();

    [SerializeField] SpriteRenderer art;
    [Tooltip("Shown while the player is close enough to pick it up.")]
    [SerializeField] GameObject highlight;

    Transform support;

    public WeaponDefinition Weapon { get; private set; }
    public int Ammo { get; private set; }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public void Set(WeaponDefinition weapon, int ammo)
    {
        Weapon = weapon;
        Ammo = ammo;
        WeaponView.Apply(art, weapon);
        SetHighlighted(false);
    }

    /// <summary>Lie on an object, drawn above it.</summary>
    public void PlaceOn(Transform supportingObject)
    {
        support = supportingObject;
        foreach (var part in support.GetComponentsInChildren<SpriteRenderer>())
            if (part.sortingOrder + 2 > art.sortingOrder) SetSortingOrder(part.sortingOrder + 2);
    }

    void SetSortingOrder(int order)
    {
        art.sortingOrder = order;
        if (highlight != null && highlight.TryGetComponent<SpriteRenderer>(out var glow)) glow.sortingOrder = order - 1;
    }

    public void SetHighlighted(bool on)
    {
        if (highlight != null && highlight.activeSelf != on) highlight.SetActive(on);
    }

    void LateUpdate()
    {
        if (support != null) transform.position = support.position;
    }

    // Reset statics when domain reload is disabled (Enter Play Mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();
}
