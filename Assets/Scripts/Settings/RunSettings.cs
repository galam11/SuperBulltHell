using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Progression rules for a run: budget curve, safe floors, difficulty ramps, validation and transitions.</summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Settings/Run", fileName = "RunSettings")]
public class RunSettings : ScriptableObject
{
    [Tooltip("Every Nth floor is a safe survivors floor. 0 = never. Only without a tower (a tower uses FloorSettings.safeFloor).")]
    [FormerlySerializedAs("safeEvery")]
    [Min(0)] public int safeFloorEvery = 5;

    [Header("Budget (knapsack capacity)")]
    [Min(1)] public int baseBudget = 8;
    [Min(0)] public int budgetPerFloor = 3;
    [Min(1)] public int maxBudget = 60;

    [Header("Linger speed-up")]
    [Tooltip("Real seconds on a floor before emitters start speeding up.")]
    [Min(0f)] public float lingerGrace = 6f;
    [Tooltip("Real seconds to go from x1 to x2 fire rate.")]
    [Min(0.1f)] public float lingerRamp = 20f;
    [FormerlySerializedAs("lingerMax")]
    [Min(1f)] public float lingerMaxMultiplier = 2.5f;

    [Header("Depth scaling")]
    [FormerlySerializedAs("speedPerFloor")]
    [Min(0f)] public float zombieSpeedPerFloor = 0.015f;
    [FormerlySerializedAs("maxSpeedMultiplier")]
    [Min(1f)] public float maxZombieSpeedMultiplier = 1.4f;

    [Header("Path validation")]
    [Tooltip("Cells within this distance of an active spawn mouth count as unsafe for the BFS.")]
    [Min(0f)] public float dangerRadius = 1.6f;
    [FormerlySerializedAs("maxAttempts")]
    [Min(1)] public int maxGenerateAttempts = 25;

    [Header("Transitions (real seconds)")]
    [Min(0f)] public float descendDelay = 0.9f;
    [Min(0f)] public float deathDelay = 1.8f;
    [Tooltip("Seconds the ESCAPED banner shows after clearing the tower's last floor, before a new run.")]
    [Min(0f)] public float winDelay = 3.5f;

    public int BudgetFor(int floor) => Mathf.Min(maxBudget, baseBudget + budgetPerFloor * Mathf.Max(0, floor - 1));

    public bool IsSafeFloor(int floor) => safeFloorEvery > 0 && floor % safeFloorEvery == 0;

    public float SpeedMultiplierFor(int floor) => Mathf.Min(maxZombieSpeedMultiplier, 1f + zombieSpeedPerFloor * Mathf.Max(0, floor - 1));

    public float LingerMultiplier(float secondsOnFloor) =>
        Mathf.Min(lingerMaxMultiplier, 1f + Mathf.Max(0f, secondsOnFloor - lingerGrace) / lingerRamp);
}
