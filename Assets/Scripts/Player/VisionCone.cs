using UnityEngine;

/// <summary>
/// The player only sees clearly in a small circle around them and in a long cone where they aim; the rest is dimmed and
/// zombies there are hidden. <see cref="PlayerStat.ZombiesOutsideVision"/> (upgrades) shows them little by little.
/// Turn the component on or off on the Player prefab. All numbers can be changed while playing.
/// </summary>
[RequireComponent(typeof(PlayerShooter), typeof(PlayerStats))]
public class VisionCone : MonoBehaviour
{
    static readonly int DarknessId = Shader.PropertyToID("_Darkness"), EyeAndAimId = Shader.PropertyToID("_EyeAndAim"),
        ConeId = Shader.PropertyToID("_Cone"), CircleId = Shader.PropertyToID("_Circle");

    [Tooltip("Child that covers the screen. Its sorting order decides what gets dark: everything drawn below it.")]
    [SerializeField] SpriteRenderer darknessRenderer;

    [Header("Cone")]
    [Tooltip("Full width of the cone in degrees.")]
    [SerializeField, Range(10f, 360f)] float coneAngle = 100f;
    [Tooltip("How far it reaches, in cells.")]
    [SerializeField, Min(1f)] float coneLength = 18f;
    [Tooltip("Degrees over which its sides fade.")]
    [SerializeField, Range(0.1f, 45f)] float sideFade = 8f;
    [Tooltip("Cells over which its far end fades.")]
    [SerializeField, Min(0.01f)] float endFade = 4f;

    [Header("Circle")]
    [Tooltip("Always clear around the player, also behind, in cells.")]
    [SerializeField, Min(0f)] float circleRadius = 2.5f;
    [Tooltip("Cells over which its edge fades.")]
    [SerializeField, Min(0.01f)] float circleFade = 0.8f;

    [Header("Darkness")]
    [Tooltip("How dark the floor is outside the cone and the circle. Zombies there are hidden separately (Player Settings > Vision).")]
    [SerializeField, Range(0f, 1f)] float darkness = 0.6f;
    [SerializeField] Color darknessColor = new(0.02f, 0.02f, 0.05f);

    /// <summary>The color laid over the floor outside, alpha = how strong.</summary>
    public Color Darkness => new(darknessColor.r, darknessColor.g, darknessColor.b, darkness);

    PlayerShooter shooter;
    PlayerStats stats;
    MaterialPropertyBlock block;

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
        ShowZombies(eye, aim);
        if (darknessRenderer == null) return;
        darknessRenderer.GetPropertyBlock(block);
        block.SetColor(DarknessId, Darkness);
        block.SetVector(EyeAndAimId, new Vector4(eye.x, eye.y, aim.x, aim.y));
        block.SetVector(ConeId, new Vector4(coneAngle * 0.5f * Mathf.Deg2Rad, sideFade * 0.5f * Mathf.Deg2Rad, coneLength, endFade));
        block.SetVector(CircleId, new Vector4(circleRadius, circleFade));
        darknessRenderer.SetPropertyBlock(block);
    }

    /// <summary>The outline of the cone and the circle in the Scene view, also when the game is not running.</summary>
    void OnDrawGizmosSelected()
    {
        const int segments = 40;
        Vector3 eye = transform.position;
        Vector2 aim = Application.isPlaying && shooter != null ? shooter.AimDirection : Vector2.right;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(eye, circleRadius);

        Vector3 last = eye;
        for (int i = 0; i <= segments; i++)
        {
            float angle = coneAngle * ((float)i / segments - 0.5f);
            Vector3 next = eye + Quaternion.Euler(0f, 0f, angle) * (Vector3)aim * coneLength;
            Gizmos.DrawLine(last, next); // the first line is one side of the cone
            last = next;
        }
        Gizmos.DrawLine(last, eye);
    }

    void ShowZombies(Vector2 eye, Vector2 aim)
    {
        float outside = Mathf.Clamp01(stats.Get(PlayerStat.ZombiesOutsideVision) / 100f);
        var zombies = Zombie.All;
        for (int i = 0; i < zombies.Count; i++)
            zombies[i].SetVisibility(Mathf.Lerp(outside, 1f, Clearness((Vector2)zombies[i].transform.position - eye, aim)));
    }

    /// <summary>1 = inside the cone or the circle, 0 = outside, between them on the soft edges. Same shape as VisionCone.shader.</summary>
    public float Clearness(Vector2 offset, Vector2 aim)
    {
        float distance = offset.magnitude;
        float halfAngle = coneAngle * 0.5f, halfFade = sideFade * 0.5f;
        float cone = (1f - SmoothStep(halfAngle - halfFade, halfAngle + halfFade, Vector2.Angle(aim, offset)))
                   * (1f - SmoothStep(coneLength - endFade, coneLength, distance));
        float circle = 1f - SmoothStep(circleRadius - circleFade, circleRadius, distance);
        return Mathf.Max(cone, circle);
    }

    static float SmoothStep(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
}
