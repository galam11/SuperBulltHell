using UnityEngine;

/// <summary>
/// Placeholder sprites and character colors used when the editor creates missing prefabs
/// (SuperBulltHell > Build Game Scene / Rebuild Prefabs). The game itself only uses the prefabs:
/// change their look in the prefabs, not here.
/// </summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Settings/Prefab Defaults", fileName = "PrefabDefaults")]
public class PrefabDefaults : ScriptableObject
{
    [Header("Sprites")]
    public Sprite square;
    public Sprite circle;
    public Sprite capsule;
    public Sprite triangle;

    [Header("Characters")]
    public Color player = new(0.35f, 0.62f, 1f);
    public Color zombie = new(0.47f, 0.78f, 0.32f);
    public Color shot = new(1f, 0.95f, 0.55f);
}
