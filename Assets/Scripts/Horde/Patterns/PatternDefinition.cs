using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// How one horde pattern moves, as data: layers of steps played by <see cref="PatternPlayer"/>.
/// The director's side (cost, interest, density, placement) stays in the catalog (<see cref="HordePattern"/>).
/// Its Inspector plays the pattern live.
/// </summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Horde Pattern", fileName = "HordePattern")]
public class PatternDefinition : ScriptableObject
{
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
