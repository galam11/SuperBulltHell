using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// The prefabs of things lying in the world, one per weapon or item (variants of a base prefab). This is what an
/// <see cref="ObjectSpawn"/> holds. Shared by <see cref="WeaponPickupPrefabs"/> and <see cref="ItemPickupPrefabs"/>.
/// </summary>
public static class PickupPrefabs
{
    public const string BaseDir = "Assets/Prefabs/Game";

    public static GameObject Find<T>(string folder, Predicate<T> wanted) where T : Pickup
    {
        if (!AssetDatabase.IsValidFolder(folder)) return null;
        return AssetDatabase.FindAssets("t:Prefab", new[] { folder })
            .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)))
            .FirstOrDefault(p => p.TryGetComponent<T>(out var pickup) && wanted(pickup));
    }

    /// <summary>Save a variant of the base prefab that holds <paramref name="content"/> in <paramref name="field"/>.</summary>
    /// <param name="draw">Puts the picture on the variant, for the prefab's preview (the game sets it again).</param>
    public static GameObject Create<T>(string basePath, string folder, string field, Object content, Action<SpriteRenderer> draw) where T : Pickup
    {
        var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(basePath);
        if (basePrefab == null)
        {
            Debug.LogError($"{basePath} is missing. Run SuperBulltHell > Set Up Weapons and Set Up Items.");
            return null;
        }
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(folder), System.IO.Path.GetFileName(folder));
        var go = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        var so = new SerializedObject(go.GetComponent<T>());
        so.FindProperty(field).objectReferenceValue = content;
        so.ApplyModifiedPropertiesWithoutUndo();
        draw((SpriteRenderer)so.FindProperty("art").objectReferenceValue);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, AssetDatabase.GenerateUniqueAssetPath($"{folder}/{content.name}.prefab"));
        Object.DestroyImmediate(go);
        return prefab;
    }

    /// <summary>The pickup prefab of a weapon or item asset (made if missing), or null for any other object.</summary>
    public static GameObject ForAsset(Object asset) => asset switch
    {
        WeaponDefinition weapon => WeaponPickupPrefabs.FindOrCreate(weapon),
        ItemDefinition item => ItemPickupPrefabs.FindOrCreate(item),
        _ => null,
    };
}
