using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Creates what the weapon system needs and connects it: pictures, the preset weapons, the spawn table, the pickup and
/// thrown-weapon prefabs, the Player prefab and the open Game scene. Only creates what is missing and only fills empty
/// slots, so it is safe to run again.
/// </summary>
public static class WeaponSetup
{
    const string ModelDir = "Assets/ThirdParty/Weapons/Quaternius - Animated Guns";
    const string PrefabDir = "Assets/Prefabs/Game";
    const string TablePath = "Assets/Settings/Game/WeaponSpawns.asset";

    [MenuItem("SuperBulltHell/Set Up Weapons")]
    static void SetUpMenu()
    {
        var player = AssetDatabase.LoadAssetAtPath<PlayerSettings>("Assets/Settings/Game/PlayerSettings.asset");
        var art = AssetDatabase.LoadAssetAtPath<PrefabDefaults>("Assets/Settings/Game/PrefabDefaults.asset");
        CreateAssets(player);
        UpgradePlayerPrefab(art);
        var run = Object.FindAnyObjectByType<RunManager>();
        if (run == null)
        {
            Debug.LogWarning("Weapon assets are ready. Open the Game scene and run Set Up Weapons again to connect the scene.");
            return;
        }
        ConnectScene(run, art);
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("Weapons are set up. Save the scene, then try SuperBulltHell > Weapon Builder.");
    }

    /// <summary>Pictures, preset weapons, the starting weapon and the default spawn table.</summary>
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
        if (AssetDatabase.LoadAssetAtPath<WeaponSpawnTable>(TablePath) == null)
        {
            WeightedWeapon Choice(string name, float weight) => new() { weapon = weapons[name], weight = weight };
            var table = ScriptableObject.CreateInstance<WeaponSpawnTable>();
            table.surfaces.Add(new SurfaceWeapons { surface = WeaponSurface.Desk, weaponsMin = 1, weaponsMax = 2,
                weapons = { Choice("Pistol", 3f), Choice("Revolver", 2f), Choice("SMG", 1f) } });
            table.surfaces.Add(new SurfaceWeapons { surface = WeaponSurface.Floor, weaponsMin = 1, weaponsMax = 1,
                weapons = { Choice("Shotgun", 2f), Choice("Burst Rifle", 2f), Choice("Sniper Rifle", 1f) } });
            AssetDatabase.CreateAsset(table, TablePath);
        }
        AssetDatabase.SaveAssets();
    }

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
        if (!gun.TryGetComponent<WeaponView>(out var view)) view = gun.gameObject.AddComponent<WeaponView>();
        Fill(shooter, "weaponView", view);
        Fill(shooter, "thrownPrefab", ThrownPrefab());
        if (!player.TryGetComponent<WeaponPicker>(out _)) player.AddComponent<WeaponPicker>();
    }

    /// <summary>The scene parts: the spawner next to the level and the pick-up text.</summary>
    public static void ConnectScene(RunManager run, PrefabDefaults art)
    {
        var spawner = Object.FindAnyObjectByType<WeaponSpawner>();
        if (spawner == null) spawner = new GameObject("Weapon Spawner").AddComponent<WeaponSpawner>();
        var level = Object.FindAnyObjectByType<LevelGenerator>();
        if (level != null) spawner.transform.SetParent(level.transform, false);
        Fill(spawner, "run", run);
        Fill(spawner, "pickupPrefab", PickupPrefab(art));
        Fill(spawner, "defaultTable", AssetDatabase.LoadAssetAtPath<WeaponSpawnTable>(TablePath));

        var prompt = Object.FindAnyObjectByType<WeaponPromptView>();
        var hud = Object.FindAnyObjectByType<HudView>();
        if (prompt == null && hud != null) prompt = hud.gameObject.AddComponent<WeaponPromptView>();
        if (prompt != null) Fill(prompt, "picker", Object.FindAnyObjectByType<WeaponPicker>());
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
        go.AddComponent<SpriteRenderer>().sortingOrder = SortingOrders.Player + 1;
        go.AddComponent<ThrownWeapon>();
        return go;
    });

    static WeaponPickup PickupPrefab(PrefabDefaults art) => LoadOrBuild<WeaponPickup>("WeaponPickup", () =>
    {
        var go = new GameObject("WeaponPickup");
        var highlight = Child(go, "Highlight");
        EnvironmentPrefabBuilder.AddSprite(highlight, art.circle, new Vector2(1.1f, 1.1f), new Color(1f, 0.85f, 0.3f, 0.35f), SortingOrders.WeaponPickup - 1);
        var picture = Child(go, "Art").AddComponent<SpriteRenderer>();
        picture.sortingOrder = SortingOrders.WeaponPickup;
        var pickup = go.AddComponent<WeaponPickup>();
        Fill(pickup, "art", picture);
        Fill(pickup, "highlight", highlight);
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
