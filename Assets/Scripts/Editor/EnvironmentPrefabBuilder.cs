using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates the starting environment prefabs (tiles, walls, glass, desks, spawn markers, decals, debug cells)
/// and the <see cref="EnvironmentPrefabs"/> asset that lists them. Only creates what is missing and only fills
/// empty slots, so prefabs you edited are never overwritten. After that, edit the prefabs themselves.
/// </summary>
public static class EnvironmentPrefabBuilder
{
    const string AssetPath = "Assets/Settings/Game/EnvironmentPrefabs.asset";
    const string FloorDir = "Assets/Prefabs/Environment";
    const string SpawnDir = "Assets/Prefabs/SpawnPoints";
    const string DecalDir = "Assets/Prefabs/Decals";
    const string DebugDir = "Assets/Prefabs/Debug";

    // Starting palette (only used to create the prefabs; afterwards the colors live in the prefabs).
    static readonly Color Outside = new(0.045f, 0.05f, 0.07f);
    static readonly Color TileA = new(0.16f, 0.17f, 0.2f);
    static readonly Color TileB = new(0.18f, 0.19f, 0.225f);
    static readonly Color Wall = new(0.38f, 0.4f, 0.47f);
    static readonly Color Glass = new(0.55f, 0.82f, 1f, 0.42f);
    static readonly Color Desk = new(0.58f, 0.4f, 0.23f);
    static readonly Color Entrance = new(0.22f, 0.36f, 0.55f);
    static readonly Color Exit = new(0.95f, 0.78f, 0.2f);
    static readonly Color Door = new(0.55f, 0.33f, 0.16f);
    static readonly Color Elevator = new(0.66f, 0.67f, 0.72f);
    static readonly Color Window = new(0.5f, 0.75f, 0.92f);
    static readonly Color Vent = new(0.09f, 0.09f, 0.1f);
    static readonly Color Splat = new(0.2f, 0.35f, 0.12f, 0.8f);
    static readonly Color Survivor = new(1f, 0.85f, 0.35f);

    [MenuItem("SuperBulltHell/Create Missing Environment Prefabs")]
    static void CreateMissing()
    {
        var art = AssetDatabase.LoadAssetAtPath<PrefabDefaults>("Assets/Settings/Game/PrefabDefaults.asset");
        var horde = AssetDatabase.LoadAssetAtPath<HordeSettings>("Assets/Settings/Game/HordeSettings.asset");
        if (art == null || horde == null)
        {
            Debug.LogError("EnvironmentPrefabBuilder: PrefabDefaults / HordeSettings not found in Assets/Settings/Game.");
            return;
        }
        Selection.activeObject = LoadOrCreate(art, horde);
    }

    /// <summary>Load the environment asset, creating it and any missing prefab first.</summary>
    public static EnvironmentPrefabs LoadOrCreate(PrefabDefaults art, HordeSettings horde)
    {
        var set = AssetDatabase.LoadAssetAtPath<EnvironmentPrefabs>(AssetPath);
        if (set == null)
        {
            set = ScriptableObject.CreateInstance<EnvironmentPrefabs>();
            AssetDatabase.CreateAsset(set, AssetPath);
        }

        if (set.tile == null) set.tile = Get(FloorDir, "Tile", () => Cell("Tile", art.square, Vector2.one, TileA, SortingOrders.Floor));
        if (set.tileAlt == null) set.tileAlt = Get(FloorDir, "Tile Alt", () => Cell("Tile Alt", art.square, Vector2.one, TileB, SortingOrders.Floor));
        if (set.wall == null) set.wall = Get(FloorDir, "Wall", () => Cell("Wall", art.square, Vector2.one, Wall, SortingOrders.Wall));
        if (set.glass == null) set.glass = Get(FloorDir, "Glass", () => Cell("Glass", art.square, new Vector2(0.86f, 0.86f), Glass, SortingOrders.Glass));
        if (set.entrance == null) set.entrance = Get(FloorDir, "Entrance", () => Cell("Entrance", art.square, new Vector2(0.9f, 0.9f), Entrance, SortingOrders.Decal));
        if (set.stairwell == null) set.stairwell = Get(FloorDir, "Stairwell", () => BuildStairwell(art));
        if (set.outside == null) set.outside = Get(FloorDir, "Outside", () => Cell("Outside", art.square, Vector2.one, Outside, SortingOrders.Outside));
        if (set.desk == null) set.desk = Get(FloorDir, "Desk", () => BuildDesk(art))?.GetComponent<Desk>();

        if (set.door == null) set.door = Marker(SpawnDir, "Door", () => BuildMarker("Door", art, 1, new Vector2(0.88f, 0.8f), Door, seam: false));
        if (set.elevator == null) set.elevator = Marker(SpawnDir, "Elevator", () => BuildMarker("Elevator", art, 2, new Vector2(1.88f, 0.8f), Elevator, seam: true));
        if (set.window == null) set.window = Marker(SpawnDir, "Window", () => BuildMarker("Window", art, 1, new Vector2(0.88f, 0.35f), Window, seam: false));
        if (set.vent == null) set.vent = Marker(SpawnDir, "Vent", () => BuildVent(art));

        if (set.splat == null) set.splat = Renderer(DecalDir, "Splat", () => Flat("Splat", art.circle, new Vector2(0.42f, 0.3f), Splat, SortingOrders.Decal));
        if (set.debris == null) set.debris = Renderer(DecalDir, "Debris", () => Flat("Debris", art.square, new Vector2(0.2f, 0.14f), Desk, SortingOrders.Decal));
        if (set.survivor == null) set.survivor = Get(DecalDir, "Survivor", () => Cell("Survivor", art.capsule, horde.bodySize, Survivor, SortingOrders.Person));

        if (set.debugCell == null) set.debugCell = Renderer(DebugDir, "Debug Cell", () => Flat("Debug Cell", art.square, Vector2.one, Color.white, SortingOrders.Debug));
        if (set.debugDot == null) set.debugDot = Renderer(DebugDir, "Debug Dot", () => Flat("Debug Dot", art.circle, new Vector2(0.3f, 0.3f),
            new Color(0.3f, 1f, 0.4f, 0.85f), SortingOrders.Debug + 1));

        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();
        return set;
    }

