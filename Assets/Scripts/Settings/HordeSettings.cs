using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Zombie body and movement tuning. The player prefab uses the same body size.</summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Settings/Horde", fileName = "HordeSettings")]
public class HordeSettings : ScriptableObject
{
    [Tooltip("Zombie AND player body size (width, length). They are the same size.")]
    public Vector2 bodySize = new(0.45f, 0.6f);
    [Tooltip("Minimum empty space between two zombies.")]
    [FormerlySerializedAs("gap")]
    [Min(0f)] public float zombieGap = 0.15f;
    [Tooltip("Base zombie speed (units / game second). Patterns scale this.")]
    [Min(0.1f)] public float baseSpeed = 2.4f;
    [Tooltip("Width of the openings in marching rows (a pattern step can set its own).")]
    [Min(0.5f)] public float wallGapWidth = 1.5f;
    [Tooltip("Marching rows: all zombies leave the door as one point; they are a full straight line after walking this far.")]
    [Min(0.3f)] public float rowOpenDistance = 2f;
    [Tooltip("Game seconds before a new floor's emitters start (random in range).")]
    public Vector2 startDelay = new(0.4f, 1.2f);

    /// <summary>Minimum center distance between any two zombies (average body extent + zombieGap).</summary>
    public float PitchAcross => (bodySize.x + bodySize.y) * 0.5f + zombieGap;
    /// <summary>Center distance between zombies following each other in a stream.</summary>
    public float PitchAlong => Mathf.Max(bodySize.y + zombieGap, PitchAcross);
    /// <summary>Hit radius against the player.</summary>
    public float HitRadius => bodySize.x * 0.42f;
}
