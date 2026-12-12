using System;
using UnityEngine;

public enum CameraMode
{
    /// <summary>Whole floor on one screen, camera does not move.</summary>
    FixedFit,
    /// <summary>Camera follows the player, clamped to the floor. Use with wider floors.</summary>
    Follow,
}

[Serializable]
public class FloorConfig
{
    [Header("Size (cells, 1 cell = 1 unit)")]
    [Min(12)] public int width = 28;
    [Min(8)] public int height = 16;
    [Tooltip("Vertical strips the floor is split into. Density cap applies per zone.")]
    [Min(1)] public int zoneCount = 3;
    [Tooltip("Columns next to the entrance and exit kept free of obstacles and spawns.")]
    [Min(2)] public int padColumns = 4;

    [Header("Camera")]
    public CameraMode cameraMode = CameraMode.FixedFit;
    [Tooltip("Ortho size used in Follow mode.")]
    [Min(2f)] public float followOrthoSize = 6f;

    [Header("Spawns")]
    [Range(0f, 1f)] public float ventChance = 0.6f;

    [Header("Obstacles")]
    [Min(0)] public int deskClustersMin = 2;
    [Min(0)] public int deskClustersMax = 4;
    [Min(0)] public int interiorWallsMax = 2;
    [Min(0)] public int glassMin = 1;
    [Min(0)] public int glassMax = 3;

    [Header("Desks")]
    [Tooltip("Zombie hits before a desk breaks.")]
    [Min(1)] public int deskHp = 6;
    [Tooltip("How far (units) one zombie hit shoves a desk.")]
    [Min(0f)] public float deskShove = 0.06f;
}

[Serializable]
public class RunConfig
{
    [Min(1)] public int maxHp = 3;
    [Tooltip("Every Nth floor is a safe survivors floor. 0 = never.")]
    [Min(0)] public int safeEvery = 5;

    [Header("Budget (knapsack capacity)")]
    [Min(1)] public int baseBudget = 8;
    [Min(0)] public int budgetPerFloor = 3;
    [Min(1)] public int maxBudget = 60;

    [Header("Linger speed-up")]
    [Tooltip("Real seconds on a floor before emitters start speeding up.")]
    [Min(0f)] public float lingerGrace = 6f;
    [Tooltip("Real seconds to go from x1 to x2 fire rate.")]
    [Min(0.1f)] public float lingerRamp = 20f;
    [Min(1f)] public float lingerMax = 2.5f;

    [Header("Depth scaling")]
    [Min(0f)] public float speedPerFloor = 0.015f;
    [Min(1f)] public float maxSpeedMultiplier = 1.4f;

    [Header("Path validation")]
    [Tooltip("Cells within this distance of an active spawn mouth count as unsafe for the BFS.")]
    [Min(0f)] public float dangerRadius = 1.6f;
    [Min(1)] public int maxAttempts = 25;

    [Header("Transitions (real seconds)")]
    [Min(0f)] public float descendDelay = 0.9f;
    [Min(0f)] public float deathDelay = 1.8f;
}

[Serializable]
public class DirectorConfig
{
    [Tooltip("Max total pattern density per zone (keeps every zone fair).")]
    [Min(1)] public int zoneDensityCap = 5;
    [Tooltip("How many copies of one pattern the director may pick.")]
    [Min(1)] public int maxCopies = 3;
    [Tooltip("Each extra copy of a pattern is worth this fraction of the previous one (variety reward).")]
    [Range(0f, 1f)] public float repeatDecay = 0.5f;
    [Tooltip("Random +/- fraction on interest so every floor differs.")]
    [Range(0f, 1f)] public float interestJitter = 0.25f;
}

[Serializable]
public class HordeTuning
{
    [Tooltip("Zombie AND player body size (width, length). They are the same size.")]
    public Vector2 bodySize = new(0.45f, 0.6f);
    [Tooltip("Minimum empty space between two zombies.")]
    [Min(0f)] public float gap = 0.15f;
    [Tooltip("Base zombie speed (units / game second). Patterns scale this.")]
    [Min(0.1f)] public float baseSpeed = 2.4f;
    [Tooltip("Width of the opening in Wall-with-gap rows.")]
    [Min(0.5f)] public float wallGapWidth = 1.5f;
    public Color zombieColor = new(0.47f, 0.78f, 0.32f);

    /// <summary>Center distance between zombies following each other.</summary>
    public float PitchAlong => Mathf.Max(bodySize.y + gap, PitchAcross);
    /// <summary>
    /// Minimum center distance between any two zombies (average body extent + gap).
    /// Used for side-by-side spacing and by <see cref="ZombieSeparation"/>.
    /// </summary>
    public float PitchAcross => (bodySize.x + bodySize.y) * 0.5f + gap;
    /// <summary>Hit radius against the player.</summary>
    public float HitRadius => bodySize.x * 0.42f;
}

[Serializable]
public class PlayerConfig
{
    public Color color = new(0.35f, 0.62f, 1f);
    [Tooltip("Collision radius against walls, glass and desks.")]
    [Min(0.05f)] public float bodyRadius = 0.22f;

    [Header("Shooting")]
    [Min(0)] public int maxAmmo = 6;
    [Tooltip("Zombies one shot can kill before it stops.")]
    [Min(1)] public int pierce = 3;
    [Min(1f)] public float shotSpeed = 22f;
    [Tooltip("Real seconds between shots.")]
    [Min(0f)] public float shotCooldown = 0.2f;
}
