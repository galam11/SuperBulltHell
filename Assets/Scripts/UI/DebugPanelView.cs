using System.Text;
using UnityEngine;

/// <summary>
/// The knapsack breakdown shown while <see cref="DebugView.Visible"/> is on: seed, attempts,
/// candidates with jittered interest, picks and where they were placed, zone density,
/// plus pattern names over the active spawn points.
/// </summary>
public class DebugPanelView : MonoBehaviour
{
    [SerializeField] LevelGenerator level;

    readonly StringBuilder sb = new();

    void OnGUI()
    {
        if (!DebugView.Visible || level == null || level.Current == null) return;
        GuiStyles.Begin();

        var floor = level.Current;
        var director = floor.Director;
        sb.Clear();
        sb.AppendLine($"<b>PCG DEBUG</b>   seed {floor.Seed}   attempts {floor.Attempts}{(floor.UsedEmptyLayout ? " (fallback)" : "")}");
        sb.AppendLine($"Safe path: {(floor.SafePath != null ? floor.SafePath.Count + " cells" : "NONE")}");
        if (director == null)
        {
            sb.AppendLine("Safe floor: director skipped.");
        }
        else
        {
            sb.AppendLine($"Budget {director.Spent}/{director.Budget}   Density {director.DensityUsed}/{director.DensityCap}   Value {director.TotalValue:0.0}");
            sb.AppendLine();
            sb.AppendLine("<b>Candidates</b> (cost / density / jittered interest)");
            foreach (var (pattern, value) in director.Candidates)
                sb.AppendLine($"  {pattern.name,-14} {pattern.cost} / {pattern.density} / {value:0.0}");
            sb.AppendLine();
            sb.AppendLine("<b>Knapsack picks</b>");
            foreach (var pick in director.Picks)
            {
                string where = pick.Placed
                    ? $"zone {pick.Zone}, {pick.Point.Kind}" + (pick.Partner != null ? " + " + pick.Partner.Kind : "")
                    : "NOT PLACED (density cap)";
                sb.AppendLine($"  {pick.Pattern.name} #{pick.Copy + 1}  value {pick.Value:0.0}  ->  {where}");
            }
            sb.AppendLine();
            sb.Append("Zones density: ");
            foreach (var zone in floor.Grid.Zones) sb.Append($"[{zone.Index}] {zone.Density}  ");
        }

        int lines = 1;
        for (int i = 0; i < sb.Length; i++) if (sb[i] == '\n') lines++;
        GUI.Box(new Rect(20, 60, 560, 30 + 21 * lines), GUIContent.none, GuiStyles.Panel);
        GUI.Label(new Rect(32, 66, 540, 900), sb.ToString(), GuiStyles.Small);

        var cam = Camera.main;
        if (cam == null || director == null) return;
        float scale = GuiStyles.Scale;
        foreach (var pick in director.Picks)
        {
            if (!pick.Placed) continue;
            Vector3 screen = cam.WorldToScreenPoint(pick.Point.Mouth + pick.Point.Inward * 0.9f);
            GUI.Label(new Rect(screen.x / scale - 70, (Screen.height - screen.y) / scale - 12, 140, 24),
                pick.Pattern.name, GuiStyles.Subtitle);
        }
    }
}
