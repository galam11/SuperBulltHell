using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A weapon lying in the world with its remaining ammo. There is one prefab per weapon, so an <see cref="ObjectSpawn"/> can hold it like
/// any other item; its <see cref="LooseItem"/> makes it ride a desk and slide. <see cref="WeaponPicker"/> takes it.
/// </summary>
public class WeaponPickup : MonoBehaviour
{
    public static readonly List<WeaponPickup> All = new();

    [Tooltip("The weapon lying here. It appears with full ammo.")]
    [SerializeField] WeaponDefinition weapon;
    [SerializeField] SpriteRenderer art;
    [Tooltip("Shown while the player is close enough to pick it up.")]
    [SerializeField] GameObject highlight;

    public WeaponDefinition Weapon => weapon;
    public int Ammo { get; private set; }

    void Awake()
    {
        if (weapon != null) Set(weapon, weapon.ammo);
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public void Set(WeaponDefinition newWeapon, int ammo)
    {
        weapon = newWeapon;
        Ammo = ammo;
        WeaponView.Apply(art, weapon);
        SetHighlighted(false);
    }

    public void SetHighlighted(bool on)
    {
        if (highlight != null && highlight.activeSelf != on) highlight.SetActive(on);
    }

    // Reset statics when domain reload is disabled (Enter Play Mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();
}
