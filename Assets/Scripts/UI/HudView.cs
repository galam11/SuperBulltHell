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

    readonly StringBuilder sb = new();

    void OnGUI()
    {
        if (run == null || run.Current == null) return;
        float width = GuiStyles.Begin();

        sb.Clear();
        if (run.FloorNumber == 1) sb.Append("ROOF");
        else
        {
            sb.Append("FLOOR ").Append(run.FloorNumber);
            if (run.TotalFloors > 0) sb.Append('/').Append(run.TotalFloors);
            if (run.Current.IsSafe) sb.Append(" (SAFE)");
        }
        if (!string.IsNullOrEmpty(run.Current.SectionName)) sb.Append("  ").Append(run.Current.SectionName);
        if (health != null)
        {
            sb.Append("     HP ");
            sb.Append('■', Mathf.Max(0, health.Hp));
            sb.Append('□', Mathf.Max(0, health.MaxHp - health.Hp));
        }
        if (shooter != null)
            sb.Append(shooter.Weapon != null ? $"     {shooter.Weapon.name.ToUpperInvariant()} {shooter.Ammo}/{shooter.Weapon.ammo}" : "     NO WEAPON");
        GUI.Label(new Rect(24, 14, 1100, 40), sb.ToString(), GuiStyles.Label);

        sb.Clear();
        sb.Append($"TIME x{Time.timeScale:0.00}");
        var time = TimeManager.Instance;
        if (time != null && time.Strongest != null) sb.Append($" ({time.Strongest.Label})");
        if (horde != null && horde.LingerMultiplier > 1.01f) sb.Append($"     HORDE x{horde.LingerMultiplier:0.0}");
        sb.Append($"     BEST {run.BestFloor}");
        GUI.Label(new Rect(width - 624, 14, 600, 40), sb.ToString(), GuiStyles.LabelRight);

        string hint = autopilot != null && autopilot.Active
            ? "AUTOPILOT (P to stop)  |  R regenerate floor  |  Tab debug view"
            : "WASD move  |  Mouse aim  |  Click shoot  |  E pick up  |  R regenerate floor  |  Tab debug view  |  P autopilot  |  G next weapon";
        GUI.Label(new Rect(24, GuiStyles.ReferenceHeight - 44, 1400, 30), hint, GuiStyles.Small);
    }
}
