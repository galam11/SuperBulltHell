using UnityEngine;

/// <summary>The prefab of an item lying in the world, one per item. Dropping the item asset on an <see cref="ObjectSpawn"/> also ends up here.</summary>
public static class ItemPickupPrefabs
{
    const string Dir = "Assets/Prefabs/Items";

    /// <summary>The item's pickup prefab, or null if it has none yet.</summary>
    public static GameObject Find(ItemDefinition item) => PickupPrefabs.Find<ItemPickup>(Dir, p => p.Item == item);

    /// <summary>The item's pickup prefab, made first if it does not exist yet.</summary>
    public static GameObject FindOrCreate(ItemDefinition item)
    {
        var existing = Find(item);
        return existing != null ? existing : PickupPrefabs.Create<ItemPickup>(
            $"{PickupPrefabs.BaseDir}/ItemPickup.prefab", Dir, "item", item, item.ShowOn);
    }
}
