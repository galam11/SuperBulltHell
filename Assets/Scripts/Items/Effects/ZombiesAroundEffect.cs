using System;
using UnityEngine;

/// <summary>Kills the zombies around the player or sends them back the other way, once.</summary>
[Serializable]
public class ZombiesAroundEffect : ItemEffect
{
    [Tooltip("On: they die. Off: they are pushed away and keep walking that way.")]
    public bool kill;
    [Tooltip("In cells, around the player.")]
    [Min(0.1f)] public float radius = 3f;
    [Tooltip("Speed after the push, in cells per second of game time. Never slower than they were.")]
    [Min(0f)] public float pushSpeed = 7f;

    public override bool Lasts => false;
    public override string Describe() => $"{(kill ? "Kills" : "Pushes away")} zombies within {radius:0.#} cells";

    public override void Apply(PlayerItems player)
    {
        Vector2 center = player.transform.position;
        // Backwards: killing swap-removes from the list.
        for (int i = Zombie.All.Count - 1; i >= 0; i--)
        {
            var zombie = Zombie.All[i];
            if (((Vector2)zombie.transform.position - center).sqrMagnitude > radius * radius) continue;
            if (kill) zombie.Kill();
            else zombie.PushFrom(center, pushSpeed);
        }
    }
}
