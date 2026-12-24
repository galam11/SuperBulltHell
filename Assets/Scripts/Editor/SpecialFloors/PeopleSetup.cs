using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates the people that can stand on special floors: one base prefab (<see cref="Npc"/>) and a variant per picture of the Kenney
/// top-down pack. Only creates what is missing, so edited people are never overwritten.
/// </summary>
public static class PeopleSetup
{
    const string Folder = "Assets/Prefabs/People", BasePath = PickupPrefabs.BaseDir + "/Person.prefab";
    const string Pack = "Assets/ThirdParty/Sprites2D/Kenney - Topdown Shooter";
    const float Size = 1.7f; // the pack's people are 0.4 units, the player 0.6

    static readonly (string name, string picture)[] People =
    {
        ("Survivor", "Survivor 1/survivor1_stand"), ("Survivor 2", "Survivor 2/survivor2_stand"),
        ("Office Worker", "Man Blue/manBlue_stand"), ("Technician", "Man Brown/manBrown_stand"), ("Old Man", "Man Old/manOld_stand"),
        ("Manager", "Man Red/manRed_stand"), ("Woman", "Woman Green/womanGreen_stand"), ("Old Woman", "Woman Old/womanOld_stand"),
        ("Guard", "Soldier 1/soldier1_stand"), ("Agent", "Hitman 1/hitman1_stand"),
    };

    [MenuItem("SuperBulltHell/Set Up People")]
    public static void SetUp()
    {
        var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePath);
        if (basePrefab == null) basePrefab = CreateBase();
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Prefabs", "People");
        foreach (var (name, picture) in People)
        {
            string path = $"{Folder}/{name}.prefab";
            if (File.Exists(path)) continue;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Pack}/{picture}.png");
            if (sprite == null)
            {
                Debug.LogWarning($"{name}: no picture at {Pack}/{picture}.png");
                continue;
            }
            var person = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            person.GetComponentInChildren<SpriteRenderer>().sprite = sprite;
            PrefabUtility.SaveAsPrefabAsset(person, path);
            Object.DestroyImmediate(person);
        }
    }

    static GameObject CreateBase()
    {
        var person = new GameObject("Person");
        var body = new GameObject("Art");
        body.transform.SetParent(person.transform, false);
        body.transform.localScale = Vector3.one * Size;
        body.AddComponent<SpriteRenderer>().sortingOrder = SortingOrders.Zombie;
        var npc = new SerializedObject(person.AddComponent<Npc>());
        npc.FindProperty("art").objectReferenceValue = body.transform;
        var lines = npc.FindProperty("lines");
        lines.arraySize = 1;
        lines.GetArrayElementAtIndex(0).stringValue = "Write what I say in the Inspector.";
        npc.ApplyModifiedPropertiesWithoutUndo();
        var prefab = PrefabUtility.SaveAsPrefabAsset(person, BasePath);
        Object.DestroyImmediate(person);
        return prefab;
    }
}
