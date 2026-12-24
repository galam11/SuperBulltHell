using UnityEngine;

/// <summary>Things that happen to the player and that an <see cref="ItemRule"/> can wait for (raised by <see cref="PlayerMonitor"/>). Saved by value: never renumber, only add.</summary>
public enum PlayerEvent
{
    /// <summary>Not an event: a rule with it works for as long as its conditions hold.</summary>
    [InspectorName("All the time (while the conditions hold)")] Always = 0,
    [InspectorName("You lose HP")] LostHp = 1,
    [InspectorName("Armor breaks")] ArmorBroke = 2,
    [InspectorName("You kill a zombie")] KilledZombie = 3,
    [InspectorName("A floor starts")] FloorStarted = 4,
    [InspectorName("A floor is cleared")] FloorCleared = 5,
    [InspectorName("You shoot")] Shot = 6,
    [InspectorName("Your weapon runs out")] WeaponRanOut = 7,
    [InspectorName("You take an item")] TookItem = 8,
    [InspectorName("You use the pocket item")] UsedPocket = 9,
    [InspectorName("You start moving")] StartedMoving = 10,
    [InspectorName("You stop")] Stopped = 11,
    [InspectorName("A second passes")] SecondPassed = 12,
}
