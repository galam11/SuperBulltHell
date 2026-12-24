using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Creates what special floors need and connects it: the boss and closed-stairwell prefabs, the example floors and the open Game scene.
/// Only creates what is missing and only fills empty slots, so it is safe to run again.
/// </summary>
public static class SpecialFloorSetup
{
    const string ClosedExitPath = PickupPrefabs.BaseDir + "/ClosedExit.prefab";
    const float BossSize = 1.8f;
    static readonly Color BossColor = new(0.55f, 0.12f, 0.3f);
    static readonly Color ClosedColor = new(0.75f, 0.15f, 0.12f, 0.85f);

    [MenuItem("SuperBulltHell/Set Up Special Floors")]
    static void SetUpMenu()
    {
        CreateAssets(AssetDatabase.LoadAssetAtPath<PrefabDefaults>("Assets/Settings/Game/PrefabDefaults.asset"),
            AssetDatabase.LoadAssetAtPath<RunSettings>("Assets/Settings/Game/RunSettings.asset"));
        var run = Object.FindAnyObjectByType<RunManager>();
        if (run == null)
        {
            Debug.LogWarning("Special floors are ready. Open the Game scene and run Set Up Special Floors again to connect the scene.");
            return;
        }
        ConnectScene();
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("Special floors are set up. Save the scene, then try SuperBulltHell > Special Floors.");
    }

    public static void CreateAssets(PrefabDefaults art, RunSettings run)
    {
        CreateBoss(art);
        CreateClosedExit(art);
        foreach (var (name, fill) in SpecialFloorPresets.All)
            if (Load(name) == null) SpecialFloorPresets.Create(name, fill);
        Fill(run, "safeFloor", Load("Safe Zone"));
        AssetDatabase.SaveAssets();
    }

    /// <summary>The scene part: the runner that plays the floors, and its UI.</summary>
    public static void ConnectScene()
    {
        var run = Object.FindAnyObjectByType<RunManager>();
        var runner = Object.FindAnyObjectByType<SpecialFloorRunner>();
        if (runner == null)
        {
            runner = new GameObject("Special Floors").AddComponent<SpecialFloorRunner>();
            runner.transform.SetParent(Object.FindAnyObjectByType<LevelGenerator>().transform, false);
        }
        Fill(runner, "run", run);
        Fill(runner, "items", Object.FindAnyObjectByType<PlayerItems>());
        Fill(runner, "horde", Object.FindAnyObjectByType<HordeManager>());
        Fill(runner, "upgrades", Object.FindAnyObjectByType<UpgradeOffer>());
        Fill(runner, "closedExitPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(ClosedExitPath));
        Fill(run, "specialFloors", runner);
        var hud = Object.FindAnyObjectByType<HudView>();
        if (!hud.TryGetComponent<SpecialFloorView>(out var view)) view = hud.gameObject.AddComponent<SpecialFloorView>();
        Fill(view, "floor", runner);
    }

    static SpecialFloor Load(string name) => AssetDatabase.LoadAssetAtPath<SpecialFloor>($"{SpecialFloorPresets.FloorDir}/{name}.asset");

    static void CreateBoss(PrefabDefaults art)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(SpecialFloorPresets.BossPath) != null) return;
        var go = new GameObject("Boss");
        var body = new GameObject("Art");
        body.transform.SetParent(go.transform, false);
        var picture = EnvironmentPrefabBuilder.AddSprite(body, art.circle, Vector2.one * BossSize, BossColor, SortingOrders.Zombie + 1);
        Fill(go.AddComponent<Boss>(), "body", picture);
        PrefabUtility.SaveAsPrefabAsset(go, SpecialFloorPresets.BossPath);
        Object.DestroyImmediate(go);
    }

    static void CreateClosedExit(PrefabDefaults art)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ClosedExitPath) != null) return;
        var go = new GameObject("ClosedExit");
        EnvironmentPrefabBuilder.AddSprite(go, art.square, Vector2.one, ClosedColor, SortingOrders.LooseItem);
        PrefabUtility.SaveAsPrefabAsset(go, ClosedExitPath);
        Object.DestroyImmediate(go);
    }

    /// <summary>Set a reference only if it is still empty.</summary>
    static void Fill(Object target, string property, Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(property);
        if (p.objectReferenceValue != null) return;
        p.objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }
}
