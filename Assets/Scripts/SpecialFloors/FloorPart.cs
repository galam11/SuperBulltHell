using System;

/// <summary>
/// One thing that happens on a <see cref="SpecialFloor"/>. To add a new kind, subclass it ([Serializable], public fields with tooltips):
/// it appears by itself in the "Add part" menu. Part of an asset: never keep run state in it (that belongs in its
/// <see cref="FloorPartRun"/>), and renaming a class needs [MovedFrom].
/// </summary>
[Serializable]
public abstract class FloorPart
{
    /// <summary>The stairwell stays closed until this part is done.</summary>
    public virtual bool HoldsExit => false;

    /// <summary>The floor starts. Returns what keeps running during the floor, or null when it was done at once.</summary>
    public abstract FloorPartRun Play(SpecialFloorRunner floor);

    /// <summary>In plain words, for the editor.</summary>
    public abstract string Describe();
}
