using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fills every new floor with the things its objects' <see cref="ObjectSpawn"/>s ask for (chosen by <see cref="ObjectPlacer"/>)
/// and clears the old floor's. Things placed may hold more things themselves (a box with papers on it).
/// </summary>
public class ObjectSpawner : MonoBehaviour
{
    /// <summary>Objects on objects on objects: stop there, so a prefab that spawns itself can't go on forever.</summary>
    const int MaxStackedRounds = 3;
    /// <summary>A tower without sections has no last floor: from here on it counts as fully deep.</summary>
    const int EndlessDeepFloor = 10;

    [SerializeField] RunManager run;

    Transform root;
    GeneratedFloor pending;
    int startedFrame;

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
        if (root != null) Destroy(root.gameObject);
        root = new GameObject("Objects").transform;
        root.SetParent(transform, false);
        // One frame later every object of the new floor exists and the old floor's are gone.
        pending = floor;
        startedFrame = Time.frameCount;
    }

    void LateUpdate()
    {
        if (pending == null || Time.frameCount == startedFrame) return;
        Fill(pending);
        pending = null;
    }

    void Fill(GeneratedFloor floor)
    {
        // A hand-made floor has a fixed layout, but the things lying on it still change from run to run.
        int seed = floor.IsHandMade ? Random.Range(0, int.MaxValue) : floor.Seed;
        var placer = new ObjectPlacer(floor.Grid, floor.SafePath, new System.Random(seed), Depth(floor));
        var spawns = new List<ObjectSpawn>(ObjectSpawn.All);
        for (int round = 0; round < MaxStackedRounds && spawns.Count > 0; round++)
        {
            var next = new List<ObjectSpawn>();
            foreach (var placement in placer.Choose(spawns))
            {
                var created = Create(placement, floor);
                if (created.TryGetComponent<ObjectSpawn>(out var spawn) && spawn.IsUsed) next.Add(spawn);
            }
            spawns = next;
        }
    }

    /// <summary>0 on the first floor, 1 on the last.</summary>
    static float Depth(GeneratedFloor floor)
    {
        int last = floor.TowerFloorCount > 1 ? floor.TowerFloorCount : EndlessDeepFloor;
        return Mathf.Clamp01((floor.FloorNumber - 1f) / (last - 1f));
    }

    GameObject Create(ObjectPlacement placement, GeneratedFloor floor)
    {
        var created = Instantiate(placement.Prefab, placement.Position, Quaternion.Euler(0f, 0f, placement.Angle), root);
        if (placement.On != null) DrawAbove(created, placement.On);

        if (created.TryGetComponent<Desk>(out var blocker))
        {
            blocker.Init(floor.Grid, floor.Template.deskHp, floor.Template.deskShove);
            floor.Grid.DeskCells.Add(FloorGrid.CellOf(placement.Position)); // rows of zombies open around it
        }
        else if (!created.TryGetComponent<LooseItem>(out var loose))
        {
            if (placement.On != null) created.transform.SetParent(placement.On.transform, true); // fixed to its object, moves and breaks with it
        }
        else if (placement.On != null && placement.On.TryGetComponent<Desk>(out var desk))
        {
            loose.PlaceOn(desk);
        }
        return created;
    }

    /// <summary>Raise the new object's sprites if the object under it would cover them.</summary>
    static void DrawAbove(GameObject created, ObjectSpawn on)
    {
        int top = int.MinValue;
        foreach (var under in on.GetComponentsInChildren<SpriteRenderer>()) top = Mathf.Max(top, under.sortingOrder);
        var sprites = created.GetComponentsInChildren<SpriteRenderer>();
        int lowest = int.MaxValue;
        foreach (var sprite in sprites) lowest = Mathf.Min(lowest, sprite.sortingOrder);
        if (lowest > top) return;
        foreach (var sprite in sprites) sprite.sortingOrder += top + 1 - lowest;
    }
}
