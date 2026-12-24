using System;
using UnityEngine;

/// <summary>An item lying in the world. Taking one for the pocket leaves the old pocket item in its place.</summary>
public class ItemPickup : Pickup
{
    [SerializeField] ItemDefinition item;

    public ItemDefinition Item => item;

    public override bool HasContent => item != null;
    public override string Title => item.name;
    public override string Details => item.story == "" ? item.Summary() : $"{item.Summary()}\n{item.story}";

    /// <summary>The player took it.</summary>
    public event Action<ItemPickup> Taken;

    void Awake()
    {
        if (item != null) Show(item);
    }

    /// <summary>Hold this item from now on.</summary>
    public void Show(ItemDefinition newItem)
    {
        item = newItem;
        item.ShowOn(art);
        SetHighlighted(false);
    }

    public override bool CanBeTakenBy(PickupCollector player) => player.Items != null && player.Items.CanTake(item);

    public override void GiveTo(PickupCollector player)
    {
        var old = player.Items.Take(item);
        if (old != null) Show(old);
        else Destroy(gameObject);
        Taken?.Invoke(this);
    }
}
