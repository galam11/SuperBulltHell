using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Rules shared by every tower: path validation and transition times. Difficulty lives in <see cref="TowerRules"/>.</summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Settings/Run", fileName = "RunSettings")]
public class RunSettings : ScriptableObject
{
    [Tooltip("Every Nth floor is the safe floor below. 0 = never. Only for a tower without sections (a section can hold a special floor).")]
    [FormerlySerializedAs("safeEvery")]
    [Min(0)] public int safeFloorEvery = 5;
    public SpecialFloor safeFloor;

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

    /// <summary>For a tower without sections: the special floor at this number, or null.</summary>
    public SpecialFloor SpecialFloorAt(int floor) => safeFloorEvery > 0 && floor % safeFloorEvery == 0 ? safeFloor : null;
}
