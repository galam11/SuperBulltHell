using UnityEditor;
using UnityEngine;

/// <summary>Adds the <see cref="VisionCone"/> to the player: the component, the child that covers the screen and its material.</summary>
public static class VisionConeSetup
{
    const string ShaderName = "SuperBulltHell/Vision Cone";
    const string MaterialPath = "Assets/Art/Vision/Vision Cone.mat";
    const string ChildName = "Vision Darkness";
    const float Size = 120f; // covers the screen from anywhere on the floor

    /// <summary>Only adds what is missing, so numbers changed on the prefab stay.</summary>
    public static void AddToPlayer(GameObject player, Sprite square)
    {
        if (!player.TryGetComponent<VisionCone>(out var vision)) vision = player.AddComponent<VisionCone>();
        if (player.transform.Find(ChildName) != null) return;

        var child = new GameObject(ChildName);
        child.transform.SetParent(player.transform, false);
        // First in its layer: above the floor and the things on it, below zombies (they fade by themselves), walls and doors.
        var darkness = EnvironmentPrefabBuilder.AddSprite(child, square, Vector2.one * Size, Color.white, 0);
        darkness.sortingLayerName = SortingOrders.AboveDarkness;
        darkness.sharedMaterial = Material();

        var serialized = new SerializedObject(vision);
        serialized.FindProperty("darknessRenderer").objectReferenceValue = darkness;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static Material Material()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material != null) return material;
        material = new Material(Shader.Find(ShaderName));
        AssetDatabase.CreateAsset(material, MaterialPath);
        return material;
    }
}
