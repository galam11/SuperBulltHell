using System.Text;
using UnityEngine;

/// <summary>
/// Immediate-mode HUD for the demo: floor, HP, ammo, time scale, linger, banners,
/// and (Tab) the director's knapsack breakdown. Uses OnGUI so the demo needs no Canvas setup.
/// </summary>
public class DemoHUD : MonoBehaviour
{
    const float ReferenceHeight = 1080f;

    GUIStyle label, labelRight, big, sub, panel, small;
    readonly StringBuilder sb = new();

    void OnGUI()
    {
        var run = RunManager.Instance;
        if (run == null || run.Current == null) return;
        EnsureStyles();

        float scale = Screen.height / ReferenceHeight;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;

        // Top bar.
        string hearts = new string('■', Mathf.Max(0, run.Hp)) + new string('□', Mathf.Max(0, run.MaxHp - run.Hp));
        var shooter = run.Shooter;
        string ammo = shooter != null ? $"{shooter.Ammo}/{shooter.MaxAmmo}" : "-";
        string floorName = run.Floor == 1 ? "ROOF" : run.Current.IsSafe ? $"FLOOR {run.Floor} (SAFE)" : $"FLOOR {run.Floor}";
        GUI.Label(new Rect(24, 14, 600, 40), $"{floorName}     HP {hearts}     AMMO {ammo}", label);

        sb.Clear();
        sb.Append($"TIME x{Time.timeScale:0.00}");
        if (run.LingerMultiplier > 1.01f) sb.Append($"     HORDE x{run.LingerMultiplier:0.0}");
        sb.Append($"     BEST {run.BestFloor}");
        GUI.Label(new Rect(width - 624, 14, 600, 40), sb.ToString(), labelRight);

        // Controls hint.
        GUI.Label(new Rect(24, ReferenceHeight - 44, 1400, 30),
            run.Autopilot
                ? "AUTOPILOT (P to stop)  |  R regenerate floor  |  Tab debug view"
                : "WASD move  |  Mouse aim  |  Click shoot  |  R regenerate floor  |  Tab debug view  |  P autopilot", small);

        // Banner.
        if (Time.unscaledTime < run.BannerUntil && !string.IsNullOrEmpty(run.Banner))
        {
            float a = Mathf.Clamp01((run.BannerUntil - Time.unscaledTime) * 2f);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(0, ReferenceHeight * 0.36f, width, 90), run.Banner, big);
            if (!string.IsNullOrEmpty(run.SubBanner))
                GUI.Label(new Rect(0, ReferenceHeight * 0.36f + 90, width, 40), run.SubBanner, sub);
            GUI.color = old;
        }

        if (run.DebugVisible) DrawDebug(run, scale);
    }

    void DrawDebug(RunManager run, float scale)
    {
        var floor = run.Current;
        var director = floor.Director;

        sb.Clear();
        sb.AppendLine($"<b>PCG DEBUG</b>   seed {floor.Seed}   attempts {floor.Attempts}{(floor.UsedFallback ? " (fallback)" : "")}");
        sb.AppendLine($"Safe path: {(floor.Path != null ? floor.Path.Count + " cells" : "NONE")}");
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
                string where = pick.Placed ? $"zone {pick.Zone}, {pick.Point.Kind}" + (pick.Partner != null ? " + " + pick.Partner.Kind : "") : "NOT PLACED (density cap)";
                sb.AppendLine($"  {pick.Pattern.name} #{pick.Copy + 1}  value {pick.Value:0.0}  ->  {where}");
            }
            sb.AppendLine();
            sb.Append("Zones density: ");
            foreach (var zone in floor.Grid.Zones) sb.Append($"[{zone.Index}] {zone.Density}  ");
        }

        GUI.Box(new Rect(20, 60, 560, 30 + 21 * CountLines(sb)), GUIContent.none, panel);
        GUI.Label(new Rect(32, 66, 540, 900), sb.ToString(), small);

        // Pattern names over the active spawn points.
        var cam = Camera.main;
        if (cam == null || director == null) return;
        foreach (var pick in director.Picks)
        {
            if (!pick.Placed) continue;
            Vector3 screen = cam.WorldToScreenPoint(pick.Point.Mouth + pick.Point.Inward * 0.9f);
            var r = new Rect(screen.x / scale - 70, (Screen.height - screen.y) / scale - 12, 140, 24);
            GUI.Label(r, pick.Pattern.name, sub);
        }
    }

    static int CountLines(StringBuilder text)
    {
        int lines = 1;
        for (int i = 0; i < text.Length; i++) if (text[i] == '\n') lines++;
        return lines;
    }

    void EnsureStyles()
    {
        if (label != null) return;
        label = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, richText = true };
        label.normal.textColor = Color.white;
        labelRight = new GUIStyle(label) { alignment = TextAnchor.UpperRight };
        big = new GUIStyle(label) { fontSize = 72, alignment = TextAnchor.MiddleCenter };
        big.normal.textColor = new Color(1f, 0.85f, 0.3f);
        sub = new GUIStyle(label) { fontSize = 22, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleCenter };
        small = new GUIStyle(label) { fontSize = 17, fontStyle = FontStyle.Normal, richText = true };
        small.normal.textColor = new Color(0.85f, 0.88f, 0.95f);
        var bg = new Texture2D(1, 1);
        bg.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.7f));
        bg.Apply();
        panel = new GUIStyle(GUI.skin.box);
        panel.normal.background = bg;
    }
}
