using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One special floor as an asset (the roof, a safe zone, a boss): its opening words, how it is built and the parts that happen on it.
/// Only data; <see cref="SpecialFloorRunner"/> plays it. Make them in SuperBulltHell > Special Floors, then pick them for a floor in the Tower Builder.
/// </summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Special Floor", fileName = "New Special Floor")]
public class SpecialFloor : ScriptableObject
{
    // No [Header]s: SpecialFloorEditor draws the groups.

    [Tooltip("Big words when the floor starts, also on the HUD.")]
    public string title = "SPECIAL FLOOR";
    [Tooltip("Smaller line under the title.")]
    [TextArea(1, 3)] public string openingLine = "";
    [Tooltip("Real seconds the title stays.")]
    [Min(0.1f)] public float titleSeconds = 2.4f;

    [Tooltip("Size, rooms and patterns, like any other floor type.")]
    public FloorSettings template;
    [Tooltip("Empty = the look of the template, or else of the tower section it is in.")]
    public EnvironmentPrefabs environment;
    [Tooltip("Empty = the music of the template.")]
    public MusicTrack music;
    [Tooltip("On: always the same floor, painted by hand. Off: a new random floor from the template in every run.")]
    public bool handMade;
    public FloorLayout layout = new();
    [Tooltip("People, items and anything else placed in the Scene on the painted floor. Used only when the floor is hand made.")]
    public FloorObjects objects;

    [Tooltip("Zombies come out of the doors and vents as on a normal floor. A boss brings its own.")]
    public bool zombies = true;
    [Tooltip("The horde speeds up the longer the player stays, as on a normal floor.")]
    public bool hordeSpeedsUp = true;

    [Tooltip("What happens here. Mix as many as you like.")]
    [SerializeReference] public List<FloorPart> parts = new();

    public bool HasLayout => handMade && layout != null && layout.IsValid;
}
