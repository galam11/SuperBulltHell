using System;
using UnityEngine;

/// <summary>Bullets for the weapon in hand, up to a full one.</summary>
[Serializable]
public class AmmoEffect : ItemEffect
{
    [Min(1)] public int bullets = 1;

    public override bool Lasts => false;
    public override string Describe() => $"Bullets +{bullets}";
    public override bool IsUseful(PlayerItems player) => player.Shooter.Weapon != null && player.Shooter.Ammo < player.Shooter.Weapon.ammo;
    public override void Apply(PlayerItems player) => player.Shooter.AddAmmo(bullets);
}