    // ---------- Prefab shapes ----------

    /// <summary>Root at the cell center with the art on an "Art" child, so the root keeps scale 1.</summary>
    static GameObject Cell(string name, Sprite sprite, Vector2 size, Color color, int order)
    {
        var go = new GameObject(name);
        AddSprite(Child(go, "Art"), sprite, size, color, order);
        return go;
    }

    /// <summary>A single sprite on the root (decals and debug marks are scaled and tinted from code).</summary>
    static GameObject Flat(string name, Sprite sprite, Vector2 size, Color color, int order)
    {
        var go = new GameObject(name);
        AddSprite(go, sprite, size, color, order);
        return go;
    }

    static GameObject BuildStairwell(PrefabDefaults art)
    {
        var go = Cell("Stairwell", art.square, new Vector2(0.94f, 0.94f), Exit, SortingOrders.Decal);
        var arrow = Child(go, "Arrow");
        arrow.transform.rotation = Quaternion.Euler(0f, 0f, 180f); // stairs go down
        AddSprite(arrow, art.triangle, new Vector2(0.55f, 0.45f), new Color(0.2f, 0.15f, 0.05f), SortingOrders.Decal + 1);
        return go;
    }

    static GameObject BuildDesk(PrefabDefaults art)
    {
        var go = new GameObject("Desk");
        var body = AddSprite(Child(go, "Art"), art.square, new Vector2(0.9f, 0.9f), Desk, SortingOrders.Desk);
        var desk = go.AddComponent<Desk>();
        Set(desk, "body", body);
        return go;
    }

    static GameObject BuildMarker(string name, PrefabDefaults art, int cells, Vector2 size, Color color, bool seam)
    {
        var go = new GameObject(name);
        var body = AddSprite(Child(go, "Art"), art.square, size, color, SortingOrders.SpawnMarker);
        if (seam) // elevator door seam
            AddSprite(Child(go, "Seam"), art.square, new Vector2(0.05f, 0.8f), new Color(0.3f, 0.3f, 0.34f), SortingOrders.SpawnMarker + 1);
        var marker = go.AddComponent<SpawnMarker>();
        Set(marker, "body", body);
        var so = new SerializedObject(marker);
        so.FindProperty("widthInCells").intValue = cells;
        so.ApplyModifiedPropertiesWithoutUndo();
        return go;
    }

    static GameObject BuildVent(PrefabDefaults art)
    {
        var go = new GameObject("Vent");
        var body = AddSprite(Child(go, "Art"), art.square, new Vector2(0.7f, 0.7f), Vent, SortingOrders.Decal);
        for (int i = -1; i <= 1; i++) // grate slats
        {
            var slat = Child(go, "Slat");
            slat.transform.localPosition = new Vector3(0f, i * 0.18f, 0f);
            AddSprite(slat, art.square, new Vector2(0.56f, 0.06f), new Color(0.3f, 0.3f, 0.32f), SortingOrders.Decal + 1);
        }
        Set(go.AddComponent<SpawnMarker>(), "body", body);
        return go;
    }

    // ---------- Helpers ----------

    static GameObject Get(string dir, string name, System.Func<GameObject> build)
    {
        string path = $"{dir}/{name}.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        EnsureFolder(dir);
        var go = build();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static SpawnMarker Marker(string dir, string name, System.Func<GameObject> build) =>
        Get(dir, name, build)?.GetComponent<SpawnMarker>();

    static SpriteRenderer Renderer(string dir, string name, System.Func<GameObject> build) =>
        Get(dir, name, build)?.GetComponent<SpriteRenderer>();

    /// <summary>Add a sprite renderer to <paramref name="owner"/>, scaling the owner to the given world size.</summary>
    public static SpriteRenderer AddSprite(GameObject owner, Sprite sprite, Vector2 size, Color color, int order)
    {
        var sr = owner.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        sr.sortingLayerName = SortingOrders.LayerOf(order);
        Vector3 b = sprite != null ? sprite.bounds.size : Vector3.one;
        owner.transform.localScale = new Vector3(size.x / Mathf.Max(b.x, 1e-4f), size.y / Mathf.Max(b.y, 1e-4f), 1f);
        return sr;
    }

    static GameObject Child(GameObject parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    static void Set(Object target, string property, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(property).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
