using System;
using UnityEngine;

/// <summary>An item that safe floors can offer, and how often.</summary>
[Serializable]
public class WeightedUpgrade
{
    public ItemDefinition item;
    [Tooltip("How often it is offered, relative to the others. 0 = never.")]
    [Min(0f)] public float weight = 1f;

    public bool IsUsable => item != null && weight > 0f;
}
