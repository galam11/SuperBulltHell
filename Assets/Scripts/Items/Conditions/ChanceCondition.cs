using System;
using UnityEngine;

/// <summary>Rolls the dice every time the rule's event happens. Not for rules that work all the time.</summary>
[Serializable]
public class ChanceCondition : ItemCondition
{
    [Range(0f, 100f)] public float percent = 25f;

    public override bool IsTrue(PlayerItems player) => UnityEngine.Random.value * 100f < percent;
    public override string Describe() => $"{percent:0.#}% chance";
}
