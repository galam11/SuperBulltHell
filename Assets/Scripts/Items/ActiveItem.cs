using System.Collections.Generic;

/// <summary>One copy of an item that works on the player right now.</summary>
public class ActiveItem
{
    public ItemDefinition Item { get; }
    /// <summary>Real seconds left. Only counts for items that last a number of seconds.</summary>
    public float SecondsLeft { get; set; }
    /// <summary>What was really turned on, so the same is turned off even if the asset is edited while playing.</summary>
    public List<ItemEffect> Effects { get; } = new();
    public ItemLifetime Lifetime { get; }

    public ActiveItem(ItemDefinition item)
    {
        Item = item;
        Lifetime = item.lifetime;
        SecondsLeft = item.seconds;
    }
}
