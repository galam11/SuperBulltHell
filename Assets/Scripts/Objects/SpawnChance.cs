using System;
using UnityEngine;

/// <summary>A prefab and its chance to be the one that appears.</summary>
[Serializable]
public class SpawnChance
{
    public GameObject prefab;
    [Tooltip("Chance in percent that this prefab appears, on every roll.")]
    [Range(0f, 100f)] public float percent = 10f;
}
