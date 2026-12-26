using UnityEngine;

/// <summary>A number of the player that items can change. Saved in item assets by value: never renumber, only add.</summary>
public enum PlayerStat
{
    [InspectorName("Max HP")] MaxHp = 0,
    [InspectorName("Move speed")] MoveSpeed = 1,
    /// <summary>How fast the world runs while the player stands still (1 = the TimeManager's own value, lower = slower).</summary>
    [InspectorName("Time when still")] TimeWhenStill = 2,
    /// <summary>How fast the world runs while the player moves or shoots (1 = the TimeManager's own value).</summary>
    [InspectorName("Time when moving")] TimeWhenMoving = 3,
    [InspectorName("Hitbox size")] HitboxRadius = 4,
    [InspectorName("Safe time after a hit")] SafeSecondsAfterHit = 5,
    [InspectorName("Pick-up reach")] PickupReach = 6,
    /// <summary>How much a shot pushes time (1 = the weapon's own value, 0 = shooting costs no time).</summary>
    [InspectorName("Time push of a shot")] ShotTimePush = 7,
    /// <summary>How well zombies outside the <see cref="VisionCone"/> are seen, 0 to 100. Use flat amounts: it starts at 0.</summary>
    [InspectorName("Zombies seen outside the vision cone")] ZombiesOutsideVision = 8,
}
