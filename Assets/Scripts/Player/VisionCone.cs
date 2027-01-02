using UnityEngine;

/// <summary>
/// The player only sees clearly in a small circle around them and in a long cone where they aim; the rest is dimmed, blurred and
/// zombies there are hidden. The cone is a trapezoid: it starts as wide as the circle and opens from there (from 180 degrees on it is a
/// plain cone from the player). Walls block the cone, not the circle. <see cref="PlayerStat.ZombiesOutsideVision"/> (upgrades) shows them little by little.
/// Turn the component on or off on the Player prefab. All numbers can be changed while playing, and by items (<see cref="PlayerStat"/>).
/// </summary>
[RequireComponent(typeof(PlayerShooter), typeof(PlayerStats))]
public class VisionCone : MonoBehaviour
{
    static readonly int DarknessId = Shader.PropertyToID("_Darkness"), EyeAndAimId = Shader.PropertyToID("_EyeAndAim"),
        ConeId = Shader.PropertyToID("_Cone"), CircleId = Shader.PropertyToID("_Circle"),
        WallsId = Shader.PropertyToID("_Walls"), NearnessId = Shader.PropertyToID("_WallNearness");

    [Tooltip("Child that covers the screen. Its sorting order decides what gets dark: everything drawn below it.")]
    [SerializeField] SpriteRenderer darknessRenderer;

    [Header("Cone")]
    [Tooltip("How much its two sides open, in degrees between them. It starts as wide as the circle. From 180 on it is a plain cone from the player.")]
    [SerializeField, Range(10f, 360f)] float coneAngle = 100f;
    [Tooltip("How far in front of the player it reaches, in cells.")]
    [SerializeField, Min(1f)] float coneLength = 18f;
    [Tooltip("Degrees over which its sides fade.")]
    [SerializeField, Range(0.1f, 45f)] float sideFade = 8f;
    [Tooltip("Cells over which its far end fades, measured along the aim.")]
    [SerializeField, Min(0.01f)] float endFade = 4f;
    [Tooltip("The cone stops at walls and leaves a shadow behind them. Glass and desks do not block it.")]
    [SerializeField] bool wallsBlockSight = true;
    [Tooltip("Degrees over which the edge of a wall's shadow softens.")]
    [SerializeField, Range(0f, 10f)] float wallShadowFade = 2f;

    [Header("Circle")]
    [Tooltip("Always clear around the player, also behind, in cells. The cone starts as wide as this circle, so a bigger one widens it too.")]
    [SerializeField, Min(0f)] float circleRadius = 2.5f;
    [Tooltip("Cells over which its edge fades. The start of the cone fades in over the same distance.")]
    [SerializeField, Min(0.01f)] float circleFade = 0.8f;

    [Header("Darkness")]
    [Tooltip("How dark the floor is outside the cone and the circle. Zombies there are hidden separately (Player Stats > Vision).")]
    [SerializeField, Range(0f, 1f)] float darkness = 0.75f;
    [SerializeField] Color darknessColor = new(0.02f, 0.02f, 0.05f);
    [Tooltip("How blurred the floor and the furniture are outside, in cells. 0 = sharp.")]
    [SerializeField, Range(0f, 3f)] float blur = 1.2f;

    [Header("Memory")]
    [Tooltip("A zombie that was seen and left the cone fades out over this many game seconds (longer while time is slow). 0 = gone at once.")]
    [SerializeField, Min(0f)] float zombieMemory = 2f;

    [Header("Easier")]
    [Tooltip("On = zombies outside are seen dimly from the start, without an upgrade. V switches it while playing (DevHotkeys).")]
    [SerializeField] bool dimZombiesOutside;
    [Tooltip("How well they are seen then: 0 = not at all, 100 = fully. Upgrades that show more still count.")]
    [SerializeField, Range(0f, 100f)] float dimZombiesVisibility = 35f;

    /// <summary>Zombies outside are seen dimly also without an upgrade.</summary>
    public bool DimZombiesOutside { get => dimZombiesOutside; set => dimZombiesOutside = value; }

    /// <summary>How well zombies outside are seen (0..1) when upgrades give <paramref name="fromUpgrades"/> out of 100.</summary>
    public float OutsideVisibility(float fromUpgrades) => Mathf.Clamp01(Mathf.Max(fromUpgrades, dimZombiesOutside ? dimZombiesVisibility : 0f) / 100f);

    /// <summary>The color laid over the floor outside, alpha = how strong.</summary>
    public Color Darkness => new(darknessColor.r, darknessColor.g, darknessColor.b, Now(PlayerStat.VisionDarkness));

    /// <summary>How far the floor outside is smeared, in cells.</summary>
    public float Blur => Now(PlayerStat.VisionBlur);

