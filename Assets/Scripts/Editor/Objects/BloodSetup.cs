using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates the blood prefabs (Assets/Prefabs/Objects/Blood) from the splat pictures and adds them to the floor, the walls and
/// the desks, rarely. Dark on purpose: bright red means "zombies come out here".
/// </summary>
public static class BloodSetup
{
    const string Folder = "Blood";
    const string SplatDir = "Assets/ThirdParty/Effects/Kenney - Splat Pack";
    const string ScratchPath = "Assets/ThirdParty/Effects/Kenney - Particle Pack/scratch_01.png";

    static readonly Color Fresh = new(0.42f, 0.04f, 0.05f, 0.92f);
    static readonly Color Dried = new(0.22f, 0.025f, 0.035f, 0.92f);
    static readonly Color OnWall = new(0.4f, 0.05f, 0.06f, 0.95f);

    static readonly int[] Round = { 5, 8, 12, 13, 22, 25 };
    static readonly int[] Spiky = { 2, 10, 19, 28, 29, 33 };
    static readonly int[] Broken = { 26, 34, 35 };

    /// <summary>Create the missing prefabs and add the groups that are not there yet.</summary>
    public static void AddTo(EnvironmentPrefabs look, PrefabDefaults shapes, GameObject papers)
    {
        var pool = Make("Blood Pool", () => Stain("Blood Pool", Round, 1.1f, new Vector2(0.75f, 1.3f), Fresh, edge: true));
        var splatter = Make("Blood Splatter", () => Stain("Blood Splatter", Spiky, 0.95f, new Vector2(0.7f, 1.25f), Fresh, edge: false));
        var drops = Make("Blood Drops", () => Stain("Blood Drops", Broken, 0.6f, new Vector2(0.7f, 1.3f), Dried, edge: false));
        var footprints = Make("Bloody Footprints", () => Footprints(shapes));
        var drag = Make("Drag Marks", () => DragMarks(shapes));
        var wallSplatter = Make("Wall Splatter", () => Stain("Wall Splatter", Spiky, 0.5f, new Vector2(0.6f, 1.2f), OnWall, edge: false));
        var drips = Make("Wall Drips", () => Drips(shapes));
        var claws = Make("Claw Marks", ClawMarks);
        var stainedPapers = Make("Stained Papers", () => StainedPapers(papers));

        AddGroup(look.tile, "Blood", 1, 4, 180f, (pool, 27f), (splatter, 27f), (drops, 26f), (footprints, 11f), (drag, 9f));
        AddGroup(look.tile, "Stained papers", 0, 2, 180f, (stainedPapers, 60f));
        AddGroup(look.wall, "Blood", 0, 4, 12f, (wallSplatter, 45f), (drips, 25f), (claws, 12f));
        AddGroup(look.desk, "Blood", 0, 1, 180f, (drops, 50f));
    }

    static void AddGroup(Object prefab, string name, int min, int max, float turn, params (GameObject prefab, float percent)[] choices)
    {
        var root = prefab is Component part ? part.gameObject : prefab as GameObject;
        if (root == null || !root.TryGetComponent<ObjectSpawn>(out var spawn) || spawn.groups.Exists(g => g.name == name)) return;
        string path = AssetDatabase.GetAssetPath(root);
        var contents = PrefabUtility.LoadPrefabContents(path);
        contents.GetComponent<ObjectSpawn>().groups.Add(ObjectSpawnSetup.Group(name, SpawnAmount.PerFloor, min, max, turn, choices));
        PrefabUtility.SaveAsPrefabAsset(contents, path);
        PrefabUtility.UnloadPrefabContents(contents);
    }

    // ---------- Prefabs ----------

    /// <summary>One splat, picked at random for every copy; with <paramref name="edge"/> it gets a darker dried rim.</summary>
    static GameObject Stain(string name, int[] splats, float size, Vector2 scale, Color color, bool edge)
    {
        var go = new GameObject(name);
        var pictures = splats.Select(Splat).ToArray();
        var parts = edge
            ? new[] { Part(go, "Dried Edge", pictures[0], Vector2.one * size, Dried, 0), Part(go, "Blood", pictures[0], Vector2.one * size * 0.84f, color, 1) }
            : new[] { Part(go, "Blood", pictures[0], Vector2.one * size, color, 0) };
        SetLook(go, scale, parts, pictures);
        return go;
    }

