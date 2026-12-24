using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Opens the things placed on a special floor (<see cref="FloorObjects"/> prefab) in Unity's Prefab Mode, on top of the real floor: the same
/// tiles, walls, desks and doors as in the game, only to look at. The floor follows changes of the map; it is never saved.
/// </summary>
[InitializeOnLoad]
public static class FloorObjectsStage
{
    const string Folder = "Assets/Prefabs/Special Floors", BackdropName = "Floor (only to look at)";
    const double SecondsBetweenChecks = 0.4;
    const float OutsideBand = 3f;
    static readonly Color PathColor = new(0.3f, 1f, 0.4f, 0.8f);

    static GameObject backdrop;
    static string shownState = "";
    static double nextCheck;

    /// <summary>The special floor whose things are open in the Scene, or null.</summary>
    public static SpecialFloor Floor { get; private set; }
    /// <summary>The open copy of its things: new ones go under here.</summary>
    public static FloorObjects Root { get; private set; }
    /// <summary>The floor as the game builds it, with the things where they stand now.</summary>
    public static GeneratedFloor Preview { get; private set; }

    static FloorObjectsStage()
    {
        EditorApplication.update += Update;
        PrefabStage.prefabStageClosing += _ => Forget();
        AssemblyReloadEvents.beforeAssemblyReload += Forget;
        SceneView.duringSceneGui += DrawPath;
    }

    /// <summary>Edit what stands on this floor (makes its prefab the first time).</summary>
    public static void Open(SpecialFloor floor)
    {
        if (floor.objects == null) CreatePrefab(floor);
        var view = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView : EditorWindow.GetWindow<SceneView>();
        view.Focus();
        PrefabStageUtility.OpenPrefab(AssetDatabase.GetAssetPath(floor.objects));
        view.in2DMode = true;
        view.Frame(new Bounds(new Vector3(floor.layout.width, floor.layout.height) * 0.5f, new Vector3(floor.layout.width, floor.layout.height)), true);
        nextCheck = 0;
    }

    static void CreatePrefab(SpecialFloor floor)
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Prefabs", "Special Floors");
        var go = new GameObject("Floor Objects", typeof(FloorObjects));
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, AssetDatabase.GenerateUniqueAssetPath($"{Folder}/{floor.name}.prefab"));
        Object.DestroyImmediate(go);
        Use(floor, prefab);
    }

    /// <summary>A copy of a floor gets its own copy of the things on it.</summary>
    public static void CopyPrefab(SpecialFloor copy)
    {
        if (copy.objects == null) return;
        string path = AssetDatabase.GenerateUniqueAssetPath($"{Folder}/{copy.name}.prefab");
        AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(copy.objects), path);
        Use(copy, AssetDatabase.LoadAssetAtPath<GameObject>(path));
    }

    static void Use(SpecialFloor floor, GameObject prefab)
    {
        floor.objects = prefab.GetComponent<FloorObjects>();
        EditorUtility.SetDirty(floor);
        AssetDatabase.SaveAssetIfDirty(floor);
    }

    /// <summary>Write what is open in the Scene to its prefab (before Play, when Auto Save is off).</summary>
    public static void Save()
    {
        var stage = PrefabStageUtility.GetCurrentPrefabStage();
        if (Floor == null || stage == null || !stage.scene.isDirty) return;
        PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot, stage.assetPath);
        stage.ClearDirtiness();
    }

    /// <summary>Put a prefab on the floor and select it.</summary>
    public static GameObject Place(GameObject prefab, Vector2 position)
    {
        var placed = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Root.transform);
        placed.transform.position = position;
        GameObjectUtility.EnsureUniqueNameForSibling(placed);
        Undo.RegisterCreatedObjectUndo(placed, $"Place {prefab.name}");
        Selection.activeGameObject = placed;
        return placed;
    }

    // ---------- The floor under the things ----------

    static void Update()
    {
        if (EditorApplication.timeSinceStartup < nextCheck || EditorApplication.isPlayingOrWillChangePlaymode) return;
        nextCheck = EditorApplication.timeSinceStartup + SecondsBetweenChecks;
        var stage = PrefabStageUtility.GetCurrentPrefabStage();
        Root = stage != null ? stage.prefabContentsRoot.GetComponent<FloorObjects>() : null;
        if (Root == null)
        {
            if (Floor != null) Forget();
            return;
        }
        if (Floor == null || AssetDatabase.GetAssetPath(Floor.objects) != stage.assetPath) Floor = FindFloor(stage.assetPath);
        if (Floor == null || !Floor.HasLayout) return;

        var run = AssetDatabase.LoadAssetAtPath<RunSettings>("Assets/Settings/Game/RunSettings.asset");
        var rules = AssetDatabase.LoadAssetAtPath<TowerAsset>("Assets/Settings/Game/Tower.asset").rules;
        Preview = FloorPipeline.FromLayout(1, Floor.layout, Floor.template, run, rules, null, !Floor.zombies, Root);
        if (Floor.environment != null) Preview.Environment = Floor.environment;
        string state = EditorJsonUtility.ToJson(Floor);
        if (backdrop == null || state != shownState) Rebuild(stage);
        shownState = state;
        SceneView.RepaintAll();
    }

    static SpecialFloor FindFloor(string objectsPath)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:SpecialFloor"))
        {
            var floor = AssetDatabase.LoadAssetAtPath<SpecialFloor>(AssetDatabase.GUIDToAssetPath(guid));
            if (floor.objects != null && AssetDatabase.GetAssetPath(floor.objects) == objectsPath) return floor;
        }
        return null;
    }

    static void Rebuild(PrefabStage stage)
    {
        bool dirty = stage.scene.isDirty;
        if (backdrop != null) Object.DestroyImmediate(backdrop);
        backdrop = new GameObject(BackdropName);
        // Next to the prefab, not inside it: what is inside counts as placed on the floor.
        SceneManager.MoveGameObjectToScene(backdrop, stage.scene);
        var defaults = AssetDatabase.LoadAssetAtPath<EnvironmentPrefabs>("Assets/Settings/Game/EnvironmentPrefabs.asset");
        var builder = new FloorBuilder(Preview, defaults, backdrop.transform);
        builder.BuildLayout(Floor.template, OutsideBand);
        builder.BuildSpawnMarkers();
        foreach (var part in backdrop.GetComponentsInChildren<Transform>(true)) part.gameObject.hideFlags = HideFlags.HideAndDontSave;
        SceneVisibilityManager.instance.DisablePicking(backdrop, true);
        // Building a floor to look at is no change of the prefab.
        if (!dirty) stage.ClearDirtiness();
    }

    static void Forget()
    {
        if (backdrop != null) Object.DestroyImmediate(backdrop);
        backdrop = null;
        Floor = null;
        Root = null;
        Preview = null;
    }

    static void DrawPath(SceneView view)
    {
        if (Floor == null || Preview?.SafePath == null || Event.current.type != EventType.Repaint) return;
        Handles.color = PathColor;
        foreach (var cell in Preview.SafePath) Handles.DrawSolidDisc(FloorGrid.Center(cell), Vector3.forward, 0.07f);
    }
}
