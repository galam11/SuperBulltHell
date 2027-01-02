using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Makes <see cref="Furniture"/> prefabs from a picture or a 3D model (drawn from above by <see cref="ModelPictureMaker"/>).
/// Used by <see cref="FurnitureMakerWindow"/>.
/// </summary>
public static class FurnitureMaker
{
    const string PrefabDir = "Assets/Prefabs/Furniture", PictureDir = "Assets/Art/Furniture";

    /// <summary>What a new piece is like.</summary>
    [System.Serializable]
    public class Recipe
    {
        public string name = "";
        [Tooltip("Subfolder of " + PrefabDir + ": the group it is listed under in the Furniture brush.")]
        public string folder = "Offices";
        [Tooltip("Cells it takes on the floor (width, height).")]
        public Vector2Int cells = new(2, 1);
        [Tooltip("Turn the picture by 90 degrees, for models that lie the other way.")]
        public bool turnPicture;
        [Tooltip("How much of its cells it fills.")]
        [Range(0.4f, 1f)] public float fill = 0.94f;
        [Tooltip("Lies on the floor and blocks nothing (parking lines, a mat).")]
        public bool flat;
        [Tooltip("Never moves and never breaks (a car, a stove).")]
        public bool fixedInPlace;
        [Tooltip("Hits until it breaks. 0 = Desk Hp of the floor's template.")]
        [Min(0)] public int hitPoints;
        [Tooltip("How far one hit moves it. 0 = Desk Shove of the floor's template.")]
        [Min(0f)] public float shove;
        public Color debrisColor = new(0.5f, 0.45f, 0.4f);
    }

    /// <summary>The picture of a model seen from above, drawn once and then reused.</summary>
    public static Sprite PictureOf(GameObject model)
    {
        var picture = AssetDatabase.LoadAssetAtPath<Sprite>($"{PictureDir}/{model.name}.png");
        return picture != null ? picture : ModelPictureMaker.MakeFromAbove(model, PictureDir);
    }

    /// <summary>Largest size with the picture's shape that fits the cells.</summary>
    public static Vector2 SizeOf(Sprite picture, Recipe recipe)
    {
        Vector2 shape = picture.bounds.size, space = (Vector2)recipe.cells * recipe.fill;
        if (recipe.turnPicture) shape = new Vector2(shape.y, shape.x);
        return shape * Mathf.Min(space.x / shape.x, space.y / shape.y);
    }

    /// <summary>Saves the prefab. Null when one with this name is already there: an edited prefab is never overwritten.</summary>
    public static Furniture Make(Sprite picture, Recipe recipe)
    {
        string dir = $"{PrefabDir}/{recipe.folder}", path = $"{dir}/{recipe.name}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return null;
        if (!AssetDatabase.IsValidFolder(dir))
        {
            Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();
        }

        var root = new GameObject(recipe.name);
        var art = new GameObject("Art");
        art.transform.SetParent(root.transform, false);
        var size = SizeOf(picture, recipe);
        AddSprite(art, picture, recipe.turnPicture ? new Vector2(size.y, size.x) : size, recipe.flat ? SortingOrders.Floor : SortingOrders.Desk);
        if (recipe.flat) art.transform.localPosition = new Vector3(0f, 0f, -0.01f); // just above the tiles
        if (recipe.turnPicture) art.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

        if (!recipe.flat) AddDesk(root, art, size, recipe);
        var furniture = new SerializedObject(root.AddComponent<Furniture>());
        furniture.FindProperty("cells").vector2IntValue = recipe.cells;
        furniture.ApplyModifiedPropertiesWithoutUndo();
        root.AddComponent<ObjectSpawn>().area = size * 0.7f; // empty groups: add what may lie on it or stand beside it

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab.GetComponent<Furniture>();
    }

    /// <summary>Shows the picture on <paramref name="owner"/>, scaled to this size in the world.</summary>
    static void AddSprite(GameObject owner, Sprite picture, Vector2 size, int order)
    {
        var renderer = owner.AddComponent<SpriteRenderer>();
        renderer.sprite = picture;
        renderer.sortingOrder = order;
        renderer.sortingLayerName = SortingOrders.LayerOf(order);
        Vector2 shape = picture.bounds.size;
        owner.transform.localScale = new Vector3(size.x / Mathf.Max(shape.x, 1e-4f), size.y / Mathf.Max(shape.y, 1e-4f), 1f);
    }

    static void AddDesk(GameObject root, GameObject art, Vector2 size, Recipe recipe)
    {
        var desk = new SerializedObject(root.AddComponent<Desk>());
        desk.FindProperty("body").objectReferenceValue = art.GetComponent<SpriteRenderer>();
        desk.FindProperty("size").vector2Value = size;
        desk.FindProperty("fixedInPlace").boolValue = recipe.fixedInPlace;
        desk.FindProperty("ownHitPoints").intValue = recipe.hitPoints;
        desk.FindProperty("ownShove").floatValue = recipe.shove;
        desk.FindProperty("debrisColor").colorValue = recipe.debrisColor;
        desk.ApplyModifiedPropertiesWithoutUndo();
    }
}
