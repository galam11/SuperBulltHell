using System;
using UnityEngine;

/// <summary>
/// How a <see cref="SpawnGroup"/> puts things on the floor beside its object (a chair beside its desk), and how often they end up
/// somewhere else. More of that on deeper floors makes them look as if the horde already went through.
/// </summary>
[Serializable]
public class BesideRule
{
    [Tooltip("How far away, in cells. 1 = right beside the object.")]
    [Min(1)] public int distance = 1;
    [Tooltip("Turn the bottom of its picture toward the object (a chair faces the desk). Random Turn is added to that.")]
    public bool faceIt = true;
    [Tooltip("Chance in percent, per thing, to land anywhere on the floor instead. On the first floor.")]
    [Range(0f, 100f)] public float scatteredFirstFloor;
    [Tooltip("The same on the last floor. In between it changes evenly.")]
    [Range(0f, 100f)] public float scatteredLastFloor;

    /// <summary><paramref name="depth"/> is 0 on the first floor and 1 on the last.</summary>
    public float ScatteredPercent(float depth) => Mathf.Lerp(scatteredFirstFloor, scatteredLastFloor, depth);
}
