/// <summary>
/// Picks how one floor number is built (plain C#, no scene side effects, used by the game, the
/// Scene-view preview and the Tower Builder):
///   tower + locked floor -> the fixed layout; tower -> the section's template; a tower without sections ->
///   the fallback template with RunSettings.safeFloorEvery, forever (the endless demo).
/// </summary>
public static class TowerPipeline
{
    public static GeneratedFloor Generate(TowerAsset tower, int floor, int seed, FloorSettings fallbackTemplate,
        RunSettings run)
    {
        var rules = tower.rules;
        if (tower.TotalFloors == 0)
            return FloorPipeline.Generate(floor, seed, fallbackTemplate, run, rules, null, run.IsSafeFloor(floor));

        var section = tower.SectionFor(floor);
        var template = section?.template != null ? section.template : fallbackTemplate;
        bool safe = template != null && template.safeFloor;

        var result = tower.TryGetLocked(floor, out var layout)
            ? FloorPipeline.FromLayout(floor, layout, template, run, rules, section, safe)
            : FloorPipeline.Generate(floor, seed, template, run, rules, section, safe);
        result.SectionName = section?.name ?? "";
        if (section?.environmentOverride != null) result.Environment = section.environmentOverride;
        result.TowerFloorCount = tower.TotalFloors;
        return result;
    }
}
