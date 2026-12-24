using UnityEngine;

/// <summary>Big center-screen messages driven by RunManager events (floor start, descending, death).</summary>
public class BannerView : MonoBehaviour
{
    [SerializeField] RunManager run;
    [SerializeField, Min(0.1f)] float floorBannerSeconds = 1.4f;
    [SerializeField, Min(0.1f)] float longBannerSeconds = 2.4f;

    string title;
    string subtitle;
    float until;

    void OnEnable()
    {
        if (run == null) return;
        run.FloorStarted += OnFloorStarted;
        run.Descending += OnDescending;
        run.Downed += OnDowned;
        run.Won += OnWon;
    }

    void OnDisable()
    {
        if (run == null) return;
        run.FloorStarted -= OnFloorStarted;
        run.Descending -= OnDescending;
        run.Downed -= OnDowned;
        run.Won -= OnWon;
    }

    void OnFloorStarted(GeneratedFloor floor, FloorStartReason reason)
    {
        var special = floor.Special;
        if (special != null && reason != FloorStartReason.Regenerate)
        {
            Show(special.title, special.openingLine, special.titleSeconds);
            return;
        }
        switch (reason)
        {
            case FloorStartReason.RunStart:
                Show("ROOF", "Helicopter drop. Get to the stairwell.", longBannerSeconds);
                break;
            case FloorStartReason.Regenerate:
                Show($"FLOOR {floor.FloorNumber}", "Regenerated", 1f);
                break;
            default:
                Show($"FLOOR {FloorLabel(floor)}", Subtitle(floor), floorBannerSeconds);
                break;
        }
    }

    static string FloorLabel(GeneratedFloor floor) =>
        floor.TowerFloorCount > 0 ? $"{floor.FloorNumber}/{floor.TowerFloorCount}" : floor.FloorNumber.ToString();

    static string Subtitle(GeneratedFloor floor)
    {
        string budget = $"Budget {floor.Director?.Budget ?? 0}";
        return string.IsNullOrEmpty(floor.SectionName) ? budget : $"{floor.SectionName}  -  {budget}";
    }

    void OnDescending(int _) => Show("DESCENDING...", "", run.Settings.descendDelay);

    void OnDowned(int floor) =>
        Show("YOU WENT DOWN", $"Reached floor {floor}. The helicopter takes you back to the roof.", run.Settings.deathDelay);

    void OnWon(int floor) =>
        Show("ESCAPED", $"All {floor} floors cleared. Back to the roof for another run.", run.Settings.winDelay);

    public void Show(string bannerTitle, string bannerSubtitle, float seconds)
    {
        title = bannerTitle;
        subtitle = bannerSubtitle;
        until = Time.unscaledTime + seconds;
    }

    void OnGUI()
    {
        if (string.IsNullOrEmpty(title) || Time.unscaledTime >= until) return;
        float width = GuiStyles.Begin();
        float y = GuiStyles.ReferenceHeight * 0.36f;

        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((until - Time.unscaledTime) * 2f));
        GUI.Label(new Rect(0, y, width, 90), title, GuiStyles.Title);
        if (!string.IsNullOrEmpty(subtitle))
            GUI.Label(new Rect(0, y + 90, width, 40), subtitle, GuiStyles.Subtitle);
        GUI.color = old;
    }
}
