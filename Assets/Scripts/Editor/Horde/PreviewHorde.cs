using System.Collections.Generic;
using UnityEngine;

/// <summary>Walks the zombies of an editor preview over a floor, by the rules of the game: they die on walls and desks and pass through glass.</summary>
public class PreviewHorde
{
    const float MaxAge = 15f;

    public struct Walker
    {
        public Vector2 Position;
        public ZombieLaunch Launch;
        public float Age;
        /// <summary>Already in the room; before that it is still behind the wall.</summary>
        public bool Entered;
        /// <summary>How well the player saw it last, 0..1 (used by <see cref="VisionWorld"/>).</summary>
        public float Visibility;
    }

    public readonly List<Walker> Walkers = new();

    public void Add(ZombieLaunch launch) => Walkers.Add(new Walker { Position = launch.Position, Launch = launch });

    public void Step(float seconds, FloorGrid grid)
    {
        for (int i = Walkers.Count - 1; i >= 0; i--)
        {
            var w = Walkers[i];
            w.Age += seconds;
            if (w.Age < w.Launch.Entry.Seconds) w.Position = w.Launch.Entry.At(w.Age, out _);
            else
            {
                ref var velocity = ref w.Launch.Velocity;
                if (w.Launch.Curve != 0f) velocity = Quaternion.Euler(0f, 0f, w.Launch.Curve * seconds) * velocity;
                velocity += velocity.normalized * (w.Launch.Acceleration * seconds);
                w.Position += velocity * seconds;
            }
            var cell = FloorGrid.CellOf(w.Position);
            bool blocked = grid.Get(cell) == CellType.Wall || grid.DeskCells.Contains(cell);
            w.Entered |= grid.IsInterior(cell.x, cell.y) && !blocked;
            if (w.Entered && blocked || w.Age > MaxAge) Walkers.RemoveAt(i);
            else Walkers[i] = w;
        }
    }
}
