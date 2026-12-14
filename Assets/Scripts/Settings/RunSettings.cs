using UnityEngine;

/// <summary>Progression rules for a run: budget curve, safe floors, difficulty ramps, validation and transitions.</summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Settings/Run", fileName = "RunSettings")]
public class RunSettings : ScriptableObject
{
    [Tooltip("Every Nth floor is a safe survivors floor. 0 = never. Only without a tower (a tower uses FloorSettings.safeFloor).")]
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
    [Tooltip("Seconds the ESCAPED banner shows after clearing the tower's last floor, before a new run.")]
    [Min(0f)] public float winDelay = 3.5f;

    public int BudgetFor(int floor) => Mathf.Min(maxBudget, baseBudget + budgetPerFloor * Mathf.Max(0, floor - 1));

    public bool IsSafeFloor(int floor) => safeEvery > 0 && floor % safeEvery == 0;

    public float SpeedMultiplierFor(int floor) => Mathf.Min(maxSpeedMultiplier, 1f + speedPerFloor * Mathf.Max(0, floor - 1));

    public float LingerMultiplier(float secondsOnFloor) =>
        Mathf.Min(lingerMax, 1f + Mathf.Max(0f, secondsOnFloor - lingerGrace) / lingerRamp);
}