    /// <summary>Someone stepped in it and walked away: alternating soles that get fainter.</summary>
    static GameObject Footprints(PrefabDefaults shapes)
    {
        const int steps = 7;
        var go = new GameObject("Bloody Footprints");
        for (int i = 0; i < steps; i++)
        {
            float side = i % 2 == 0 ? 0.09f : -0.09f, y = (i - (steps - 1) * 0.5f) * 0.36f;
            var color = Dried;
            color.a = Mathf.Lerp(0.95f, 0.15f, i / (steps - 1f));
            Part(go, "Sole", shapes.capsule, new Vector2(0.1f, 0.17f), color, 0).transform.localPosition = new Vector3(side, y + 0.05f, 0f);
            Part(go, "Heel", shapes.circle, new Vector2(0.08f, 0.08f), color, 0).transform.localPosition = new Vector3(side, y - 0.08f, 0f);
        }
        SetLook(go, new Vector2(0.95f, 1.1f));
        return go;
    }

    /// <summary>Something was pulled away from here: a pool and streaks that thin out.</summary>
    static GameObject DragMarks(PrefabDefaults shapes)
    {
        var go = new GameObject("Drag Marks");
        (float x, float length, float width, float alpha)[] streaks =
            { (-0.13f, 1.7f, 0.1f, 0.7f), (0.02f, 2.2f, 0.16f, 0.8f), (0.15f, 1.4f, 0.07f, 0.6f) };
        foreach (var (x, length, width, alpha) in streaks)
        {
            var color = Dried;
            color.a = alpha;
            Part(go, "Streak", shapes.capsule, new Vector2(width, length), color, 0).transform.localPosition = new Vector3(x, length * 0.5f - 0.9f, 0f);
        }
        Part(go, "Pool", Splat(13), Vector2.one * 0.75f, Fresh, 1).transform.localPosition = new Vector3(0f, -0.9f, -0.001f);
        Part(go, "End", Splat(26), Vector2.one * 0.3f, Dried, 1).transform.localPosition = new Vector3(0.03f, 1.35f, -0.001f);
        SetLook(go, new Vector2(0.8f, 1.05f));
        return go;
    }

    static GameObject Drips(PrefabDefaults shapes)
    {
        var go = new GameObject("Wall Drips");
        Part(go, "Splatter", Splat(11), new Vector2(0.34f, 0.24f), OnWall, 0).transform.localPosition = new Vector3(0f, 0.14f, 0f);
        (float x, float length)[] runs = { (-0.09f, 0.26f), (0.01f, 0.4f), (0.09f, 0.18f) };
        foreach (var (x, length) in runs)
            Part(go, "Drip", shapes.capsule, new Vector2(0.035f, length), OnWall, 0).transform.localPosition = new Vector3(x, 0.12f - length * 0.5f, 0f);
        SetLook(go, new Vector2(0.8f, 1.15f));
        return go;
    }

    static GameObject ClawMarks()
    {
        var go = new GameObject("Claw Marks");
        Part(go, "Scratches", AssetDatabase.LoadAssetAtPath<Sprite>(ScratchPath), Vector2.one * 0.75f, Dried, 0);
        SetLook(go, new Vector2(0.8f, 1.1f));
        return go;
    }

    /// <summary>A variant of the papers, so it flies around like them.</summary>
    static GameObject StainedPapers(GameObject papers)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(papers);
        go.name = "Stained Papers";
        var stain = Part(go, "Blood", Splat(29), Vector2.one * 0.17f, Fresh, 0);
        stain.sortingOrder = SortingOrders.LooseItem;
        stain.transform.localPosition = new Vector3(0.04f, 0.03f, -0.004f);
        return go;
    }

    // ---------- Helpers ----------

    static GameObject Make(string name, System.Func<GameObject> build) => ObjectSpawnSetup.Prefab(name, build, Folder);

    static Sprite Splat(int number)
    {
        string path = $"{SplatDir}/splat{number:00}.png";
        // Imported as "Multiple", a splat with loose drops is cut into several sprites: use the whole picture.
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static SpriteRenderer Part(GameObject parent, string name, Sprite sprite, Vector2 size, Color color, int depth)
    {
        var part = new GameObject(name);
        part.transform.SetParent(parent.transform, false);
        part.transform.localPosition = new Vector3(0f, 0f, -0.001f * depth);
        return EnvironmentPrefabBuilder.AddSprite(part, sprite, size, color, SortingOrders.Decal);
    }

    static void SetLook(GameObject go, Vector2 scale, SpriteRenderer[] parts = null, Sprite[] pictures = null)
    {
        var so = new SerializedObject(go.AddComponent<RandomLook>());
        so.FindProperty("scale").vector2Value = scale;
        Fill(so.FindProperty("parts"), parts);
        Fill(so.FindProperty("pictures"), pictures);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Fill(SerializedProperty list, Object[] values)
    {
        list.arraySize = values?.Length ?? 0;
        for (int i = 0; i < list.arraySize; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
