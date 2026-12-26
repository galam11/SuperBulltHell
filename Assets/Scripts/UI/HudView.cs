using System.Text;
using UnityEngine;

/// <summary>Top bar (floor, HP, weapon and ammo, time scale, horde speed-up, best floor) and the controls hint.</summary>
public class HudView : MonoBehaviour
{
    [SerializeField] RunManager run;
    [SerializeField] PlayerHealth health;
    [SerializeField] PlayerShooter shooter;
    [SerializeField] HordeManager horde;
    [SerializeField] PathAutopilot autopilot;

    // Top bar layout, in GuiStyles reference units.
    const float ScreenMargin = 24f;
    const float TopRowY = 14f;
    const float TopRowHeight = 40f;
    const float LeftLabelWidth = 1100f;
    const float MinLabelSpacing = 24f;

    readonly StringBuilder sb = new();
    readonly GUIContent leftText = new();
    readonly GUIContent rightText = new();

    void OnGUI()
    {
        if (run == null || run.Current == null) return;
        float width = GuiStyles.Begin();

        sb.Clear();
        if (run.FloorNumber == 1 && run.Current.Special == null) sb.Append("ROOF");
        else
        {
            sb.Append("FLOOR ").Append(run.FloorNumber);
            if (run.TotalFloors > 0) sb.Append('/').Append(run.TotalFloors);
            if (run.Current.Special != null) sb.Append("  ").Append(run.Current.Special.title);
        }
        if (!string.IsNullOrEmpty(run.Current.SectionName)) sb.Append("  ").Append(run.Current.SectionName);
        if (health != null)
        {
            sb.Append("     HP ");
            sb.Append('■', Mathf.Max(0, health.Hp));
            sb.Append('□', Mathf.Max(0, health.MaxHp - health.Hp));
            if (health.Armor > 0) sb.Append(" <color=#7FC4FF>").Append('■', health.Armor).Append("</color>");
        }
        if (shooter != null)
            sb.Append(shooter.Weapon != null ? $"     {shooter.Weapon.name.ToUpperInvariant()} {shooter.Ammo}/{shooter.Weapon.ammo}" : "     NO WEAPON");
        leftText.text = sb.ToString();
        GUI.Label(new Rect(ScreenMargin, TopRowY, LeftLabelWidth, TopRowHeight), leftText, GuiStyles.Label);

        sb.Clear();
        sb.Append($"TIME x{Time.timeScale:0.00}");
        var time = TimeManager.Instance;
        if (time != null && time.Strongest != null) sb.Append($" ({time.Strongest.Label})");
        if (horde != null && horde.LingerMultiplier > 1.01f) sb.Append($"     HORDE x{horde.LingerMultiplier:0.0}");
        sb.Append($"     BEST {run.BestFloor}");
        rightText.text = sb.ToString();
        // As wide as its text; on a screen too narrow for both labels it moves under the left one.
        float rightWidth = GuiStyles.LabelRight.CalcSize(rightText).x;
        float rightX = width - ScreenMargin - rightWidth;
        float leftEnd = ScreenMargin + GuiStyles.Label.CalcSize(leftText).x;
        float rightY = rightX < leftEnd + MinLabelSpacing ? TopRowY + TopRowHeight : TopRowY;
        GUI.Label(new Rect(rightX, rightY, rightWidth, TopRowHeight), rightText, GuiStyles.LabelRight);

        string hint = autopilot != null && autopilot.Active
            ? "AUTOPILOT (P to stop)  |  R regenerate floor  |  Tab debug view"
            : "WASD move  |  Mouse aim  |  Click shoot  |  E pick up  |  R regenerate floor  |  Tab debug view  |  P autopilot  |  G next weapon  |  V dim zombies";
        GUI.Label(new Rect(24, GuiStyles.ReferenceHeight - 44, 1400, 30), hint, GuiStyles.Small);
    }
}
