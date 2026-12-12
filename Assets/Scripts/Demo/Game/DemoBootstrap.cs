using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Builds the whole demo at runtime from one component: camera rig, 2D light, player, zombie template,
/// time controller, separation, floor view, run manager and HUD. All tuning lives in the fields below.
/// In Edit mode it can draw a preview of a generated floor in the Scene view (no Play needed).
/// </summary>
public class DemoBootstrap : MonoBehaviour
{
    [SerializeField] FloorConfig floor = new();
    [SerializeField] RunConfig run = new();
    [SerializeField] DirectorConfig director = new();
    [SerializeField] HordeTuning horde = new();
    [SerializeField] PlayerConfig player = new();
    [Tooltip("Patterns the director can pick from (cost / interest / density).")]
    [SerializeField] HordePattern[] patterns = HordeCatalog.CreateDefault();

    [Header("Editor Preview (Scene view, Edit mode)")]
    [SerializeField] bool showPreview = true;
    [SerializeField, Min(1)] int previewFloor = 3;
    [SerializeField] int previewSeed = 12345;

    GeneratedFloor preview;

    void Awake()
    {
        DemoArt.Load();
        Zombie.BaseColor = horde.zombieColor;

        // Camera.
        var cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = camGo.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = DemoArt.Outside;
        if (!cam.TryGetComponent(out CameraRig rig)) rig = cam.gameObject.AddComponent<CameraRig>();
        rig.Configure(floor.cameraMode, floor.followOrthoSize);

        // URP 2D sprites are lit: make sure there is a global light.
        if (FindAnyObjectByType<Light2D>() == null)
        {
            var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
        }

        // Zombies spawn hidden behind walls, so the pool must not despawn them right outside the view.
        BulletPool.Instance.BoundsMargin = 6f;

        var zombie = CreateZombieTemplate();
        var (movement, shooter) = CreatePlayer();

        gameObject.AddComponent<TimeSlowController>();
        var separation = gameObject.AddComponent<ZombieSeparation>();
        separation.MinDistance = horde.PitchAcross;
        separation.Area = new Rect(-8f, -8f, floor.width + 16f, floor.height + 16f);

        var view = new GameObject("Floor View").AddComponent<FloorView>();

        var runManager = gameObject.AddComponent<RunManager>();
        gameObject.AddComponent<DemoHUD>();
        runManager.Setup(floor, run, director, horde, patterns, movement, shooter, view, rig, zombie);
    }

    Bullet CreateZombieTemplate()
    {
        // Inactive template: the pool clones it, so it never runs itself.
        var template = new GameObject("Zombie Template");
        template.SetActive(false);
        template.transform.SetParent(transform, false);
        var sr = template.AddComponent<SpriteRenderer>();
        sr.sprite = DemoArt.Capsule;
        sr.color = horde.zombieColor;
        sr.sortingOrder = DemoArt.OrderZombie;
        DemoArt.SetSize(sr, horde.bodySize);
        var bullet = template.AddComponent<Bullet>();
        bullet.SetHitRadius(horde.HitRadius);
        template.AddComponent<Zombie>();
        return bullet;
    }

    (PlayerMovement, PlayerShooter) CreatePlayer()
    {
        var go = new GameObject("Player");
        go.transform.position = Vector3.zero;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = DemoArt.Capsule;
        sr.color = player.color;
        sr.sortingOrder = DemoArt.OrderPlayer;
        DemoArt.SetSize(sr, horde.bodySize); // same size as a zombie

        var movement = go.AddComponent<PlayerMovement>();
        go.AddComponent<PlayerHitbox>();
        go.AddComponent<PlayerGridCollider>().Radius = player.bodyRadius;
        var shooter = go.AddComponent<PlayerShooter>();
        shooter.Configure(player);
        return (movement, shooter);
    }

    // ---------- Edit-mode preview ----------

    void OnValidate() => preview = null;

    [ContextMenu("Preview: next seed")]
    void NextPreviewSeed()
    {
        previewSeed++;
        preview = null;
    }

    [ContextMenu("Preview: next floor")]
    void NextPreviewFloor()
    {
        previewFloor++;
        preview = null;
    }

    void OnDrawGizmos()
    {
        if (Application.isPlaying || !showPreview) return;
        preview ??= FloorPipeline.Generate(previewFloor, previewSeed, floor, run, director, patterns);
        FloorDebugGizmos.Draw(preview.Grid, preview.Danger, preview.Path, preview.Director);
    }
}
