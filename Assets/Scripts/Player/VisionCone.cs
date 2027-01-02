using UnityEngine;

/// <summary>
/// The player only sees clearly in a small circle around them and in a long cone where they aim; the rest is dimmed, blurred and
/// zombies there are hidden. The cone is a trapezoid: a near end close to the player, a far end, and two sides that open between them (from
/// 180 degrees on it is a plain cone from the player). Walls block the cone, not the circle. <see cref="PlayerStat.ZombiesOutsideVision"/> (upgrades) shows them little by little.
/// Turn the component on or off on the Player prefab. All numbers can be changed while playing, and by items (<see cref="PlayerStat"/>).
/// </summary>
[RequireComponent(typeof(PlayerShooter), typeof(PlayerStats))]
public class VisionCone : MonoBehaviour
{
    static readonly int DarknessId = Shader.PropertyToID("_Darkness"), EyeAndAimId = Shader.PropertyToID("_EyeAndAim"),
        ConeId = Shader.PropertyToID("_Cone"), CircleId = Shader.PropertyToID("_Circle"), NearEndId = Shader.PropertyToID("_NearEnd"),
        WallsId = Shader.PropertyToID("_Walls"), NearnessId = Shader.PropertyToID("_WallNearness");

    [Tooltip("Child that covers the screen. Its sorting order decides what gets dark: everything drawn below it.")]
    [SerializeField] SpriteRenderer darknessRenderer;

    [Header("Cone: near end (at the player)")]
    [Tooltip("How wide the cone is at its near end, in cells from side to side. 0 = the sides start from a point.")]
    [SerializeField, Range(0f, 10f)] float nearWidth = 2.5f;
    [Tooltip("How far in front of the player the near end lies, in cells. 0 = right at the player.")]
    [SerializeField, Range(0f, 10f)] float nearDistance = 0.5f;
    [Tooltip("Cells before the near end over which the cone fades in. From the near end on it is fully clear. 0 = a sharp edge.")]
    [SerializeField, Range(0f, 5f)] float nearFade = 0.5f;

    [Header("Cone: far end")]
    [Tooltip("How much the cone opens from the near end to the far end, in degrees between its sides. More = a wider far end. " +
             "From 180 on it is a plain cone from the player, without a near end.")]
    [SerializeField, Range(10f, 360f)] float coneAngle = 100f;
    [Tooltip("How far in front of the player the far end lies, in cells.")]
    [SerializeField, Min(1f)] float coneLength = 18f;
    [Tooltip("Cells before the far end over which the cone fades out.")]
    [SerializeField, Min(0.01f)] float endFade = 4f;

    [Header("Cone: sides and walls")]
    [Tooltip("Degrees over which its sides fade.")]
    [SerializeField, Range(0.1f, 45f)] float sideFade = 8f;
    [Tooltip("The cone stops at walls and leaves a shadow behind them. Glass and desks do not block it.")]
    [SerializeField] bool wallsBlockSight = true;
    [Tooltip("Degrees over which the edge of a wall's shadow softens.")]
    [SerializeField, Range(0f, 10f)] float wallShadowFade = 2f;

    [Header("Circle")]
    [Tooltip("Always clear around the player, also behind, in cells.")]
    [SerializeField, Min(0f)] float circleRadius = 2.5f;
    [Tooltip("Cells over which its edge fades.")]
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

    /// <summary>The sides of the trapezoid meet this far behind the eye, or in front of it when negative.</summary>
    float ApexBehindEye => IsTrapezoid ? nearWidth * 0.5f / Mathf.Tan(HalfAngle * Mathf.Deg2Rad) - nearDistance : 0f;

