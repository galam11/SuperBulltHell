using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The prefab of a weapon lying in the world, one per weapon (variants of WeaponPickup.prefab). This is what an
/// <see cref="ObjectSpawn"/> holds; dropping the weapon asset itself there also ends up here.
/// </summary>
public static class WeaponPickupPrefabs
{
    const string Dir = "Assets/Prefabs/Weapons";
    const string BasePath = "Assets/Prefabs/Game/WeaponPickup.prefab";

    /// <summary>The weapon's pickup prefab, or null if it has none yet.</summary>
    public static GameObject Find(WeaponDefinition weapon)
    {
        if (!AssetDatabase.IsValidFolder(Dir)) return null;
        return AssetDatabase.FindAssets("t:Prefab", new[] { Dir })
            .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)))
            .FirstOrDefault(p => p.TryGetComponent<WeaponPickup>(out var pickup) && pickup.Weapon == weapon);
    }

    /// <summary>The weapon's pickup prefab, made first if it does not exist yet.</summary>
    public static GameObject FindOrCreate(WeaponDefinition weapon)
    {
        var existing = Find(weapon);
        if (existing != null) return existing;
        var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePath);
        if (basePrefab == null)
        {
            Debug.LogError($"{BasePath} is missing. Run SuperBulltHell > Set Up Weapons.");
            return null;
        }
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Prefabs", "Weapons");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        var so = new SerializedObject(go.GetComponent<WeaponPickup>());
        so.FindProperty("weapon").objectReferenceValue = weapon;
        so.ApplyModifiedPropertiesWithoutUndo();
        // The game sets the picture again; here it is for the prefab's preview.
        WeaponView.Apply((SpriteRenderer)so.FindProperty("art").objectReferenceValue, weapon);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, AssetDatabase.GenerateUniqueAssetPath($"{Dir}/{weapon.name}.prefab"));
        Object.DestroyImmediate(go);
        return prefab;
    }
}
