using UnityEngine;

/// <summary>On special floors: the line being said, what is left to do and the boss's HP bar.</summary>
public class SpecialFloorView : MonoBehaviour
{
    // In GuiStyles reference units.
    const float MessageWidth = 1000f, MessageBottom = 150f, Padding = 14f;
    const float GoalY = 62f, GoalWidth = 800f, GoalHeight = 80f;
    const float BarWidth = 700f, BarHeight = 16f, BarY = 100f;
    static readonly Color BarBack = new(0f, 0f, 0f, 0.7f), BarFill = new(0.85f, 0.2f, 0.2f);

    [SerializeField] SpecialFloorRunner floor;

    void OnGUI()
    {
        if (floor == null || floor.Floor == null) return;
        float width = GuiStyles.Begin();
        string goals = floor.Goals();
        if (goals != "") GUI.Label(new Rect((width - GoalWidth) * 0.5f, GoalY, GoalWidth, GoalHeight), goals, Top());
        if (floor.Boss != null) DrawBar(width, floor.Boss);
        if (floor.Message != "") DrawMessage(width, floor.Message);
    }

    static GUIStyle top;
    static GUIStyle Top() => top ??= new GUIStyle(GuiStyles.LabelCenter) { alignment = TextAnchor.UpperCenter };

    static void DrawBar(float width, Boss boss)
    {
        var bar = new Rect((width - BarWidth) * 0.5f, BarY, BarWidth, BarHeight);
        Fill(bar, BarBack);
        bar.width *= boss.HpPercent / 100f;
        Fill(bar, BarFill);
    }

    static void DrawMessage(float width, string message)
    {
        float height = GuiStyles.LabelCenter.CalcHeight(new GUIContent(message), MessageWidth) + Padding * 2f;
        var box = new Rect((width - MessageWidth) * 0.5f, GuiStyles.ReferenceHeight - MessageBottom - height, MessageWidth, height);
        GUI.Box(box, GUIContent.none, GuiStyles.Panel);
        GUI.Label(box, message, GuiStyles.LabelCenter);
    }

    static void Fill(Rect area, Color color)
    {
        var old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = old;
    }
}
