using System;
using UnityEngine;

/// <summary>Another item works too: for items that are better together.</summary>
[Serializable]
public class HasItemCondition : ItemCondition
{
    public ItemDefinition item;
    [Min(1)] public int copies = 1;

    public override bool IsTrue(PlayerItems player) => item != null && player.Copies(item) >= copies;
    public override string Describe() => $"you have {(copies > 1 ? copies + " " : "")}{(item != null ? item.name : "(no item)")}";
}
