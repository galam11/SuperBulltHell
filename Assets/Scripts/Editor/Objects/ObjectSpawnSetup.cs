using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Creates the first office items (pictures from the 3D models, prefabs in Assets/Prefabs/Objects), gives every prefab a floor
/// is made of an <see cref="ObjectSpawn"/> and adds the spawner to the scene. Only creates what is missing.
/// </summary>
public static class ObjectSpawnSetup
{
    const string ItemDir = "Assets/Prefabs/Objects";
    const string PictureDir = "Assets/Art/Objects";
    const string ModelDir = "Assets/ThirdParty/Environment/Kenney - Furniture Kit/Models";
    const string LookPath = "Assets/Settings/Game/EnvironmentPrefabs.asset";
    const string DefaultsPath = "Assets/Settings/Game/PrefabDefaults.asset";

    static readonly Color Paper = new(0.93f, 0.92f, 0.87f);
    static readonly Color Ink = new(0.55f, 0.57f, 0.62f);

    [MenuItem("SuperBulltHell/Set Up Object Spawns")]
    static void SetUp()
    {
        CreateItemsAndSpawns(AssetDatabase.LoadAssetAtPath<EnvironmentPrefabs>(LookPath), AssetDatabase.LoadAssetAtPath<PrefabDefaults>(DefaultsPath));
        var run = Object.FindAnyObjectByType<RunManager>();
        var level = Object.FindAnyObjectByType<LevelGenerator>();
        if (run == null || level == null)
        {
            Debug.LogWarning("Object spawns: open Game.unity and run this again to add the spawner to the scene.");
            return;
        }
        AddToLevel(level.transform, run);
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
    }

    /// <summary>The scene part: spawner and pusher under the Level object.</summary>
    public static void AddToLevel(Transform level, RunManager run)
    {
        if (level.GetComponentInChildren<ObjectSpawner>(true) != null) return;
        var go = new GameObject("Object Spawner");
        go.transform.SetParent(level, false);
        var so = new SerializedObject(go.AddComponent<ObjectSpawner>());
        so.FindProperty("run").objectReferenceValue = run;
        so.ApplyModifiedPropertiesWithoutUndo();
        go.AddComponent<LooseItemPusher>();
    }

    public static void CreateItemsAndSpawns(EnvironmentPrefabs look, PrefabDefaults shapes)
    {
        var papers = Prefab("Papers", () => BuildPapers(shapes));
        var laptop = Loose("Laptop", "laptop", 0.36f, 0.17f, 0.6f);
        var screen = Loose("Computer Screen", "computerScreen", 0.5f, 0.2f, 0.45f);
        var keyboard = Loose("Keyboard", "computerKeyboard", 0.38f, 0.15f, 0.9f);
        var books = Loose("Books", "books", 0.3f, 0.14f, 0.7f);
        var lamp = Loose("Desk Lamp", "lampRoundTable", 0.28f, 0.14f, 0.7f);
        var plant = Loose("Small Plant", "plantSmall1", 0.26f, 0.13f, 0.7f);
        var bin = Loose("Trash Can", "trashcan", 0.38f, 0.19f, 0.8f);
        var chair = Blocker("Office Chair", "chairDesk", 0.72f, 0.6f, hitPoints: 3, shove: 0.25f, new Color(0.3f, 0.32f, 0.38f));
        var box = Blocker("Cardboard Box", "cardboardBoxClosed", 0.66f, 0.62f, hitPoints: 2, shove: 0.18f, new Color(0.7f, 0.52f, 0.33f));
        var pot = Blocker("Potted Plant", "pottedPlant", 0.7f, 0.5f, hitPoints: 2, shove: 0.08f, new Color(0.35f, 0.5f, 0.3f));

        AddSpawn(look, look.desk, new Vector2(0.6f, 0.6f),
            Group("On the desk", SpawnAmount.PerCopy, 1, 3, 25f,
                (papers, 38f), (laptop, 14f), (screen, 12f), (keyboard, 10f), (books, 12f), (lamp, 7f), (plant, 7f)),
            Chairs(chair));
        AddSpawn(look, look.tile, new Vector2(0.8f, 0.8f),
            Group("Litter", SpawnAmount.PerFloor, 10, 18, 180f, (papers, 75f), (books, 12f), (bin, 13f)),
            Group("Furniture", SpawnAmount.PerFloor, 2, 4, 180f, (box, 65f), (pot, 35f)));
        // The rest start empty: the option is there, nothing appears until you add something.
        foreach (var other in new Object[] { look.tileAlt, look.wall, look.glass, look.entrance, look.stairwell, look.door, look.elevator, look.window, look.vent, look.survivor })
            AddSpawn(look, other, new Vector2(0.6f, 0.6f));
        BloodSetup.AddTo(look, shapes, papers);
        AssetDatabase.SaveAssets();
    }

    /// <summary>About every second desk has one: tidy on the first floor, all over the place on the last.</summary>
    static SpawnGroup Chairs(GameObject chair)
    {
        var chairs = Group("Chair", SpawnAmount.PerCopy, 1, 1, 15f, (chair, 45f));
        chairs.place = SpawnPlace.BesideIt;
        chairs.beside.scatteredLastFloor = 100f;
        return chairs;
    }

    public static SpawnGroup Group(string name, SpawnAmount amount, int min, int max, float turn, params (GameObject prefab, float percent)[] choices)
    {
        var group = new SpawnGroup { name = name, amount = amount, min = min, max = max, randomTurn = turn };
        foreach (var (prefab, percent) in choices) group.choices.Add(new SpawnChance { prefab = prefab, percent = percent });
        return group;
    }

