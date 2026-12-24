using UnityEngine;

/// <summary>Something about the player that can be counted (<see cref="PlayerMonitor.Count"/>): for conditions and for effects that grow. Saved by value: never renumber, only add.</summary>
public enum PlayerCount
{
    [InspectorName("HP")] Hp = 0,
    [InspectorName("Missing HP")] MissingHp = 1,
    [InspectorName("Armor plates")] Armor = 2,
    [InspectorName("Hits this floor")] HitsThisFloor = 3,
    [InspectorName("Kills this floor")] KillsThisFloor = 4,
    [InspectorName("Kills this run")] KillsThisRun = 5,
    [InspectorName("Seconds standing still")] SecondsStill = 6,
    [InspectorName("Seconds moving")] SecondsMoving = 7,
    [InspectorName("Seconds on this floor")] SecondsOnFloor = 8,
    [InspectorName("Bullets left")] Ammo = 9,
    [InspectorName("Working items")] WorkingItems = 10,
    [InspectorName("Floor number")] FloorNumber = 11,
}
