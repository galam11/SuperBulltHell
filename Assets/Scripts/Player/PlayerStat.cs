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

    // The shape and the darkness of the VisionCone. Their values without items are on that component.
    [InspectorName("Vision cone angle")] VisionConeAngle = 9,
    [InspectorName("Vision cone length")] VisionConeLength = 10,
    [InspectorName("Vision cone side softness")] VisionSideFade = 11,
    [InspectorName("Vision cone end softness")] VisionEndFade = 12,
    [InspectorName("Vision circle size")] VisionCircleRadius = 13,
    [InspectorName("Vision circle softness")] VisionCircleFade = 14,
    [InspectorName("Darkness outside the vision")] VisionDarkness = 15,
    [InspectorName("Blur outside the vision")] VisionBlur = 16,
    /// <summary>How well the cone sees through walls, 0 to 100. Use flat amounts: it starts at 0 while walls block sight.</summary>
    [InspectorName("Sight through walls")] SightThroughWalls = 17,
    [InspectorName("Softness of wall shadows")] WallShadowFade = 18,
    /// <summary>Game seconds until a zombie that left the vision cone is gone.</summary>
    [InspectorName("Seconds a zombie stays seen")] ZombieMemory = 19,
}
