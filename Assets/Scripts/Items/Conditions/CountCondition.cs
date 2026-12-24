using System;
using UnityEngine;

public enum CountCompare
{
    [InspectorName("At least")] AtLeast = 0,
    [InspectorName("At most")] AtMost = 1,
}

/// <summary>Compares a number of the player: standing still for at least 1 second, at most 1 HP, no hits this floor.</summary>
[Serializable]
public class CountCondition : ItemCondition
{
    public PlayerCount what = PlayerCount.SecondsStill;
    public CountCompare compare;
    public float amount = 1f;

    public override bool IsTrue(PlayerItems player)
    {
        float count = player.Monitor.Count(what);
        return compare == CountCompare.AtLeast ? count >= amount : count <= amount;
    }

    public override string Describe() => $"{ItemWords.Of(compare)} {amount:0.##} {ItemWords.Of(what)}";
}
