using System.Collections.Generic;
using UnityEngine;

/// <summary>Lays out a few upgrades in the middle of the room (<see cref="UpgradesPart"/>). The player takes one and the others disappear.</summary>
public class UpgradeOffer : MonoBehaviour
{
    [SerializeField] PlayerItems items;
    [Tooltip("An ItemPickup that stays in place (no LooseItem).")]
    [SerializeField] ItemPickup choicePrefab;
    [Tooltip("Cells between two choices.")]
    [SerializeField, Min(1)] int spacing = 3;

    readonly List<ItemPickup> choices = new();

    /// <summary>What can be chosen now. Empty after choosing and on normal floors.</summary>
    public IReadOnlyList<ItemPickup> Choices => choices;

    public void Show(GeneratedFloor floor, UpgradePool pool)
    {
        Clear();
        // A hand-made floor keeps its seed, but should not offer the same upgrades in every run.
        int seed = floor.IsHandMade ? Random.Range(0, int.MaxValue) : floor.Seed;
        var drawn = pool.Draw(new System.Random(seed), items.CanTake);
        var grid = floor.Grid;
        for (int i = 0; i < drawn.Count; i++)
        {
            int y = Mathf.RoundToInt(grid.Height / 2 + ((drawn.Count - 1) / 2f - i) * spacing);
            var cell = FloorSpot.NearestFree(grid, new Vector2Int(grid.Width / 2, y));
            grid.KeepClear.Add(cell);
            var choice = Instantiate(choicePrefab, FloorGrid.Center(cell), Quaternion.identity, transform);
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

    public void Clear()
    {
        foreach (var choice in choices)
            if (choice != null) Destroy(choice.gameObject);
        choices.Clear();
    }
}
