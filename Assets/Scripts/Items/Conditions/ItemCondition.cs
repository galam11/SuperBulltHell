using System;

/// <summary>
/// Something that must be true for an <see cref="ItemRule"/> to work. To add a new kind, subclass it ([Serializable], public fields with
/// tooltips): it appears by itself in the "Add condition" menu. Part of the item's asset: never keep run state in it, and renaming a class needs [MovedFrom].
/// </summary>
[Serializable]
public abstract class ItemCondition
{
    public abstract bool IsTrue(PlayerItems player);

    /// <summary>In words, to follow "if": "at most 1 HP".</summary>
    public abstract string Describe();
}
