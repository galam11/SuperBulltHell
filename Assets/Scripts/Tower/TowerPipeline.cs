/// <summary>
/// Picks how one floor number is built (plain C#, no scene side effects, used by the game, the
/// Scene-view preview and the Tower Builder):
///   special floor -> its painted layout or its template; else the section's template.
/// The floor must have a template (<see cref="TowerAsset.TemplateFor"/>): callers check that first.
/// </summary>
public static class TowerPipeline
{
    public static GeneratedFloor Generate(TowerAsset tower, int floor, int seed, RunSettings run)
    {
        var section = tower.SectionFor(floor);
        var special = tower.SpecialAt(floor);
        GeneratedFloor result;
        if (special != null) result = Generate(special, floor, seed, run, tower.rules, section);
        else
        {
            result = FloorPipeline.Generate(floor, seed, section.template, run, tower.rules, section, false);
            result.SectionName = section.name;
        }
        result.TowerFloorCount = tower.TotalFloors;
        return result;
    }

    /// <summary>A special floor, in a section of a tower or on its own.</summary>
    public static GeneratedFloor Generate(SpecialFloor special, int floor, int seed, RunSettings run, TowerRules rules,
        TowerSection section = null)
    {
        var template = special.template != null ? special.template : section?.template;
        var result = special.HasLayout
            ? FloorPipeline.FromLayout(floor, special.layout, template, run, rules, section, !special.zombies, special.objects)
            : FloorPipeline.Generate(floor, seed, template, run, rules, section, !special.zombies);
        result.Special = special;
        if (special.environment != null) result.Environment = special.environment;
        // Without any look of its own it wears the look of the floors around it.
        if (result.Environment == null && section?.template != null) result.Environment = section.template.environment;
        return result;
    }
}
