using System;
using UnityEngine;

/// <summary>
/// Generates floors of a <see cref="TowerAsset"/>: each floor comes from its section's template, or is a
/// <see cref="SpecialFloor"/>. Runs the PCG pipeline, makes the result the <see cref="CurrentFloor"/> and announces it with <see cref="Generated"/>.
/// It does not draw anything or spawn anything: views and the HordeManager react to the event.
/// </summary>
public class LevelGenerator : MonoBehaviour
{
    [Tooltip("The designed tower (SuperBulltHell > Tower Builder). Holds the floors, the patterns and the difficulty.")]
    [SerializeField] TowerAsset tower;
    [SerializeField] RunSettings runSettings;

    public TowerAsset Tower => tower;
    public int TotalFloors => tower != null ? tower.TotalFloors : 0;
    public bool IsLastFloor(int floor) => tower != null && tower.IsLastFloor(floor);
    public GeneratedFloor Current { get; private set; }

    /// <summary>Raised after a floor is generated and set as current.</summary>
    public event Action<GeneratedFloor> Generated;

    void Awake()
    {
        // "Play this floor" in Special Floors: a tower of only that floor, with this tower's rules.
        var special = DevStartFloor.ConsumeSpecial();
        if (special == null || tower == null) return;
        var only = ScriptableObject.CreateInstance<TowerAsset>();
        only.rules = tower.rules;
        only.sections.Add(new TowerSection { name = special.name, template = special.template, floorCount = 1 });
        only.SetSpecial(1, special);
        tower = only;
    }

    /// <summary>Returns null, after one error in the Console, when the tower is not set up for this floor.</summary>
    public GeneratedFloor Generate(int floorNumber, int seed)
    {
        string mistake = SetupMistake(floorNumber);
        if (mistake != null)
        {
            Debug.LogError(mistake, this);
            Current = null;
            return null;
        }
        Current = TowerPipeline.Generate(tower, floorNumber, seed, runSettings);
        if (Current.IsHandMade && Current.SafePath == null)
            Debug.LogWarning($"Floor {floorNumber} ({Current.Special.name}): no safe path from entrance to stairwell. Fix it in SuperBulltHell > Special Floors.");
        CurrentFloor.Set(Current.Grid);
        Generated?.Invoke(Current);
        return Current;
    }

    /// <summary>Why this floor can't be built and where to fix it, or null when it can.</summary>
    string SetupMistake(int floorNumber)
    {
        if (tower == null)
            return "The LevelGenerator has no tower. Open yours in SuperBulltHell > Tower Builder and click 'Use in scene'.";
        if (tower.TotalFloors == 0)
            return $"The tower '{tower.name}' has no floors. Add a section in SuperBulltHell > Tower Builder.";
        if (tower.TemplateFor(floorNumber) != null) return null;

        var special = tower.SpecialAt(floorNumber);
        if (special != null)
            return $"Floor {floorNumber}: the special floor '{special.name}' has no template. Pick one in SuperBulltHell > Special Floors.";
        var section = tower.SectionFor(floorNumber);
        return section != null
            ? $"Floor {floorNumber}: the section '{section.name}' has no template. Pick one in SuperBulltHell > Tower Builder."
            : $"Floor {floorNumber} is past the end of the tower '{tower.name}'. Add floors in SuperBulltHell > Tower Builder.";
    }

    void OnDrawGizmos()
    {
        if (Current != null)
            FloorDebugGizmos.Draw(Current.Grid, Current.DangerCells, Current.SafePath, Current.Director);
    }
}
