using UnityEngine;

/// <summary>Sorting orders shared by all floor visuals, back to front.</summary>
public static class SortingOrders
{
    public const int Floor = 0;
    public const int Decal = 1;
    public const int Desk = 2;
    public const int Glass = 3;
    public const int Zombie = 5;
    public const int Player = 6;
    public const int Shot = 6;
    public const int Wall = 7;
    public const int Outside = 8;
    public const int SpawnMarker = 9;
    public const int Debug = 20;
}

/// <summary>Small helper for building sprite objects from code (floor tiles, decals, markers).</summary>
public static class SpriteFactory
{
    /// <summary>Create a child object with a SpriteRenderer scaled to <paramref name="size"/> world units.</summary>
    public static SpriteRenderer Make(string name, Sprite sprite, Transform parent, Vector2 position, Vector2 size,
        Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(position.x, position.y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        SetSize(sr, size);
        return sr;
    }

    /// <summary>Scale the renderer's transform so the sprite covers <paramref name="size"/> world units.</summary>
    public static void SetSize(SpriteRenderer sr, Vector2 size)
    {
        Vector3 b = sr.sprite != null ? sr.sprite.bounds.size : Vector3.one;
        sr.transform.localScale = new Vector3(size.x / Mathf.Max(b.x, 1e-4f), size.y / Mathf.Max(b.y, 1e-4f), 1f);
    }
}
