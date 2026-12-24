using System;
using UnityEngine;

/// <summary>Gives another item, as if it was picked up. A pocket item only comes when the pocket is empty.</summary>
[Serializable]
public class GiveItemEffect : ItemEffect
{
    public ItemDefinition item;

    public override bool Lasts => false;
    public override string Describe() => $"Gives {(item != null ? item.name : "(no item)")}";

    public override bool IsUseful(PlayerItems player) =>
        item != null && player.CanTake(item) && (item.use != ItemUse.WithKey || player.Pocket == null);

    public override void Apply(PlayerItems player) => player.Take(item);
}