    /// <summary>Where the near end starts to fade in, in cells in front of the eye. Always a little before the near end, so no fade is no division by zero.</summary>
    float NearFadeStart => nearDistance - Mathf.Max(0.001f, nearFade);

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
        block.SetVector(CircleId, new Vector4(Now(PlayerStat.VisionCircleRadius), Now(PlayerStat.VisionCircleFade)));
        block.SetVector(NearEndId, new Vector4(ApexBehindEye, NearFadeStart, nearDistance, IsTrapezoid ? 1f : 0f));
        block.SetVector(WallsId, new Vector4(WallBlocking, Now(PlayerStat.WallShadowFade) * Mathf.Deg2Rad, Blur));
        block.SetVectorArray(NearnessId, sight.Nearness);
        darknessRenderer.SetPropertyBlock(block);
    }

    /// <summary>The outline of the cone and the circle in the Scene view, also when the game is not running.</summary>
    void OnDrawGizmosSelected()
    {
        Vector2 aim = Application.isPlaying && shooter != null ? shooter.AimDirection : Vector2.right;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, Now(PlayerStat.VisionCircleRadius));
        if (IsTrapezoid) DrawTrapezoid(aim);
        else DrawPlainCone(aim);
    }

    void DrawTrapezoid(Vector2 aim)
    {
        float farDistance = Mathf.Max(nearDistance, Now(PlayerStat.VisionConeLength)), nearHalf = nearWidth * 0.5f;
        float farHalf = nearHalf + (farDistance - nearDistance) * Mathf.Tan(HalfAngle * Mathf.Deg2Rad);
        Vector2 left = Vector2.Perpendicular(aim), near = aim * nearDistance, far = aim * farDistance;
        DrawEdge(near + left * nearHalf, far + left * farHalf);
        DrawEdge(far + left * farHalf, far - left * farHalf);
        DrawEdge(far - left * farHalf, near - left * nearHalf);
        DrawEdge(near - left * nearHalf, near + left * nearHalf);
    }

    void DrawPlainCone(Vector2 aim)
    {
        const int segments = 40;
        float halfAngle = Mathf.Min(HalfAngle, 180f);
        Vector2 last = Vector2.zero;
        for (int i = 0; i <= segments; i++)
        {
            float angle = Mathf.Lerp(-halfAngle, halfAngle, (float)i / segments);
            Vector2 next = Quaternion.Euler(0f, 0f, angle) * (Vector3)aim * Now(PlayerStat.VisionConeLength);
            next = StoppedByWalls(next);
            DrawFromEye(last, next); // the first line is one side of the cone
            last = next;
        }
        DrawFromEye(last, Vector2.zero);
    }

    /// <summary>One edge of the trapezoid, in small steps because walls can stop any part of it.</summary>
    void DrawEdge(Vector2 from, Vector2 to)
    {
        const int segments = 100;
        Vector2 last = StoppedByWalls(from);
        for (int i = 1; i <= segments; i++)
        {
            Vector2 next = StoppedByWalls(Vector2.Lerp(from, to, (float)i / segments));
            DrawFromEye(last, next);
            last = next;
        }
    }

    /// <summary>The same point seen from the eye, or the wall in front of it. Walls are known only while playing.</summary>
    Vector2 StoppedByWalls(Vector2 offset) =>
        Application.isPlaying && WallBlocking > 0f ? Vector2.ClampMagnitude(offset, sight.DistanceAt(offset)) : offset;

    void DrawFromEye(Vector2 from, Vector2 to) => Gizmos.DrawLine(transform.position + (Vector3)from, transform.position + (Vector3)to);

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
        float distance = offset.magnitude, along = Vector2.Dot(aim, offset), apexBehindEye = ApexBehindEye;
        float halfAngle = HalfAngle, halfFade = HalfSideFade, blocking = WallBlocking;
        float coneLength = Now(PlayerStat.VisionConeLength), circleRadius = Now(PlayerStat.VisionCircleRadius);
        bool trapezoid = IsTrapezoid, behindApex = trapezoid && along + apexBehindEye <= 0f;
        float angle = behindApex ? 180f : Vector2.Angle(aim, offset + aim * apexBehindEye);
        float cone = (1f - SmoothStep(halfAngle - halfFade, halfAngle + halfFade, angle))
                   * (1f - SmoothStep(coneLength - Now(PlayerStat.VisionEndFade), coneLength, trapezoid ? along : distance));
        if (trapezoid) cone *= SmoothStep(NearFadeStart, nearDistance, along);
        if (blocking > 0f && cone > 0f) cone *= Mathf.Lerp(1f, walls.Openness(offset, Now(PlayerStat.WallShadowFade)), blocking);
        float circle = 1f - SmoothStep(circleRadius - Now(PlayerStat.VisionCircleFade), circleRadius, distance);
        return Mathf.Max(cone, circle);
    }

    static float SmoothStep(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
}
