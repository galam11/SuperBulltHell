using UnityEngine;

/// <summary>A weapon lying in the world with its remaining ammo. Taking it leaves the old weapon in its place.</summary>
public class WeaponPickup : Pickup
{
    [Tooltip("The weapon lying here. It appears with full ammo.")]
    [SerializeField] WeaponDefinition weapon;

    public WeaponDefinition Weapon => weapon;
    public int Ammo { get; private set; }

    public override bool HasContent => weapon != null;
    public override string Title => $"{weapon.name} ({Ammo})";

    void Awake()
    {
        if (weapon != null) Set(weapon, weapon.ammo);
    }

    public void Set(WeaponDefinition newWeapon, int ammo)
    {
        weapon = newWeapon;
        Ammo = ammo;
        WeaponView.Apply(art, weapon);
        SetHighlighted(false);
    }

    public override void GiveTo(PickupCollector player)
    {
        var shooter = player.Shooter;
        var (oldWeapon, oldAmmo) = (shooter.Weapon, shooter.Ammo);
        shooter.Equip(weapon, Ammo);
        if (oldWeapon != null) Set(oldWeapon, oldAmmo);
        else Destroy(gameObject);
    }
}
