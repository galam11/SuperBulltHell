using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Editor setup for the game. Creates (only if missing) the settings assets, the character prefabs and
/// (through <see cref="EnvironmentPrefabBuilder"/>) the environment prefabs, then builds
/// Assets/Scenes/Game.unity with every system as a visible, wired-up scene object:
///   Main Camera (CameraRig), Global Light 2D, Player (prefab), Systems (TimeManager, pool, separation),
///   Level (LevelGenerator + floor views), Horde (HordeManager), Run (RunManager, PlayerSpawner, dev tools), UI.
/// </summary>
public static class GameSceneBuilder
{
    const string SettingsDir = "Assets/Settings/Game";
    const string PrefabDir = "Assets/Prefabs/Game";
    const string SpriteDir = "Assets/Art/Sprites";
    const string ScenePath = "Assets/Scenes/Game.unity";

    [MenuItem("SuperBulltHell/Build Game Scene")]
    static void BuildScene()
    {
        if (File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("Game scene exists", $"{ScenePath} already exists. Rebuild it?", "Rebuild", "Cancel"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // Create the scene first: NewScene unloads unused assets, which would null out settings loaded earlier.
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var s = LoadOrCreateSettings();
        var prefabs = LoadOrCreatePrefabs(s, rebuild: false);
        var env = EnvironmentPrefabBuilder.LoadOrCreate(s.art, s.horde);
        ObjectSpawnSetup.CreateItemsAndSpawns(env, s.art);
        WeaponSetup.AddWeaponSpawns(env, s.art);
        ItemSetup.AddItemSpawns(env, s.art);
        SpecialFloorSetup.CreateAssets(s.art, s.run);

        // Camera and light.
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 9.4f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        var outsideArt = env.outside != null ? env.outside.GetComponentInChildren<SpriteRenderer>() : null;
        cam.backgroundColor = outsideArt != null ? outsideArt.color : Color.black;
        camGo.transform.position = new Vector3(14f, 8.7f, -10f);
        var cameraRig = camGo.AddComponent<CameraRig>();

        var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;

        // Player.
        var playerGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.player);
        var movement = playerGo.GetComponent<PlayerMovement>();
        var health = playerGo.GetComponent<PlayerHealth>();
        var shooter = playerGo.GetComponent<PlayerShooter>();

        // Systems shared by everything.
        var systems = new GameObject("Systems");
        systems.AddComponent<TimeManager>();
        Set(systems.AddComponent<BulletPool>(), "boundsMargin", 6f);
        Set(systems.AddComponent<ZombieSeparation>(), "horde", s.horde);

        // Level: generation + everything that draws a floor.
        var levelGo = new GameObject("Level");
        var level = levelGo.AddComponent<LevelGenerator>();
        Set(level, "fallbackFloorSettings", s.floor);
        Set(level, "runSettings", s.run);
        Set(level, "tower", s.tower);
        Wire(Child(levelGo, "Floor View").AddComponent<FloorView>(), level, env);
        Wire(Child(levelGo, "Spawn Markers").AddComponent<SpawnMarkers>(), level, env);
        Wire(Child(levelGo, "Decals").AddComponent<DecalLayer>(), level, env);
        Wire(Child(levelGo, "Debug Overlay").AddComponent<FloorDebugOverlay>(), level, env);
        var preview = Child(levelGo, "Floor Preview (edit mode)").AddComponent<FloorPreview>();
        Set(preview, "fallbackFloorSettings", s.floor);
        Set(preview, "runSettings", s.run);

        // Horde.
        var horde = new GameObject("Horde").AddComponent<HordeManager>();
        Set(horde, "hordeSettings", s.horde);
        Set(horde, "zombiePrefab", prefabs.zombie.GetComponent<Bullet>());
        Set(horde, "emitterPrefab", prefabs.emitter.GetComponent<HordeEmitter>());

        // Run: the loop, the player spawner and dev tools.
        var runGo = new GameObject("Run");
        var spawner = runGo.AddComponent<PlayerSpawner>();
        Set(spawner, "player", movement);
        Set(spawner, "shooter", shooter);
        Set(spawner, "cameraRig", cameraRig);
        var run = runGo.AddComponent<RunManager>();
        Set(run, "settings", s.run);
        Set(run, "level", level);
        Set(run, "horde", horde);
        Set(run, "spawner", spawner);
        Set(run, "health", health);
        Set(run, "shooter", shooter);
        ObjectSpawnSetup.AddToLevel(levelGo.transform, run);
        var autopilot = runGo.AddComponent<PathAutopilot>();
        Set(autopilot, "level", level);
        Set(autopilot, "player", playerGo.transform);
        var hotkeys = runGo.AddComponent<DevHotkeys>();
        Set(hotkeys, "run", run);
        Set(hotkeys, "autopilot", autopilot);

        // UI.
        var ui = new GameObject("UI");
        var hud = ui.AddComponent<HudView>();
        Set(hud, "run", run);
        Set(hud, "health", health);
        Set(hud, "shooter", shooter);
        Set(hud, "horde", horde);
        Set(hud, "autopilot", autopilot);
        Set(ui.AddComponent<BannerView>(), "run", run);
        Set(ui.AddComponent<DebugPanelView>(), "level", level);
        WeaponSetup.ConnectScene();
        ItemSetup.ConnectScene();
        SpecialFloorSetup.ConnectScene();
        ScreenEdgeGlowSetup.ConnectScene();
        SoundSetup.CreateAssets();
        SoundSetup.ConnectScene();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        Debug.Log($"Built {ScenePath}. Settings in {SettingsDir}, prefabs in {PrefabDir}. Press Play.");
    }

    [MenuItem("SuperBulltHell/Rebuild Prefabs")]
    static void RebuildPrefabs()
    {
        if (!EditorUtility.DisplayDialog("Rebuild prefabs",
                $"Overwrite the Player, Zombie and PlayerShot prefabs in {PrefabDir} with fresh ones from the settings?",
                "Rebuild", "Cancel"))
            return;
        LoadOrCreatePrefabs(LoadOrCreateSettings(), rebuild: true);
    }

    [MenuItem("SuperBulltHell/Open Game Scene")]
    static void OpenScene()
    {
        if (!File.Exists(ScenePath))
        {
            BuildScene();
            return;
        }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(ScenePath);
    }

    // ---------- Settings ----------

    struct SettingsSet
    {
        public FloorSettings floor;
        public RunSettings run;
        public TowerAsset tower;
        public HordeSettings horde;
        public PlayerSettings player;
        public PrefabDefaults art;
    }

    static SettingsSet LoadOrCreateSettings()
    {
        EnsureFolder(SettingsDir);
        var set = new SettingsSet
        {
            floor = LoadOrCreate<FloorSettings>("FloorSettings"),
            run = LoadOrCreate<RunSettings>("RunSettings"),
            tower = LoadOrCreate<TowerAsset>("Tower"),
            horde = LoadOrCreate<HordeSettings>("HordeSettings"),
            player = LoadOrCreate<PlayerSettings>("PlayerSettings"),
            art = LoadOrCreate<PrefabDefaults>("PrefabDefaults"),
        };

        HordePatternBuilder.AddAllTo(set.tower);
        WeaponSetup.CreateAssets(set.player);

        // Default to Unity's built-in shapes for any missing sprite.
        var art = set.art;
        bool changed = false;
        if (art.square == null) { art.square = LoadSprite("Square"); changed = true; }
        if (art.circle == null) { art.circle = LoadSprite("Circle"); changed = true; }
        if (art.capsule == null) { art.capsule = LoadSprite("Capsule"); changed = true; }
        if (art.triangle == null) { art.triangle = LoadSprite("Triangle"); changed = true; }
        if (changed) EditorUtility.SetDirty(art);
        AssetDatabase.SaveAssets();
        return set;
    }

    static T LoadOrCreate<T>(string name) where T : ScriptableObject
    {
        string path = $"{SettingsDir}/{name}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    static Sprite LoadSprite(string name)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/{name}.png");
        if (sprite == null) Debug.LogWarning($"GameSceneBuilder: sprite {SpriteDir}/{name}.png not found (Texture Type must be Sprite).");
        return sprite;
    }

