using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Makes a new look ("theme") from an existing <see cref="EnvironmentPrefabs"/> set: every prefab in it becomes a
/// prefab variant in Assets/Prefabs/Themes/&lt;name&gt;/, listed in a new set asset. Restyle the variants (sprite,
/// color, texture, children); anything you leave alone keeps following the original prefab.
/// Use: right-click a prefab set asset > SuperBulltHell > New Theme From This Prefab Set.
/// </summary>
public static class EnvironmentThemeCreator
{
    const string ThemesDir = "Assets/Prefabs/Themes";

    [MenuItem("Assets/SuperBulltHell/New Theme From This Prefab Set")]
    static void CreateFromSelection()
    {
        var source = Selection.activeObject as EnvironmentPrefabs;
        string path = EditorUtility.SaveFilePanelInProject("New theme", source.name + " Theme", "asset",
            "Name of the new look. Its prefab variants go to " + ThemesDir + "/<name>/.",
            Path.GetDirectoryName(AssetDatabase.GetAssetPath(source)));
        if (string.IsNullOrEmpty(path)) return;
        var theme = Create(source, path);
        Selection.activeObject = theme;
        EditorGUIUtility.PingObject(theme);
    }

    [MenuItem("Assets/SuperBulltHell/New Theme From This Prefab Set", true)]
    static bool CanCreate() => Selection.activeObject is EnvironmentPrefabs;

    /// <summary>Copy <paramref name="source"/> into a new set at <paramref name="assetPath"/> whose prefabs are variants.</summary>
    public static EnvironmentPrefabs Create(EnvironmentPrefabs source, string assetPath)
    {
        string name = Path.GetFileNameWithoutExtension(assetPath);
        string dir = $"{ThemesDir}/{name}";
        EnsureFolder(dir);

        var theme = Object.Instantiate(source);
        theme.name = name;
        AssetDatabase.CreateAsset(theme, assetPath);

        // Walk every prefab slot generically, so new slots are picked up without changing this code.
        var so = new SerializedObject(theme);
        var slot = so.GetIterator();
        slot.NextVisible(true);
        while (slot.NextVisible(false))
        {
            if (slot.propertyType != SerializedPropertyType.ObjectReference || slot.objectReferenceValue == null) continue;
            var original = slot.objectReferenceValue;
            var root = original is Component c ? c.gameObject : original as GameObject;
            if (root == null || !PrefabUtility.IsPartOfPrefabAsset(root)) continue;

            var variant = MakeVariant(root, $"{dir}/{name} {root.name}.prefab");
            slot.objectReferenceValue = original is Component ? variant.GetComponent(original.GetType()) : variant;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return theme;
    }

    static GameObject MakeVariant(GameObject basePrefab, string path)
    {
        path = AssetDatabase.GenerateUniqueAssetPath(path);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        var variant = PrefabUtility.SaveAsPrefabAsset(instance, path); // an instance saved as a new asset = a variant
        Object.DestroyImmediate(instance);
        return variant;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