    /// <summary>A number as set here, before items change it.</summary>
    public float BaseValue(PlayerStat stat) => stat switch
    {
        PlayerStat.VisionConeAngle => coneAngle,
        PlayerStat.VisionConeLength => coneLength,
        PlayerStat.VisionSideFade => sideFade,
        PlayerStat.VisionEndFade => endFade,
        PlayerStat.VisionCircleRadius => circleRadius,
        PlayerStat.VisionCircleFade => circleFade,
        PlayerStat.VisionDarkness => darkness,
        PlayerStat.VisionBlur => blur,
        PlayerStat.SightThroughWalls => wallsBlockSight ? 0f : 100f,
        PlayerStat.WallShadowFade => wallShadowFade,
        PlayerStat.ZombieMemory => zombieMemory,
        _ => 0f,
    };

    /// <summary>With the player's items while playing, as set here in the editor.</summary>
    float Now(PlayerStat stat) => stats != null ? stats.Get(stat) : BaseValue(stat);

    float SideFade => Now(PlayerStat.VisionSideFade);

    /// <summary>The sides fade this many degrees inwards and outwards. Never past the middle of a very narrow cone.</summary>
    float HalfSideFade => Mathf.Min(SideFade * 0.5f, HalfAngle);

    /// <summary>Half the angle between the sides in degrees. A full circle goes past its soft edge, so no seam is left behind the player.</summary>
    float HalfAngle
    {
        get
        {
            float angle = Now(PlayerStat.VisionConeAngle);
            return angle >= 360f ? 181f + SideFade : angle * 0.5f;
        }
    }

    /// <summary>Below this half angle the cone is a trapezoid, from it on a plain cone with a round end.</summary>
    const float WidestTrapezoid = 90f;

    bool IsTrapezoid => HalfAngle < WidestTrapezoid;

    /// <summary>The sides of the trapezoid meet this far behind the eye, so beside the eye they are as far apart as the circle is wide.</summary>
    float ApexBehindEye => IsTrapezoid ? Now(PlayerStat.VisionCircleRadius) / Mathf.Tan(HalfAngle * Mathf.Deg2Rad) : 0f;

    /// <summary>Cells in front of the eye over which the trapezoid fades in, inside the circle. 0 = a plain cone, which has no short side.</summary>
    float ShortSideFade => IsTrapezoid ? Mathf.Max(0.001f, Mathf.Min(Now(PlayerStat.VisionCircleFade), Now(PlayerStat.VisionCircleRadius))) : 0f;

    /// <summary>How much a wall hides: 1 = everything behind it, 0 = nothing.</summary>
    float WallBlocking => 1f - Now(PlayerStat.SightThroughWalls) / 100f;

    PlayerShooter shooter;
    PlayerStats stats;
    MaterialPropertyBlock block;
    readonly SightReach sight = new();

    void Awake()
    {
        shooter = GetComponent<PlayerShooter>();
        stats = GetComponent<PlayerStats>();
        block = new MaterialPropertyBlock();
    }

    void OnEnable() => Show(true);

    void OnDisable()
    {
        Show(false);
        foreach (var zombie in Zombie.All) zombie.SetVisibility(1f);
    }

    void Show(bool visible)
    {
        if (darknessRenderer != null) darknessRenderer.enabled = visible;
    }

    void LateUpdate() // after the player moved and aimed
    {
        Vector2 eye = transform.position, aim = shooter.AimDirection;
        sight.Trace(CurrentFloor.Grid, eye);
        ShowZombies(eye, aim);
        if (darknessRenderer == null) return;
        darknessRenderer.GetPropertyBlock(block);
        block.SetColor(DarknessId, Darkness);
        block.SetVector(EyeAndAimId, new Vector4(eye.x, eye.y, aim.x, aim.y));
        block.SetVector(ConeId, new Vector4(HalfAngle * Mathf.Deg2Rad, HalfSideFade * Mathf.Deg2Rad, Now(PlayerStat.VisionConeLength), Now(PlayerStat.VisionEndFade)));
        block.SetVector(CircleId, new Vector4(Now(PlayerStat.VisionCircleRadius), Now(PlayerStat.VisionCircleFade), ApexBehindEye, ShortSideFade));
        block.SetVector(WallsId, new Vector4(WallBlocking, Now(PlayerStat.WallShadowFade) * Mathf.Deg2Rad, Blur));
        block.SetVectorArray(NearnessId, sight.Nearness);
        darknessRenderer.SetPropertyBlock(block);
    }

