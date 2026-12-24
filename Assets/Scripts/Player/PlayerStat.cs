/// <summary>A number of the player that items can change. Saved in item assets by value: never renumber, only add.</summary>
public enum PlayerStat
{
    MaxHp = 0,
    MoveSpeed = 1,
    /// <summary>How fast the world runs while the player stands still (1 = the TimeManager's own value, lower = slower).</summary>
    TimeWhenStill = 2,
    /// <summary>How fast the world runs while the player moves or shoots (1 = the TimeManager's own value).</summary>
    TimeWhenMoving = 3,
    HitboxRadius = 4,
    SafeSecondsAfterHit = 5,
    PickupReach = 6,
}
