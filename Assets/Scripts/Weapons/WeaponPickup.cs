using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A weapon lying in the world with its remaining ammo. On a desk it moves with the desk, and drops to the floor
/// when the desk breaks. <see cref="WeaponPicker"/> takes it.
/// </summary>
public class WeaponPickup : MonoBehaviour
{
    public static readonly List<WeaponPickup> All = new();

    [SerializeField] SpriteRenderer art;
    [Tooltip("Shown while the player is close enough to pick it up.")]
    [SerializeField] GameObject highlight;

    Desk desk;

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

    public void PlaceOn(Desk supportingDesk) => desk = supportingDesk;

    public void SetHighlighted(bool on)
    {
        if (highlight != null && highlight.activeSelf != on) highlight.SetActive(on);
    }

    void LateUpdate()
    {
        if (desk != null) transform.position = desk.transform.position;
    }

    // Reset statics when domain reload is disabled (Enter Play Mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();
}
