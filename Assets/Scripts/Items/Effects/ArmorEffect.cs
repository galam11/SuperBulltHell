using System;
using UnityEngine;

/// <summary>Armor plates: each takes one hit instead of HP. The most a player can wear is in <see cref="PlayerSettings"/>.</summary>
[Serializable]
public class ArmorEffect : ItemEffect
{
    [Min(1)] public int plates = 1;

    public override bool Lasts => false;
    public override string Describe() => $"Armor +{plates}";
    public override bool IsUseful(PlayerItems player) => player.Health.Armor < player.Health.MaxArmor;
    public override void Apply(PlayerItems player) => player.Health.AddArmor(plates);
}