    /// <summary>The outline of the cone and the circle in the Scene view, also when the game is not running.</summary>
    void OnDrawGizmosSelected()
    {
        Vector3 eye = transform.position;
        Vector2 aim = Application.isPlaying && shooter != null ? shooter.AimDirection : Vector2.right;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(eye, Now(PlayerStat.VisionCircleRadius));

        float corner = FarCornerAngle, start = IsTrapezoid ? 90f : corner; // the short side is at right angles to the aim
        Vector3 last = eye;
        DrawOutline(-start, -corner); // the first line is half of the short side, or one side of a plain cone
        DrawOutline(-corner, corner);
        DrawOutline(corner, start);
        Gizmos.DrawLine(last, eye);

        void DrawOutline(float from, float to)
        {
            const int segments = 40;
            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.Lerp(from, to, (float)i / segments);
                Vector3 direction = Quaternion.Euler(0f, 0f, angle) * (Vector3)aim;
                float reach = OutlineDistance(Mathf.Abs(angle), corner);
                if (Application.isPlaying && WallBlocking > 0f) reach = Mathf.Min(reach, sight.DistanceAt(direction));
                Vector3 next = eye + direction * reach;
                Gizmos.DrawLine(last, next);
                last = next;
            }
        }
    }

    /// <summary>Degrees between the aim and a far corner, seen from the eye.</summary>
    float FarCornerAngle
    {
        get
        {
            if (!IsTrapezoid) return Mathf.Min(HalfAngle, 180f);
            float length = Now(PlayerStat.VisionConeLength);
            float halfWidth = Now(PlayerStat.VisionCircleRadius) + length * Mathf.Tan(HalfAngle * Mathf.Deg2Rad);
            return Mathf.Atan2(halfWidth, length) * Mathf.Rad2Deg;
        }
    }

    /// <summary>From the eye to the outline, without walls, <paramref name="angle"/> degrees away from the aim.</summary>
    float OutlineDistance(float angle, float corner)
    {
        const float rounding = 0.001f;
        float length = Now(PlayerStat.VisionConeLength);
        if (!IsTrapezoid) return length;
        float along = Mathf.Cos(angle * Mathf.Deg2Rad), across = Mathf.Sin(angle * Mathf.Deg2Rad);
        return angle <= corner + rounding
            ? length / along
            : Now(PlayerStat.VisionCircleRadius) / (across - along * Mathf.Tan(HalfAngle * Mathf.Deg2Rad));
    }

    void ShowZombies(Vector2 eye, Vector2 aim)
    {
        float outside = OutsideVisibility(stats.Get(PlayerStat.ZombiesOutsideVision));
        var zombies = Zombie.All;
        for (int i = 0; i < zombies.Count; i++)
        {
            var zombie = zombies[i];
            float inSight = Mathf.Lerp(outside, 1f, Clearness((Vector2)zombie.transform.position - eye, aim, sight));
            zombie.SetVisibility(Remember(zombie.Visibility, inSight, Time.deltaTime));
        }
    }

    /// <summary>A zombie appears at once, and fades out slowly after it was seen.</summary>
    public float Remember(float before, float inSight, float gameSeconds)
    {
        float memory = Now(PlayerStat.ZombieMemory);
        return memory <= 0f ? inSight : Mathf.Max(inSight, before - gameSeconds / memory);
    }

    /// <summary>1 = inside the cone or the circle, 0 = outside, between them on the soft edges. Same shape as VisionCone.shader.</summary>
    /// <param name="walls">What the eye can reach, already traced from where it stands.</param>
    public float Clearness(Vector2 offset, Vector2 aim, SightReach walls)
    {
        float distance = offset.magnitude, along = Vector2.Dot(aim, offset);
        float halfAngle = HalfAngle, halfFade = HalfSideFade, shortSideFade = ShortSideFade, blocking = WallBlocking;
        float coneLength = Now(PlayerStat.VisionConeLength), circleRadius = Now(PlayerStat.VisionCircleRadius);
        float cone = (1f - SmoothStep(halfAngle - halfFade, halfAngle + halfFade, Vector2.Angle(aim, offset + aim * ApexBehindEye)))
                   * (1f - SmoothStep(coneLength - Now(PlayerStat.VisionEndFade), coneLength, shortSideFade > 0f ? along : distance));
        if (shortSideFade > 0f) cone *= SmoothStep(0f, shortSideFade, along);
        if (blocking > 0f && cone > 0f) cone *= Mathf.Lerp(1f, walls.Openness(offset, Now(PlayerStat.WallShadowFade)), blocking);
        float circle = 1f - SmoothStep(circleRadius - Now(PlayerStat.VisionCircleFade), circleRadius, distance);
        return Mathf.Max(cone, circle);
    }

    static float SmoothStep(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
}
