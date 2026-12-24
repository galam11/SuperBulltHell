/// <summary>
/// Picks how one floor number is built (plain C#, no scene side effects, used by the game, the
/// Scene-view preview and the Tower Builder):
///   special floor -> its painted layout or its template; else the section's template.
///   A tower without sections -> the fallback template with RunSettings.safeFloorEvery, forever (the endless demo).
/// </summary>
public static class TowerPipeline
{
    public static GeneratedFloor Generate(TowerAsset tower, int floor, int seed, FloorSettings fallbackTemplate,
        RunSettings run)
    {
        var section = tower.SectionFor(floor);
        var special = tower.TotalFloors == 0 ? run.SpecialFloorAt(floor) : tower.SpecialAt(floor);
        var template = section?.template != null ? section.template : fallbackTemplate;
        GeneratedFloor result;
        if (special != null) result = Generate(special, floor, seed, template, run, tower.rules, section);
        else
        {
            result = FloorPipeline.Generate(floor, seed, template, run, tower.rules, section, false);
            result.SectionName = section?.name ?? "";
        }
        if (section?.environmentOverride != null && (special == null || special.environment == null)) result.Environment = section.environmentOverride;
        // A special floor without any look of its own wears the look of the floors around it.
        if (result.Environment == null && template != null) result.Environment = template.environment;
        result.TowerFloorCount = tower.TotalFloors;
        return result;
    }

    /// <summary>A special floor, in a tower or on its own.</summary>
    public static GeneratedFloor Generate(SpecialFloor special, int floor, int seed, FloorSettings fallbackTemplate,
        RunSettings run, TowerRules rules, TowerSection section = null)
    {
        var template = special.template != null ? special.template : fallbackTemplate;
        var result = special.HasLayout
            ? FloorPipeline.FromLayout(floor, special.layout, template, run, rules, section, !special.zombies, special.objects)
            : FloorPipeline.Generate(floor, seed, template, run, rules, section, !special.zombies);
        result.Special = special;
        if (special.environment != null) result.Environment = special.environment;
        return result;
    }
}
