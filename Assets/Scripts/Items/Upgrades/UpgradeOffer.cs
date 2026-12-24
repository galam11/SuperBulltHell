using System.Collections.Generic;
using UnityEngine;

/// <summary>On safe floors, lays out a few upgrades in the middle of the room. The player takes one and the others disappear.</summary>
public class UpgradeOffer : MonoBehaviour
{
    [SerializeField] RunManager run;
    [SerializeField] PlayerItems items;
    [SerializeField] UpgradePool pool;
    [Tooltip("An ItemPickup that stays in place (no LooseItem).")]
    [SerializeField] ItemPickup choicePrefab;
    [Tooltip("Cells between two choices.")]
    [SerializeField, Min(1)] int spacing = 3;

    readonly List<ItemPickup> choices = new();

    /// <summary>What can be chosen now. Empty after choosing and on normal floors.</summary>
    public IReadOnlyList<ItemPickup> Choices => choices;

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
        Clear();
        if (!floor.IsSafe || pool == null) return;
        // A locked floor keeps its seed, but should not offer the same upgrades in every run.
        int seed = floor.IsLocked ? Random.Range(0, int.MaxValue) : floor.Seed;
        var drawn = pool.Draw(new System.Random(seed), items.CanTake);
        var grid = floor.Grid;
        for (int i = 0; i < drawn.Count; i++)
        {
            int y = Mathf.RoundToInt(grid.Height / 2 + ((drawn.Count - 1) / 2f - i) * spacing);
            var choice = Instantiate(choicePrefab, FloorGrid.Center(NearestFree(grid, new Vector2Int(grid.Width / 2, y))), Quaternion.identity, transform);
            choice.Show(drawn[i]);
            choice.Taken += OnTaken;
            choices.Add(choice);
        }
    }

    void OnTaken(ItemPickup taken)
    {
        choices.Remove(taken); // it takes care of itself: gone, or now holds what was in the pocket
        taken.Taken -= OnTaken;
        Clear();
    }

    void Clear()
    {
        foreach (var choice in choices)
            if (choice != null) Destroy(choice.gameObject);
        choices.Clear();
    }

    /// <summary>The closest open cell without another choice, for safe floors with rooms in the middle.</summary>
    Vector2Int NearestFree(FloorGrid grid, Vector2Int wanted)
    {
        var best = wanted;
        int bestDistance = int.MaxValue;
        for (int y = 1; y < grid.Height - 1; y++)
            for (int x = 1; x < grid.Width - 1; x++)
            {
                var cell = new Vector2Int(x, y);
                int distance = (cell - wanted).sqrMagnitude;
                if (distance >= bestDistance || grid.Get(cell) != CellType.Floor || grid.DeskCells.Contains(cell)) continue;
                if (choices.Exists(c => FloorGrid.CellOf(c.transform.position) == cell)) continue;
                best = cell;
                bestDistance = distance;
            }
        return best;
    }
}
