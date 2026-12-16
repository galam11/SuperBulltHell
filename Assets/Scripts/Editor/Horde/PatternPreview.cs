using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Simulates a <see cref="PatternDefinition"/> in a small empty room and draws it with IMGUI, using the same
/// <see cref="PatternPlayer"/> as the game (at floor 1 speed, without the linger speed-up).
/// </summary>
public class PatternPreview
{
    public enum Spawn { Door, SideDoor, Vent, Pair }

    const int RoomWidth = 16, RoomHeight = 14;
    const float StepSeconds = 1f / 60f;
    const float MaxZombieAge = 15f;

    struct Walker
    {
        public Vector2 Position;
        public ZombieLaunch Launch;
        public float Age;
        public bool Entered;
    }

    static readonly Color FloorColor = new(0.17f, 0.18f, 0.21f), WallColor = new(0.38f, 0.4f, 0.47f);
    static readonly Color ZombieColor = new(0.5f, 0.78f, 0.35f), PlayerColor = new(0.35f, 0.65f, 1f);

    readonly PatternDefinition definition;
    readonly HordeSettings settings;
    readonly List<Walker> walkers = new();
    readonly FloorGrid grid = new(RoomWidth, RoomHeight);
    PatternPlayer player;
    Spawn spawn;

    /// <summary>Where aimed volleys point. Drag in the preview to move it.</summary>
    public Vector2 Target = new(RoomWidth * 0.5f, 4f);
    public int ZombieCount => walkers.Count;
    public Spawn SpawnAt => spawn;

    public PatternPreview(PatternDefinition definition, HordeSettings settings)
    {
        this.definition = definition;
        this.settings = settings;
        for (int y = 0; y < RoomHeight; y++)
            for (int x = 0; x < RoomWidth; x++)
                if (!grid.IsInterior(x, y)) grid.Set(x, y, CellType.Wall);
        grid.Zones.Add(new Zone { MinX = 4, MaxX = RoomWidth - 5 });
        Restart(Spawn.Door);
    }

    public void Restart(Spawn at)
    {
        spawn = at;
        walkers.Clear();
        var top = SpawnPoint.Create(SpawnKind.Door, new Vector2Int(RoomWidth / 2, RoomHeight - 1), 1, WallSide.Top, grid);
        var stage = new PatternStage
        {
            Grid = grid, Zone = grid.Zones[0], Settings = settings,
            Point = at switch
            {
                Spawn.Vent => SpawnPoint.Create(SpawnKind.Vent, new Vector2Int(RoomWidth / 2, RoomHeight / 2), 1, WallSide.Inside, grid),
                Spawn.SideDoor => SpawnPoint.Create(SpawnKind.Door, new Vector2Int(0, RoomHeight / 2), 1, WallSide.Left, grid),
                _ => top,
            },
            Partner = at == Spawn.Pair
                ? SpawnPoint.Create(SpawnKind.Door, new Vector2Int(RoomWidth / 2, 0), 1, WallSide.Bottom, grid) : null,
        };
        player = new PatternPlayer(definition, stage, 0.2f, launch =>
            walkers.Add(new Walker { Position = launch.Position, Launch = launch }));
    }

    /// <summary>Run the simulation for <paramref name="seconds"/> of game time.</summary>
    public void Advance(float seconds)
    {
        for (float t = 0f; t < seconds; t += StepSeconds)
        {
            player.Advance(StepSeconds, StepSeconds, Target);
            for (int i = walkers.Count - 1; i >= 0; i--)
            {
                var w = walkers[i];
                w.Age += StepSeconds;
                if (w.Age < w.Launch.Entry.Seconds) w.Position = w.Launch.Entry.At(w.Age, out _);
                else
                {
                    ref var velocity = ref w.Launch.Velocity;
                    if (w.Launch.Curve != 0f) velocity = Quaternion.Euler(0f, 0f, w.Launch.Curve * StepSeconds) * velocity;
                    velocity += velocity.normalized * (w.Launch.Acceleration * StepSeconds);
                    w.Position += velocity * StepSeconds;
                }
                var cell = FloorGrid.CellOf(w.Position);
                bool inside = grid.IsInterior(cell.x, cell.y);
                w.Entered |= inside;
                if (w.Entered && !inside || w.Age > MaxZombieAge) walkers.RemoveAt(i);
                else walkers[i] = w;
            }
        }
    }

    /// <summary>Draw the room into <paramref name="area"/>; dragging in it moves the target.</summary>
    public void OnGUI(Rect area)
    {
        float scale = Mathf.Min(area.width / RoomWidth, area.height / RoomHeight);
        var room = new Rect(area.center.x - RoomWidth * scale * 0.5f, area.y, RoomWidth * scale, RoomHeight * scale);
        var e = Event.current;
        if (e.type is EventType.MouseDown or EventType.MouseDrag && e.button == 0 && room.Contains(e.mousePosition))
        {
            Target = new Vector2(Mathf.Clamp((e.mousePosition.x - room.x) / scale, 1f, RoomWidth - 1f),
                Mathf.Clamp((room.yMax - e.mousePosition.y) / scale, 1f, RoomHeight - 1f));
            e.Use();
        }
        if (e.type != EventType.Repaint) return;

        Vector3 ToGui(Vector2 p) => new(room.x + p.x * scale, room.yMax - p.y * scale);
        EditorGUI.DrawRect(room, WallColor);
        EditorGUI.DrawRect(new Rect(room.x + scale, room.y + scale, room.width - 2f * scale, room.height - 2f * scale), FloorColor);

        Handles.color = ZombieColor;
        float radius = settings.bodySize.x * 0.5f * scale;
        foreach (var w in walkers)
            if (w.Entered) Handles.DrawSolidDisc(ToGui(w.Position), Vector3.forward, radius);
        Handles.color = PlayerColor;
        Handles.DrawSolidDisc(ToGui(Target), Vector3.forward, radius);
    }
}
