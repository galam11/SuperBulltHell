using System;
using UnityEngine;

/// <summary>A spawn point on a fixed floor and the horde pattern it fires.</summary>
[Serializable]
public class SpawnSpec
{
    public SpawnKind kind = SpawnKind.Door;
    [Tooltip("First cell: the wall cell for wall spawns, the floor cell for vents.")]
    public Vector2Int cell;
    [Min(1)] public int width = 1;
    public WallSide side = WallSide.Top;
    [Tooltip("Horde pattern that comes out here. Empty = this spawn stays idle.")]
    public PatternDefinition hordePattern;
    [Tooltip("Index of the second spawn for two-point patterns (Crossfire). -1 = none.")]
    public int partnerIndex = -1;
    [Tooltip("Game seconds before the first zombie. Negative = random (HordeSettings.startDelay).")]
    public float startDelay = -1f;
}
