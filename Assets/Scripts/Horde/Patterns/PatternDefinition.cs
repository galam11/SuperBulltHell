using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One horde pattern as data: how it moves (layers of steps played by <see cref="PatternPlayer"/>) and how the
/// knapsack director sees it (an item with a weight, a value and a second weight limited per zone).
/// It is in the game once <see cref="DirectorSettings.patterns"/> lists it. Its Inspector plays it live.
/// </summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Horde Pattern", fileName = "HordePattern")]
public class PatternDefinition : ScriptableObject
{
    [Tooltip("How much of the floor's budget it takes.")]
    [Min(0)] public int cost = 3;
    [Tooltip("How much the director likes it: higher = picked more often.")]
    [Min(0f)] public float interest = 3f;
    [Tooltip("How much it crowds its zone (limited by DirectorSettings.zoneDensityCap).")]
    [Min(0)] public int density = 2;
    [Tooltip("Where it comes out: a wall spawn, a vent, either one, or a top + bottom pair.")]
    public PatternPlacement placement = PatternPlacement.Wall;

    [Tooltip("Layers play at the same time (e.g. two spirals turning opposite ways).")]
    public List<PatternLayer> layers = new() { new PatternLayer() };

    void OnValidate()
    {
        // List elements added in the Inspector can start zeroed; speed 0 marks one that never got its defaults.
        foreach (var layer in layers)
        {
            if (layer?.steps == null) continue;
            for (int i = 0; i < layer.steps.Count; i++)
            {
                var step = layer.steps[i];
                if (step == null || step.speed <= 0f) layer.steps[i] = step = new PatternStep();
                step.repeats.x = Mathf.Max(1, step.repeats.x);
                step.repeats.y = Mathf.Max(step.repeats.x, step.repeats.y);
            }
        }
    }
}
