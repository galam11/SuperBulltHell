using UnityEngine;

/// <summary>
/// Placeholder sprites and palette. Defaults use Unity's built-in 2D shapes (Assets/Art/Sprites).
/// Swap these for real art later without touching any system.
/// </summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Settings/Art", fileName = "ArtSettings")]
public class ArtSettings : ScriptableObject
{
    [Header("Sprites")]
    public Sprite square;
    public Sprite circle;
    public Sprite capsule;
    public Sprite triangle;

    [Header("Characters")]
    public Color player = new(0.35f, 0.62f, 1f);
    public Color zombie = new(0.47f, 0.78f, 0.32f);
    public Color survivor = new(1f, 0.85f, 0.35f);
    public Color shot = new(1f, 0.95f, 0.55f);
    public Color splat = new(0.2f, 0.35f, 0.12f, 0.8f);

    [Header("Floor")]
    public Color outside = new(0.045f, 0.05f, 0.07f);
    public Color tileA = new(0.16f, 0.17f, 0.2f);
    public Color tileB = new(0.18f, 0.19f, 0.225f);
    public Color wall = new(0.38f, 0.4f, 0.47f);
    public Color glass = new(0.55f, 0.82f, 1f, 0.42f);
    public Color desk = new(0.58f, 0.4f, 0.23f);
    public Color entrance = new(0.22f, 0.36f, 0.55f);
    public Color exit = new(0.95f, 0.78f, 0.2f);

    [Header("Spawn points")]
    public Color door = new(0.55f, 0.33f, 0.16f);
    public Color elevator = new(0.66f, 0.67f, 0.72f);
    public Color window = new(0.5f, 0.75f, 0.92f);
    public Color vent = new(0.09f, 0.09f, 0.1f);
    public Color activeSpawnTint = new(1f, 0.25f, 0.2f);
}
