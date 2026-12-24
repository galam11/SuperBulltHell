using System;

/// <summary>Puts a full weapon in the player's hand. The one in hand is lost.</summary>
[Serializable]
public class GiveWeaponEffect : ItemEffect
{
    public WeaponDefinition weapon;

    public override bool Lasts => false;
    public override string Describe() => $"Gives {(weapon != null ? weapon.name : "(no weapon)")}";
    public override bool IsUseful(PlayerItems player) => weapon != null;
    public override void Apply(PlayerItems player) => player.Shooter.Equip(weapon, weapon.ammo);
}
