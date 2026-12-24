using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Creates what the item system needs and connects it: the first items, their pickup prefabs and where they appear
/// (<see cref="ObjectSpawn"/> of the desk and the tile), the Player prefab and the open Game scene. Only creates what is missing and
/// only fills empty slots, so it is safe to run again.
/// </summary>
public static class ItemSetup
{
    const string PlayerPath = PickupPrefabs.BaseDir + "/Player.prefab";
    const string PickupPath = PickupPrefabs.BaseDir + "/ItemPickup.prefab";
    static readonly Color GlowColor = new(0.45f, 0.9f, 1f, 0.16f);
    static readonly Color HighlightColor = new(1f, 0.85f, 0.3f, 0.35f);

    [MenuItem("SuperBulltHell/Set Up Items")]
    static void SetUpMenu()
    {
        AddItemSpawns(AssetDatabase.LoadAssetAtPath<EnvironmentPrefabs>("Assets/Settings/Game/EnvironmentPrefabs.asset"),
            AssetDatabase.LoadAssetAtPath<PrefabDefaults>("Assets/Settings/Game/PrefabDefaults.asset"));
        var player = PrefabUtility.LoadPrefabContents(PlayerPath);
        AddToPlayer(player, AssetDatabase.LoadAssetAtPath<PlayerSettings>("Assets/Settings/Game/PlayerSettings.asset"));
        PrefabUtility.SaveAsPrefabAsset(player, PlayerPath);
        PrefabUtility.UnloadPrefabContents(player);

        var run = Object.FindAnyObjectByType<RunManager>();
        if (run == null)
        {
            Debug.LogWarning("Items are ready. Open the Game scene and run Set Up Items again to connect the scene.");
            return;
        }
        ConnectScene();
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("Items are set up. Save the scene, then try SuperBulltHell > Item Builder.");
    }

    /// <summary>The first items, a pickup prefab for each, and the first places they appear: desks and the open floor.</summary>
    public static void AddItemSpawns(EnvironmentPrefabs prefabs, PrefabDefaults art)
    {
        foreach (var preset in ItemPresets.All)
            if (Load(preset.Name) == null) ItemPresets.Create(preset);
        CreatePickupBase(art);
        AddSpawn(prefabs.desk, "Items", ("Coffee", 35f), ("First Aid Kit", 25f), ("Serum Syringe", 25f));
        AddSpawn(prefabs.tile, "Items", ("Security Vest", 30f), ("Running Shoes", 20f), ("Stable Serum", 15f));
        var upgrades = ItemPresets.All.Where(p => p.IsUpgrade).ToArray();
        AddSpawn(prefabs.tile, "Upgrades", upgrades.Select(p => (p.Name, 100f / upgrades.Length)).ToArray());
        AssetDatabase.SaveAssets();
    }

    /// <summary>The player's numbers, items and what the items react to.</summary>
    public static void AddToPlayer(GameObject player, PlayerSettings settings)
    {
        if (!player.TryGetComponent<PlayerStats>(out var stats)) stats = player.AddComponent<PlayerStats>();
        Fill(stats, "settings", settings);
        if (!player.TryGetComponent<PlayerMonitor>(out _)) player.AddComponent<PlayerMonitor>();
        if (!player.TryGetComponent<PlayerItems>(out _)) player.AddComponent<PlayerItems>();
    }

    /// <summary>The scene part: the run clears the items, the UI shows them.</summary>
    public static void ConnectScene()
    {
        var items = Object.FindAnyObjectByType<PlayerItems>();
        var run = Object.FindAnyObjectByType<RunManager>();
        Fill(run, "items", items);
        Fill(items.GetComponent<PlayerMonitor>(), "run", run);
        var view = Object.FindAnyObjectByType<ItemsView>();
        var hud = Object.FindAnyObjectByType<HudView>();
        if (view == null && hud != null) view = hud.gameObject.AddComponent<ItemsView>();
        if (view != null) Fill(view, "items", items);
    }

    static ItemDefinition Load(string name) => AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{ItemPresets.ItemDir}/{name}.asset");

    static void AddSpawn(Object prefab, string group, params (string item, float percent)[] choices) =>
        ObjectSpawnSetup.AddGroup(prefab, group, 0, 1, 25f,
            choices.Select(c => (ItemPickupPrefabs.FindOrCreate(Load(c.item)), c.percent)).ToArray());

    static void CreatePickupBase(PrefabDefaults art)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PickupPath) != null) return;
        var go = new GameObject("ItemPickup");
        // Always there, so an item is not mistaken for office junk.
        EnvironmentPrefabBuilder.AddSprite(Child(go, "Glow"), art.circle, Vector2.one * 0.95f, GlowColor, SortingOrders.LooseItem - 1);
        var highlight = Child(go, "Highlight");
        EnvironmentPrefabBuilder.AddSprite(highlight, art.circle, Vector2.one * 1.1f, HighlightColor, SortingOrders.LooseItem - 1);
        var picture = Child(go, "Art").AddComponent<SpriteRenderer>();
        picture.sortingOrder = SortingOrders.LooseItem;
        picture.transform.localPosition = new Vector3(0f, 0f, -0.01f); // on top of papers
        var pickup = go.AddComponent<ItemPickup>();
        Fill(pickup, "art", picture);
        Fill(pickup, "highlight", highlight);
        ObjectSpawnSetup.SetLoose(go, radius: 0.22f, lightness: 0.3f);
        PrefabUtility.SaveAsPrefabAsset(go, PickupPath);
        Object.DestroyImmediate(go);
    }

    static GameObject Child(GameObject parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        return go;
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
