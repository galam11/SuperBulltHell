using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Creates what the weapon system needs and connects it: pictures, the preset weapons, their pickup prefabs and where
/// they appear (<see cref="ObjectSpawn"/> of the desk and the tile), the thrown weapon, the Player prefab and the open Game scene. Only creates what is missing and only fills empty
/// slots, so it is safe to run again.
/// </summary>
public static class WeaponSetup
{
    const string ModelDir = "Assets/ThirdParty/Weapons/Quaternius - Animated Guns";
    const string PrefabDir = "Assets/Prefabs/Game";
    const string LookPath = "Assets/Settings/Game/EnvironmentPrefabs.asset";

    [MenuItem("SuperBulltHell/Set Up Weapons")]
    static void SetUpMenu()
    {
        var player = AssetDatabase.LoadAssetAtPath<PlayerSettings>("Assets/Settings/Game/PlayerSettings.asset");
        var art = AssetDatabase.LoadAssetAtPath<PrefabDefaults>("Assets/Settings/Game/PrefabDefaults.asset");
        CreateAssets(player);
        AddWeaponSpawns(AssetDatabase.LoadAssetAtPath<EnvironmentPrefabs>(LookPath), art);
        UpgradePlayerPrefab(art);
        var run = Object.FindAnyObjectByType<RunManager>();
        if (run == null)
        {
            Debug.LogWarning("Weapon assets are ready. Open the Game scene and run Set Up Weapons again to connect the scene.");
            return;
        }
        ConnectScene();
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("Weapons are set up. Save the scene, then try SuperBulltHell > Weapon Builder.");
    }

    /// <summary>Pictures, preset weapons and the starting weapon.</summary>
    public static void CreateAssets(PlayerSettings player)
    {
        var weapons = new Dictionary<string, WeaponDefinition>();
        foreach (var preset in WeaponPresets.All)
        {
            if (AssetDatabase.LoadAssetAtPath<Sprite>($"{ModelPictureMaker.PictureDir}/{preset.Model}.png") == null)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelDir}/{preset.Model}.fbx");
                // The pack's barrels point left, weapon pictures point right.
                if (model != null) ModelPictureMaker.Make(model, true, false);
            }
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"{WeaponPresets.WeaponDir}/{preset.Name}.asset");
            weapons[preset.Name] = weapon != null ? weapon : WeaponPresets.Create(preset);
        }
        if (player.startingWeapon == null)
        {
            player.startingWeapon = weapons["Pistol"];
            EditorUtility.SetDirty(player);
        }
        AssetDatabase.SaveAssets();
    }

    /// <summary>A pickup prefab per preset weapon, and the first places they appear: desks and the open floor.</summary>
    public static void AddWeaponSpawns(EnvironmentPrefabs prefabs, PrefabDefaults art)
    {
        CreatePickupBase(art);
        AddSpawn(prefabs.desk, 1, 2, 30f, ("Pistol", 50f), ("Revolver", 30f), ("SMG", 20f));
        AddSpawn(prefabs.tile, 1, 1, 180f, ("Shotgun", 40f), ("Burst Rifle", 40f), ("Sniper Rifle", 20f));
        AssetDatabase.SaveAssets();
    }

    static void AddSpawn(Object prefab, int min, int max, float turn, params (string weapon, float percent)[] choices) =>
        ObjectSpawnSetup.AddGroup(prefab, "Weapons", min, max, turn, choices.Select(c => (
            WeaponPickupPrefabs.FindOrCreate(AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"{WeaponPresets.WeaponDir}/{c.weapon}.asset")), c.percent)).ToArray());

    /// <summary>The weapon parts of the player: the held weapon's view, the thrown weapon and the picker.</summary>
    public static void AddToPlayer(GameObject player, PrefabDefaults art)
    {
        var shooter = player.GetComponent<PlayerShooter>();
        var gun = player.transform.Find("Gun");
        if (gun == null)
        {
            gun = new GameObject("Gun").transform;
            gun.SetParent(player.transform, false);
        }
        if (!gun.TryGetComponent<SpriteRenderer>(out var renderer)) renderer = gun.gameObject.AddComponent<SpriteRenderer>();
        renderer.sortingOrder = SortingOrders.Player + 1;
        renderer.sortingLayerName = SortingOrders.AboveDarkness;
        if (!gun.TryGetComponent<WeaponView>(out var view)) view = gun.gameObject.AddComponent<WeaponView>();
        Fill(shooter, "weaponView", view);
        Fill(shooter, "thrownPrefab", ThrownPrefab());
        if (!player.TryGetComponent<PickupCollector>(out _)) player.AddComponent<PickupCollector>();
    }

    /// <summary>The scene part: the pick-up text.</summary>
    public static void ConnectScene()
    {
        var prompt = Object.FindAnyObjectByType<PickupPromptView>();
        var hud = Object.FindAnyObjectByType<HudView>();
        if (prompt == null && hud != null) prompt = hud.gameObject.AddComponent<PickupPromptView>();
        if (prompt != null) Fill(prompt, "picker", Object.FindAnyObjectByType<PickupCollector>());
    }

    static void UpgradePlayerPrefab(PrefabDefaults art)
    {
        string path = $"{PrefabDir}/Player.prefab";
        var player = PrefabUtility.LoadPrefabContents(path);
        AddToPlayer(player, art);
        PrefabUtility.SaveAsPrefabAsset(player, path);
        PrefabUtility.UnloadPrefabContents(player);
    }

    static ThrownWeapon ThrownPrefab() => LoadOrBuild<ThrownWeapon>("ThrownWeapon", () =>
    {
        var go = new GameObject("ThrownWeapon");
        var picture = go.AddComponent<SpriteRenderer>();
        picture.sortingOrder = SortingOrders.Player + 1;
        picture.sortingLayerName = SortingOrders.AboveDarkness;
        go.AddComponent<ThrownWeapon>();
        return go;
    });

    static void CreatePickupBase(PrefabDefaults art) => LoadOrBuild<WeaponPickup>("WeaponPickup", () =>
    {
        var go = new GameObject("WeaponPickup");
        var highlight = Child(go, "Highlight");
        EnvironmentPrefabBuilder.AddSprite(highlight, art.circle, new Vector2(1.1f, 1.1f), new Color(1f, 0.85f, 0.3f, 0.35f), SortingOrders.LooseItem - 1);
        var picture = Child(go, "Art").AddComponent<SpriteRenderer>();
        picture.sortingOrder = SortingOrders.LooseItem;
        picture.transform.localPosition = new Vector3(0f, 0f, -0.01f); // on top of papers
        var pickup = go.AddComponent<WeaponPickup>();
        Fill(pickup, "art", picture);
        Fill(pickup, "highlight", highlight);
        ObjectSpawnSetup.SetLoose(go, radius: 0.25f, lightness: 0.3f);
        return go;
    });

    static T LoadOrBuild<T>(string name, System.Func<GameObject> build) where T : Component
    {
        string path = $"{PrefabDir}/{name}.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null) return existing;
        var go = build();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<T>();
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
