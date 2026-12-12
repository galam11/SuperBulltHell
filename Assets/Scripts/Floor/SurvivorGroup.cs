using UnityEngine;

/// <summary>On safe floors, shows a barricaded group of survivors waiting next to the stairwell.</summary>
public class SurvivorGroup : MonoBehaviour
{
    [Tooltip("Survivors are placed after the floor starts, once its decals were cleared.")]
    [SerializeField] RunManager run;
    [SerializeField] HordeSettings horde;
    [SerializeField, Min(1)] int count = 5;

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
        for (int i = 0; i < count; i++)
        {
            float y = Mathf.Clamp(exit.y + (i - count / 2) * 0.8f, 1.6f, grid.Height - 1.6f);
            float x = exit.x - 1.6f - (i % 2) * 0.6f;
            decals.Add(new Vector2(x, y), decals.Art.capsule, horde.bodySize, decals.Art.survivor, SortingOrders.Zombie);
        }
    }
}