    static void AddSpawn(EnvironmentPrefabs look, Object prefab, Vector2 area, params SpawnGroup[] groups)
    {
        var root = prefab is Component part ? part.gameObject : prefab as GameObject;
        if (root == null || root.TryGetComponent<ObjectSpawn>(out _)) return;
        string path = AssetDatabase.GetAssetPath(root);
        var contents = PrefabUtility.LoadPrefabContents(path);
        var spawn = contents.AddComponent<ObjectSpawn>();
        spawn.area = area;
        var so = new SerializedObject(spawn);
        so.FindProperty("kind").stringValue = prefab == look.tileAlt ? look.tile.name : root.name; // both tiles are "the floor"
        so.ApplyModifiedPropertiesWithoutUndo();
        spawn.groups = new List<SpawnGroup>(groups);
        PrefabUtility.SaveAsPrefabAsset(contents, path);
        PrefabUtility.UnloadPrefabContents(contents);
    }

    /// <summary>Add a group to a prefab's <see cref="ObjectSpawn"/>, unless it already has one with this name.</summary>
    public static void AddGroup(Object prefab, string name, int min, int max, float turn, params (GameObject prefab, float percent)[] choices)
    {
        var root = prefab is Component part ? part.gameObject : prefab as GameObject;
        if (root == null || !root.TryGetComponent<ObjectSpawn>(out var spawn) || spawn.groups.Exists(g => g.name == name)) return;
        string path = AssetDatabase.GetAssetPath(root);
        var contents = PrefabUtility.LoadPrefabContents(path);
        contents.GetComponent<ObjectSpawn>().groups.Add(Group(name, SpawnAmount.PerFloor, min, max, turn, choices));
        PrefabUtility.SaveAsPrefabAsset(contents, path);
        PrefabUtility.UnloadPrefabContents(contents);
    }

    // ---------- Items ----------

    static GameObject Loose(string name, string model, float size, float radius, float lightness) => Prefab(name, () =>
    {
        var go = WithPicture(name, model, size, SortingOrders.LooseItem);
        SetLoose(go, radius, lightness);
        return go;
    });

    static GameObject Blocker(string name, string model, float size, float footprint, int hitPoints, float shove, Color debris) => Prefab(name, () =>
    {
        var go = WithPicture(name, model, size, SortingOrders.Desk);
        var so = new SerializedObject(go.AddComponent<Desk>());
        so.FindProperty("body").objectReferenceValue = go.GetComponentInChildren<SpriteRenderer>();
        so.FindProperty("size").vector2Value = Vector2.one * footprint;
        so.FindProperty("ownHitPoints").intValue = hitPoints;
        so.FindProperty("ownShove").floatValue = shove;
        so.FindProperty("debrisColor").colorValue = debris;
        so.ApplyModifiedPropertiesWithoutUndo();
        return go;
    });

    /// <summary>Two sheets with lines of text.</summary>
    static GameObject BuildPapers(PrefabDefaults shapes)
    {
        var go = new GameObject("Papers");
        Sheet(go, shapes, new Vector2(-0.03f, 0.02f), 14f, Paper * 0.88f, 0);
        var top = Sheet(go, shapes, new Vector2(0.02f, -0.01f), -6f, Paper, 1);
        for (int i = 0; i < 4; i++)
        {
            var line = Child(top, "Line");
            line.transform.localPosition = new Vector3(i == 3 ? -0.03f : 0f, 0.075f - i * 0.045f, -0.002f);
            EnvironmentPrefabBuilder.AddSprite(line, shapes.square, new Vector2(i == 3 ? 0.08f : 0.14f, 0.014f), Ink, SortingOrders.LooseItem);
        }
        SetLoose(go, 0.13f, 1.4f);
        return go;
    }

    static GameObject Sheet(GameObject parent, PrefabDefaults shapes, Vector2 position, float angle, Color color, int depth)
    {
        var sheet = Child(parent, "Sheet");
        sheet.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
        color.a = 1f;
        // Same sorting order as other items; a small z offset decides what is on top inside the prefab.
        var art = Child(sheet, "Art");
        art.transform.localPosition = new Vector3(0f, 0f, -0.001f * depth + 0.001f);
        EnvironmentPrefabBuilder.AddSprite(art, shapes.square, new Vector2(0.2f, 0.27f), color, SortingOrders.LooseItem);
        return sheet;
    }

    public static void SetLoose(GameObject go, float radius, float lightness)
    {
        var so = new SerializedObject(go.AddComponent<LooseItem>());
        so.FindProperty("radius").floatValue = radius;
        so.FindProperty("lightness").floatValue = lightness;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject WithPicture(string name, string model, float size, int order)
    {
        var picture = AssetDatabase.LoadAssetAtPath<Sprite>($"{PictureDir}/{model}.png");
        if (picture == null) picture = ModelPictureMaker.MakeFromAbove(AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelDir}/{model}.fbx"), PictureDir);
        var go = new GameObject(name);
        Vector2 shape = picture.bounds.size;
        EnvironmentPrefabBuilder.AddSprite(Child(go, "Art"), picture, shape / Mathf.Max(shape.x, shape.y) * size, Color.white, order);
        return go;
    }

    static GameObject Child(GameObject parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    /// <summary>The prefab with this name, built first if it does not exist yet.</summary>
    public static GameObject Prefab(string name, System.Func<GameObject> build, string subfolder = "")
    {
        string folder = subfolder == "" ? ItemDir : $"{ItemDir}/{subfolder}";
        string path = $"{folder}/{name}.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        if (!AssetDatabase.IsValidFolder(ItemDir)) AssetDatabase.CreateFolder("Assets/Prefabs", "Objects");
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(ItemDir, subfolder);
        var go = build();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }
}
