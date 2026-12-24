using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Root of the prefab with everything placed by hand on a hand-made <see cref="SpecialFloor"/>: people, items, weapons, any prefab, at any
/// position and angle. Edited in the Scene view on top of the floor's map. When the floor starts, it connects its things to the floor.
/// </summary>
[DisallowMultipleComponent]
public class FloorObjects : MonoBehaviour
{
    /// <summary>A thing that covers less than this much of a cell (in cells) does not close it.</summary>
    const float IgnoredOverlap = 0.2f;

    /// <summary>The floor started and these objects were just created on it.</summary>
    public void Begin(SpecialFloorRunner floor)
    {
        var grid = floor.Floor.Grid;
        var template = floor.Floor.Template;
        foreach (Transform thing in transform) grid.KeepClear.Add(FloorGrid.CellOf(thing.position));
        foreach (var desk in GetComponentsInChildren<Desk>())
        {
            desk.Init(grid, template.deskHp, template.deskShove);
            grid.DeskCells.AddRange(CellsUnder(desk)); // rows of zombies open around it
        }
        // The map's own desks count too: something put on a desk rides it.
        foreach (var loose in GetComponentsInChildren<LooseItem>())
            if (Desk.FindOverlap(loose.transform.position, 0f) is { } support && support.gameObject != loose.gameObject) loose.PlaceOn(support);
        foreach (var person in GetComponentsInChildren<Npc>()) person.Begin(floor);
    }

    /// <summary>Cells closed by the desks and big things in here. Works on the prefab too, before the floor exists.</summary>
    public IEnumerable<Vector2Int> BlockedCells()
    {
        foreach (var desk in GetComponentsInChildren<Desk>())
            foreach (var cell in CellsUnder(desk)) yield return cell;
    }

    static IEnumerable<Vector2Int> CellsUnder(Desk desk)
    {
        var area = desk.Footprint;
        var from = FloorGrid.CellOf(area.min + Vector2.one * IgnoredOverlap);
        var to = FloorGrid.CellOf(area.max - Vector2.one * IgnoredOverlap);
        for (int y = Mathf.Min(from.y, to.y); y <= to.y; y++)
            for (int x = Mathf.Min(from.x, to.x); x <= to.x; x++) yield return new Vector2Int(x, y);
    }
}