    // ---------- Prefabs ----------

    struct PrefabSet
    {
        public GameObject player;
        public GameObject zombie;
        public GameObject shot;
        public GameObject emitter;
    }

    static PrefabSet LoadOrCreatePrefabs(SettingsSet s, bool rebuild)
    {
        EnsureFolder(PrefabDir);
        var set = new PrefabSet();
        set.zombie = LoadOrBuild("Zombie", rebuild, () => BuildZombie(s));
        set.shot = LoadOrBuild("PlayerShot", rebuild, () => BuildShot(s));
        set.emitter = LoadOrBuild("HordeEmitter", false, () => new GameObject("HordeEmitter", typeof(HordeEmitter)));
        set.player = LoadOrBuild("Player", rebuild, () => BuildPlayer(s, set.shot.GetComponent<PlayerShot>()));
        return set;
    }

    static GameObject LoadOrBuild(string name, bool rebuild, System.Func<GameObject> build)
    {
        string path = $"{PrefabDir}/{name}.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null && !rebuild) return existing;

        var go = build();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject BuildZombie(SettingsSet s)
    {
        var go = new GameObject("Zombie");
        AddSprite(go, s.art.capsule, s.horde.bodySize, s.art.zombie, SortingOrders.Zombie);
        Set(go.AddComponent<Bullet>(), "hitRadius", s.horde.HitRadius);
        go.AddComponent<Zombie>();
        return go;
    }

    static GameObject BuildShot(SettingsSet s)
    {
        var go = new GameObject("PlayerShot");
        AddSprite(go, s.art.capsule, new Vector2(0.1f, 0.32f), s.art.shot, SortingOrders.Shot);
        go.AddComponent<PlayerShot>();
        return go;
    }

    static GameObject BuildPlayer(SettingsSet s, PlayerShot shotPrefab)
    {
        var go = new GameObject("Player");
        go.AddComponent<PlayerMovement>(); // adds Rigidbody2D
        var hitbox = go.AddComponent<PlayerHitbox>();
        go.AddComponent<PlayerHealth>();
        Set(go.AddComponent<PlayerGridCollider>(), "settings", s.player);

        // Time effectors: the TimeManager runs time at the strongest of these.
        go.AddComponent<PlayerSpeedEffector>();
        var shotPulse = go.AddComponent<TimePulseEffector>();
        SetString(shotPulse, "label", "Shot");
        go.AddComponent<ZombieProximityEffector>(); // optional: turn these two off in the Player prefab to compare
        go.AddComponent<MouseMoveEffector>();

        // Visuals live on children so the root keeps scale 1 (children are sized independently).
        var body = AddSprite(Child(go, "Body"), s.art.capsule, s.horde.bodySize, s.art.player, SortingOrders.Player); // same size as a zombie
        Set(hitbox, "blinkRenderer", body);
        var reticle = Child(go, "Reticle");
        AddSprite(reticle, s.art.circle, new Vector2(0.22f, 0.22f), new Color(1f, 1f, 1f, 0.55f), SortingOrders.Debug);

        var shooter = go.AddComponent<PlayerShooter>();
        Set(shooter, "settings", s.player);
        Set(shooter, "shotPrefab", shotPrefab);
        Set(shooter, "reticle", reticle.transform);
        Set(shooter, "shotPulse", shotPulse);
        WeaponSetup.AddToPlayer(go, s.art); // held weapon, thrown weapon, picker
        ItemSetup.AddToPlayer(go, s.player); // stats, items
        VisionConeSetup.AddToPlayer(go, s.art.square);
        return go;
    }

    static SpriteRenderer AddSprite(GameObject owner, Sprite sprite, Vector2 size, Color color, int order) =>
        EnvironmentPrefabBuilder.AddSprite(owner, sprite, size, color, order);

    // ---------- Helpers ----------

    static GameObject Child(GameObject parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    static void Wire(Component view, LevelGenerator level, EnvironmentPrefabs prefabs)
    {
        Set(view, "level", level);
        // Floor views call it "defaultPrefabs" (a floor's own look wins); the debug overlay just "prefabs".
        Set(view, new SerializedObject(view).FindProperty("defaultPrefabs") != null ? "defaultPrefabs" : "prefabs", prefabs);
    }

    static void Set(Object target, string property, Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(property);
        if (p == null)
        {
            Debug.LogError($"GameSceneBuilder: {target.GetType().Name} has no serialized field '{property}'.", target);
            return;
        }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Set(Object target, string property, float value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(property);
        if (p == null)
        {
            Debug.LogError($"GameSceneBuilder: {target.GetType().Name} has no serialized field '{property}'.", target);
            return;
        }
        p.floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetString(Object target, string property, string value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(property);
        if (p == null)
        {
            Debug.LogError($"GameSceneBuilder: {target.GetType().Name} has no serialized field '{property}'.", target);
            return;
        }
        p.stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static void AddToBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes.Where(x => File.Exists(x.path)).ToList();
        if (scenes.All(x => x.path != ScenePath))
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
