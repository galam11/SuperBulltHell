using UnityEngine;
using UnityEngine.Serialization;

/// <summary>On safe floors, places the survivor prefab as a group waiting next to the stairwell.</summary>
public class SurvivorGroup : MonoBehaviour
{
    [Tooltip("Survivors are placed after the floor starts, once its decals were cleared.")]
    [SerializeField] RunManager run;
    [FormerlySerializedAs("count")]
    [SerializeField, Min(1)] int survivorCount = 5;

    void OnEnable()
    {
        if (run != null) run.FloorStarted += OnFloorStarted;
    }

    void OnDisable()
    {
        if (run != null) run.FloorStarted -= OnFloorStarted;
    }

    void OnFloorStarted(GeneratedFloor floor, FloorStartReason _)
    {
        var decals = DecalLayer.Instance;
        if (!floor.IsSafe || decals == null) return;

        // The pad next to the stairwell is always clear of obstacles. Decals are cleared each floor.
        var grid = floor.Grid;
        Vector2 exit = FloorGrid.Center(grid.Exit);
        for (int i = 0; i < survivorCount; i++)
        {
            float y = Mathf.Clamp(exit.y + (i - survivorCount / 2) * 0.8f, 1.6f, grid.Height - 1.6f);
            float x = exit.x - 1.6f - (i % 2) * 0.6f;
            decals.Add(decals.Get(p => p.survivor), new Vector2(x, y));
        }
    }
}
