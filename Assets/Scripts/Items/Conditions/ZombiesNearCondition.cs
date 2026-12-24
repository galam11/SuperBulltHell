using System;
using UnityEngine;

/// <summary>Enough zombies close to the player.</summary>
[Serializable]
public class ZombiesNearCondition : ItemCondition
{
    [Min(1)] public int zombies = 5;
    [Tooltip("In cells, around the player.")]
    [Min(0.1f)] public float radius = 3f;

    public override bool IsTrue(PlayerItems player)
    {
        int near = 0;
        Vector2 center = player.transform.position;
        foreach (var zombie in Zombie.All)
            if (((Vector2)zombie.transform.position - center).sqrMagnitude <= radius * radius && ++near >= zombies) return true;
        return false;
    }

    public override string Describe() => $"{zombies}+ zombies within {radius:0.#} cells";
}
