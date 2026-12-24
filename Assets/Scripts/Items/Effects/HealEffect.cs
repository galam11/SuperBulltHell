using System;
using UnityEngine;

/// <summary>Gives back lost HP, once.</summary>
[Serializable]
public class HealEffect : ItemEffect
{
    [Min(1)] public int hp = 1;

    public override bool Lasts => false;
    public override string Describe() => $"HP +{hp}";
    public override bool IsUseful(PlayerItems player) => player.Health.Hp < player.Health.MaxHp;
    public override void Apply(PlayerItems player) => player.Health.Heal(hp);
}
