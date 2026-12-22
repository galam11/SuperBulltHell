using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// "Only next to these": where a <see cref="SpawnGroup"/>'s things may appear, and how often that is ignored. Ignoring it more on
/// deeper floors makes them look as if the horde already went through.
/// </summary>
[Serializable]
public class NearRule
{
    [Tooltip("Things appear only next to one of these (floor prefabs, or items placed before this group). Empty = anywhere. " +
             "A prefab stands for its versions in every look.")]
    public List<GameObject> objects = new();
    [Tooltip("How close, in cells. 1 = right beside it.")]
    [Min(1)] public int distance = 1;
    [Tooltip("Turn the bottom of its picture toward the object (a chair faces the desk). Random Turn is added to that.")]
    public bool faceIt = true;
    [Tooltip("Chance in percent, per thing, to ignore this rule on the first floor.")]
    [Range(0f, 100f)] public float scatteredFirstFloor;
    [Tooltip("The same on the last floor. In between it changes evenly.")]
    [Range(0f, 100f)] public float scatteredLastFloor;

    public bool IsUsed => objects.Exists(o => o != null);

    /// <summary>Chance to ignore the rule; <paramref name="depth"/> is 0 on the first floor and 1 on the last.</summary>
    public float ScatteredPercent(float depth) => Mathf.Lerp(scatteredFirstFloor, scatteredLastFloor, depth);
}
