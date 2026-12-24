using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>What a boss does from a certain HP down to the next phase.</summary>
[Serializable]
public class BossPhase
{
    [Tooltip("Starts when the boss has this much of its HP or less. 100 = from the beginning.")]
    [Range(0f, 100f)] public float fromHpPercent = 100f;
    [Tooltip("Horde patterns that come out of the boss, all together.")]
    public List<PatternDefinition> patterns = new();
    [Tooltip("1 = the pattern's own pace, 2 = twice as fast.")]
    [Min(0.1f)] public float pace = 1f;
    [Tooltip("Said when the phase starts. Empty = nothing.")]
    public string line = "";
}
