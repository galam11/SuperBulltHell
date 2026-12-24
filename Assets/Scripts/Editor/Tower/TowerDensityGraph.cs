using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Graph of how crowded each floor of a tower is: bars = pattern density really placed (average of several generated
/// floors, or the exact value of a hand-made floor), steps = the most that fits. Measures a little on every repaint,
/// and starts over when the tower changes.
/// </summary>
public class TowerDensityGraph
{
    const int SeedsPerFloor = 10;
    const double SecondsPerRepaint = 0.02;

    static readonly Color[] SectionColors =
    {
        new(0.36f, 0.62f, 0.9f), new(0.35f, 0.75f, 0.6f), new(0.9f, 0.66f, 0.33f), new(0.75f, 0.52f, 0.85f),
        new(0.88f, 0.45f, 0.45f),
    };
    static readonly Color Background = new(0f, 0f, 0f, 0.2f), CapColor = new(1f, 1f, 1f, 0.75f);

    readonly List<float> placed = new();
    string measuredState;
    int nextFloor, nextSeed;
    float sum;

    /// <summary>Returns true while it still measures, so the caller should repaint.</summary>
    public bool Draw(TowerAsset tower, RunSettings run, float height)
    {
        var area = GUILayoutUtility.GetRect(10f, height, GUILayout.ExpandWidth(true));
        int floors = tower.TotalFloors;
        if (floors == 0 || run == null) return false;
        if (Event.current.type != EventType.Repaint) return placed.Count < floors;

        string state = StateOf(tower);
        if (state != measuredState)
        {
            measuredState = state;
            placed.Clear();
            nextFloor = 1;
            nextSeed = 0;
            sum = 0f;
        }
        Measure(tower, run, floors);

        float top = 1f;
        for (int floor = 1; floor <= floors; floor++) top = Mathf.Max(top, CapOf(tower, floor));
        foreach (float value in placed) top = Mathf.Max(top, value);

        EditorGUI.DrawRect(area, Background);
        var plot = new Rect(area.x + 4f, area.y + 16f, area.width - 8f, area.height - 32f);
        float width = plot.width / floors;
        var number = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.LowerCenter };
        for (int floor = 1; floor <= floors; floor++)
        {
            float x = plot.x + (floor - 1) * width;
            if (floor <= placed.Count)
            {
                float bar = plot.height * placed[floor - 1] / top;
                EditorGUI.DrawRect(new Rect(x + 1f, plot.yMax - bar, width - 2f, bar),
                    SectionColors[Mathf.Max(0, tower.SectionIndexFor(floor)) % SectionColors.Length]);
                if (width > 16f) GUI.Label(new Rect(x, plot.yMax - bar - 14f, width, 14f), placed[floor - 1].ToString("0"), number);
            }
            float cap = CapOf(tower, floor);
            if (cap > 0f) EditorGUI.DrawRect(new Rect(x, plot.yMax - plot.height * cap / top, width, 1f), CapColor);
            if (width > 12f || floor % 5 == 0)
                GUI.Label(new Rect(x - 6f, plot.yMax, width + 12f, 15f), tower.SpecialAt(floor) != null ? $"{floor}*" : $"{floor}", number);
        }
        return placed.Count < floors;
    }

    static float CapOf(TowerAsset tower, int floor)
    {
        var section = tower.SectionFor(floor);
        var template = tower.TemplateFor(floor);
        var special = tower.SpecialAt(floor);
        if (template == null || special != null && !special.zombies) return 0f;
        int zones = special != null && special.HasLayout ? special.layout.zoneCount : template.zoneCount;
        return zones * tower.rules.ZoneDensityCapFor(floor, section);
    }

    void Measure(TowerAsset tower, RunSettings run, int floors)
    {
        double stop = EditorApplication.timeSinceStartup + SecondsPerRepaint;
        while (nextFloor <= floors && EditorApplication.timeSinceStartup < stop)
        {
            var template = tower.TemplateFor(nextFloor);
            var special = tower.SpecialAt(nextFloor);
            int seeds = template == null ? 0 : special != null && special.HasLayout ? 1 : SeedsPerFloor;
            if (nextSeed < seeds)
            {
                var floor = TowerPipeline.Generate(tower, nextFloor, 1 + nextFloor * 7919 + nextSeed * 31, template, run);
                sum += floor.Director?.DensityUsed ?? 0;
                nextSeed++;
                continue;
            }
            placed.Add(seeds > 0 ? sum / seeds : 0f);
            nextFloor++;
            nextSeed = 0;
            sum = 0f;
        }
    }

    /// <summary>Everything the result depends on, as text: the tower, its patterns, its templates.</summary>
    static string StateOf(TowerAsset tower)
    {
        var text = new System.Text.StringBuilder(EditorJsonUtility.ToJson(tower));
        foreach (var pattern in tower.rules.patterns)
            if (pattern != null) text.Append(pattern.cost).Append(',').Append(pattern.interest).Append(',').Append(pattern.density).Append((int)pattern.placement);
        foreach (var section in tower.sections)
            if (section.template != null) text.Append(EditorJsonUtility.ToJson(section.template));
        foreach (var slot in tower.specialFloors)
        {
            if (slot.floor == null) continue;
            text.Append(EditorJsonUtility.ToJson(slot.floor));
            if (slot.floor.template != null) text.Append(EditorJsonUtility.ToJson(slot.floor.template));
        }
        return text.ToString();
    }
}
