using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>A looping list of steps. All layers of a <see cref="PatternDefinition"/> play at the same time.</summary>
[Serializable]
public class PatternLayer
{
    [Tooltip("Game seconds this layer waits before its first volley.")]
    [Min(0f)] public float startDelay;
    [Tooltip("Start at a random direction, so two spirals never look the same.")]
    public bool randomStartAngle;
    [Tooltip("Played top to bottom, then again from the top.")]
    public List<PatternStep> steps = new() { new PatternStep() };
}
