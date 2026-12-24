using System;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Puts any prefab on the floor: a weapon, an item, a sign, furniture, a thing of your own.</summary>
[Serializable]
public class PlacePart : FloorPart
{
    public GameObject prefab;
    public FloorSpot spot = new();
    [Tooltip("Seconds of game time until a new one appears after it is gone. 0 = never.")]
    [Min(0f)] public float againAfterSeconds;

    public override string Describe() =>
        (prefab != null ? prefab.name : "(no prefab)") + (againAfterSeconds > 0f ? $", again after {againAfterSeconds:0.#} seconds" : "");

    public override FloorPartRun Play(SpecialFloorRunner floor)
    {
        if (prefab == null) return null;
        var cell = spot.CellOn(floor.Floor.Grid);
        floor.Floor.Grid.KeepClear.Add(cell);
        var run = new Run(this, floor, cell);
        run.Create();
        return againAfterSeconds > 0f ? run : null;
    }

    class Run : FloorPartRun
    {
        readonly PlacePart part;
        readonly SpecialFloorRunner floor;
        readonly Vector2Int cell;
        GameObject placed;
        float wait;

        public Run(PlacePart part, SpecialFloorRunner floor, Vector2Int cell)
        {
            this.part = part;
            this.floor = floor;
            this.cell = cell;
        }

        public void Create()
        {
            placed = Object.Instantiate(part.prefab, FloorGrid.Center(cell), Quaternion.identity, floor.Root);
            wait = part.againAfterSeconds;
            if (placed.TryGetComponent<Npc>(out var person)) person.Begin(floor);
            if (!placed.TryGetComponent<Desk>(out var desk)) return;
            var template = floor.Floor.Template;
            desk.Init(floor.Floor.Grid, template.deskHp, template.deskShove);
            floor.Floor.Grid.DeskCells.Add(cell);
        }

        public override void Tick(float gameSeconds, float realSeconds)
        {
            if (placed != null) return;
            wait -= gameSeconds;
            if (wait <= 0f) Create();
        }
    }
}
