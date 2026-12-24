using System;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Generates floors of a <see cref="TowerAsset"/>: each floor comes from its section's template, or is a
/// <see cref="SpecialFloor"/>. A tower without sections is endless and uses <see cref="fallbackFloorSettings"/> for every floor. Runs the PCG pipeline,
/// makes the result the <see cref="CurrentFloor"/> and announces it with <see cref="Generated"/>.
/// It does not draw anything or spawn anything: views and the HordeManager react to the event.
/// </summary>
public class LevelGenerator : MonoBehaviour
{
    [Tooltip("The designed tower (SuperBulltHell > Tower Builder). Holds the floors, the patterns and the difficulty.")]
    [SerializeField] TowerAsset tower;
    [SerializeField] RunSettings runSettings;

    [Header("Fallback (empty tower / empty section)")]
    [Tooltip("Only a safety net: used for every floor of a tower without sections (endless demo, safe floors " +
             "from RunSettings.safeFloorEvery) and for a tower section whose template is empty. With a full tower it is unused.")]
    [FormerlySerializedAs("floorSettings")]
    [SerializeField] FloorSettings fallbackFloorSettings;

    /// <summary>Template used when the tower has no sections or a section has no template.</summary>
    public FloorSettings FallbackFloorSettings => fallbackFloorSettings;
    public TowerAsset Tower => tower;
    /// <summary>Floors in the tower, 0 = endless.</summary>
    public int TotalFloors => tower != null ? tower.TotalFloors : 0;
    public bool IsLastFloor(int floor) => tower != null && tower.IsLastFloor(floor);
    public GeneratedFloor Current { get; private set; }

    /// <summary>Raised after a floor is generated and set as current.</summary>
    public event Action<GeneratedFloor> Generated;

    void Awake()
    {
        // "Play this floor" in Special Floors: a tower of only that floor, with this tower's rules.
        var special = DevStartFloor.ConsumeSpecial();
        if (special == null) return;
        var only = ScriptableObject.CreateInstance<TowerAsset>();
        if (tower != null) only.rules = tower.rules;
        only.sections.Add(new TowerSection { name = special.name, template = special.template, floorCount = 1 });
        only.SetSpecial(1, special);
        tower = only;
    }

    public GeneratedFloor Generate(int floorNumber, int seed)
    {
        if (tower == null)
        {
            Debug.LogError("LevelGenerator has no Tower: floors have no patterns. Assign one, or use 'Use in scene' in the Tower Builder.", this);
            tower = ScriptableObject.CreateInstance<TowerAsset>();
        }
        Current = TowerPipeline.Generate(tower, floorNumber, seed, fallbackFloorSettings, runSettings);
        if (Current.IsHandMade && Current.SafePath == null)
            Debug.LogWarning($"Floor {floorNumber} ({Current.Special.name}): no safe path from entrance to stairwell. Fix it in SuperBulltHell > Special Floors.");
        CurrentFloor.Set(Current.Grid);
        Generated?.Invoke(Current);
        return Current;
    }

    void OnDrawGizmos()
    {
        if (Current != null)
            FloorDebugGizmos.Draw(Current.Grid, Current.DangerCells, Current.SafePath, Current.Director);
    }
}
