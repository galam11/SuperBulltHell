using UnityEngine;

/// <summary>
/// Placeholder art for the demo. Uses only Unity's built-in 2D shape sprites
/// (Square, Circle, Capsule, Triangle from the 2D Sprite package), copied into Resources/DemoSprites.
/// </summary>
public static class DemoArt
{
    public static Sprite Square { get; private set; }
    public static Sprite Circle { get; private set; }
    public static Sprite Capsule { get; private set; }
    public static Sprite Triangle { get; private set; }

    // Sorting orders, back to front.
    public const int OrderFloor = 0;
    public const int OrderDecal = 1;
    public const int OrderDesk = 2;
    public const int OrderGlass = 3;
    public const int OrderZombie = 5;
    public const int OrderPlayer = 6;
    public const int OrderShot = 6;
    public const int OrderWall = 7;
    public const int OrderOutside = 8;
    public const int OrderSpawnMarker = 9;
    public const int OrderDebug = 20;

    public static readonly Color Outside = new(0.045f, 0.05f, 0.07f);

    public static void Load()
    {
        Square = Resources.Load<Sprite>("DemoSprites/Square");
        Circle = Resources.Load<Sprite>("DemoSprites/Circle");
        Capsule = Resources.Load<Sprite>("DemoSprites/Capsule");
        Triangle = Resources.Load<Sprite>("DemoSprites/Triangle");

        if (Square == null || Circle == null || Capsule == null || Triangle == null)
            Debug.LogError("DemoArt: missing sprites in Assets/Resources/DemoSprites (Square, Circle, Capsule, Triangle). " +
                           "Make sure their Texture Type is 'Sprite (2D and UI)'.");
    }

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
