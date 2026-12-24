using UnityEngine;

/// <summary>
/// Shared IMGUI styles and a 1080p reference scale, so every OnGUI view looks the same at any resolution.
/// Placeholder UI for the prototype; swap for uGUI / UI Toolkit later without touching gameplay.
/// </summary>
public static class GuiStyles
{
    public const float ReferenceHeight = 1080f;

    public static GUIStyle Label { get; private set; }
    public static GUIStyle LabelRight { get; private set; }
    public static GUIStyle LabelCenter { get; private set; }
    public static GUIStyle Title { get; private set; }
    public static GUIStyle Subtitle { get; private set; }
    public static GUIStyle Small { get; private set; }
    public static GUIStyle SmallCenter { get; private set; }
    public static GUIStyle Panel { get; private set; }

    /// <summary>Call at the start of OnGUI. Returns the scaled screen width in reference units.</summary>
    public static float Begin()
    {
        Ensure();
        float scale = Scale;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
        return Screen.width / scale;
    }

    public static float Scale => Screen.height / ReferenceHeight;

    static void Ensure()
    {
        if (Label != null) return;
        Label = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, richText = true };
        Label.normal.textColor = Color.white;
        LabelRight = new GUIStyle(Label) { alignment = TextAnchor.UpperRight, wordWrap = false };
        LabelCenter = new GUIStyle(Label) { alignment = TextAnchor.MiddleCenter };
        Title = new GUIStyle(Label) { fontSize = 72, alignment = TextAnchor.MiddleCenter };
        Title.normal.textColor = new Color(1f, 0.85f, 0.3f);
        Subtitle = new GUIStyle(Label) { fontSize = 22, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleCenter };
        Small = new GUIStyle(Label) { fontSize = 17, fontStyle = FontStyle.Normal };
        Small.normal.textColor = new Color(0.85f, 0.88f, 0.95f);
        SmallCenter = new GUIStyle(Small) { alignment = TextAnchor.UpperCenter };

        var background = new Texture2D(1, 1);
        background.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.7f));
        background.Apply();
        Panel = new GUIStyle(GUI.skin.box);
        Panel.normal.background = background;
    }
}
