using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The player's numbers right now: the values set here, which are the ones without any item, plus every active <see cref="StatEffect"/>.
/// Player components read their numbers here instead of keeping their own. Flat changes come first, then percents.
/// </summary>
[DefaultExecutionOrder(-100)] // before anything reads a stat this frame
public class PlayerStats : MonoBehaviour
{
    static readonly int StatCount = Enum.GetValues(typeof(PlayerStat)).Length;

    [Header("Health")]
    [SerializeField, Min(1)] int maxHp = 3;
    [Tooltip("Most armor plates the player can wear. Each one takes a hit instead of HP.")]
    [SerializeField, Min(0)] int maxArmor = 3;
    [Tooltip("Real seconds without damage after a hit.")]
    [SerializeField, Min(0f)] float safeSecondsAfterHit = 1.5f;
    [Tooltip("Radius that zombies must touch to hurt, in cells. Keep it much smaller than the picture.")]
    [SerializeField, Min(0.01f)] float hitboxRadius = 0.08f;

    [Header("Vision")]
    [Tooltip("How well zombies outside the vision cone are seen: 0 = not at all, 100 = like all others. Upgrades raise it. " +
             "The cone itself is on the Player prefab (Vision Cone).")]
    [SerializeField, Range(0f, 100f)] float zombiesOutsideVision;

    [Header("Movement")]
    [Tooltip("Cells per real second.")]
    [SerializeField, Min(0.1f)] float moveSpeed = 6f;

    [Header("Picking up")]
    [Tooltip("How close (cells) a weapon or item must be. Desks block walking, so keep it above 0.8.")]
    [SerializeField, Min(0.1f)] float pickupReach = 1.1f;

    readonly List<StatEffect> changes = new();
    PlayerMonitor monitor;
    VisionCone vision;
    float[] values;

    public int MaxArmor => maxArmor;

    void Awake()
    {
        monitor = GetComponent<PlayerMonitor>();
        vision = GetComponent<VisionCone>();
    }

    public float Get(PlayerStat stat)
    {
        if (values == null) Recalculate();
        return values[(int)stat];
    }

    public void Add(StatEffect change)
    {
        changes.Add(change);
        Recalculate();
    }

    public void Remove(StatEffect change)
    {
        changes.Remove(change);
        Recalculate();
    }

    // Every frame: some changes grow with what the player does, and numbers edited while playing work at once.
    void Update() => Recalculate();

    void Recalculate()
    {
        values ??= new float[StatCount];
        for (int i = 0; i < StatCount; i++)
        {
            var stat = (PlayerStat)i;
            float value = BaseValue(stat), factor = 1f;
            foreach (var change in changes)
            {
                if (change.stat != stat) continue;
                float amount = change.AmountFor(monitor);
                if (change.unit == StatUnit.Percent) factor *= Mathf.Max(0f, 1f + amount / 100f);
                else value += amount;
            }
            values[i] = Mathf.Clamp(value * factor, Minimum(stat), Maximum(stat));
        }

        var time = TimeManager.Instance;
        if (time == null) return;
        time.StillFactor = values[(int)PlayerStat.TimeWhenStill];
        time.MovingFactor = values[(int)PlayerStat.TimeWhenMoving];
    }

    float BaseValue(PlayerStat stat) => stat switch
    {
        PlayerStat.MaxHp => maxHp,
        PlayerStat.MoveSpeed => moveSpeed,
        PlayerStat.HitboxRadius => hitboxRadius,
        PlayerStat.SafeSecondsAfterHit => safeSecondsAfterHit,
        PlayerStat.PickupReach => pickupReach,
        PlayerStat.ZombiesOutsideVision => zombiesOutsideVision,
        >= PlayerStat.VisionConeAngle and <= PlayerStat.ZombieMemory => vision != null ? vision.BaseValue(stat) : 0f,
        _ => 1f, // times are factors of the TimeManager's and the weapon's own numbers
    };

    /// <summary>No mix of items can go below this.</summary>
    static float Minimum(PlayerStat stat) => stat switch
    {
        PlayerStat.MaxHp => 1f,
        PlayerStat.MoveSpeed => 1f,
        PlayerStat.SafeSecondsAfterHit or PlayerStat.ShotTimePush or PlayerStat.ZombiesOutsideVision => 0f,
        PlayerStat.HitboxRadius => 0.01f,
        PlayerStat.VisionConeAngle or PlayerStat.VisionConeLength => 1f,
        PlayerStat.VisionCircleRadius or PlayerStat.VisionDarkness or PlayerStat.VisionBlur or PlayerStat.SightThroughWalls or PlayerStat.WallShadowFade or PlayerStat.ZombieMemory => 0f,
        _ => 0.05f,
    };

    /// <summary>No mix of items can go above this.</summary>
    static float Maximum(PlayerStat stat) => stat switch
    {
        PlayerStat.VisionConeAngle => 360f,
        PlayerStat.VisionDarkness => 1f,
        PlayerStat.VisionBlur => 3f,
        PlayerStat.SightThroughWalls => 100f,
        _ => float.MaxValue,
    };
}
