using System;

/// <summary>
/// One thing an item does. To add a new kind, subclass it ([Serializable], public fields with tooltips): it appears by itself in the
/// "Add effect" menu of every item. The object is part of the item's asset, so never keep run state in it.
/// Item assets store the class name: renaming a class needs [MovedFrom].
/// </summary>
[Serializable]
public abstract class ItemEffect
{
    /// <summary>True: works until the item ends, then <see cref="Remove"/>. False: happens once.</summary>
    public abstract bool Lasts { get; }

    /// <summary>In words, for the pick-up text and the editor.</summary>
    public abstract string Describe();

    /// <summary>False when it would be wasted (healing at full HP). An item that would do nothing cannot be used.</summary>
    public virtual bool IsUseful(PlayerItems player) => true;

    public abstract void Apply(PlayerItems player);

    public virtual void Remove(PlayerItems player) { }
}
