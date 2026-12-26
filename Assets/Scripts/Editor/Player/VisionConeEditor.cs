using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspector of the <see cref="VisionCone"/> with a live picture of what the player would see on a floor, so the numbers can be chosen
/// without playing. Drag in the picture to aim.
/// </summary>
[CustomEditor(typeof(VisionCone))]
public class VisionConeEditor : Editor
{
    const int Columns = 28, Rows = 16, PixelsPerCell = 8;
    const float ZombieSpacing = 2.2f, ZombieRadius = 0.27f;
    static readonly Vector2 Eye = new(14f, 8f);
    static readonly Color FloorA = new(0.29f, 0.31f, 0.39f), FloorB = new(0.26f, 0.28f, 0.36f),
        ZombieColor = new(0.4f, 0.8f, 0.3f), PlayerColor = new(0.35f, 0.6f, 1f);

    Texture2D picture;
    Color[] pixels;
    Vector2 aim = Vector2.right;
    float zombiesSeenOutside;

    void OnDisable()
    {
        if (picture != null) DestroyImmediate(picture);
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Preview (drag to aim)", EditorStyles.boldLabel);
        zombiesSeenOutside = EditorGUILayout.Slider(new GUIContent("Zombies seen outside",
            "Only for this picture: 0 = start of a run, 35 = one Camera Feed. The real start value is in Player Settings > Vision."), zombiesSeenOutside, 0f, 100f);
        var rect = GUILayoutUtility.GetAspectRect((float)Columns / Rows);
        AimWithMouse(rect);
        if (Event.current.type == EventType.Repaint)
        {
            Draw((VisionCone)target);
            GUI.DrawTexture(rect, picture);
        }
        EditorGUILayout.HelpBox("Changes made while the game is running are lost when it stops.", MessageType.None);
    }

    void AimWithMouse(Rect rect)
    {
        int id = GUIUtility.GetControlID(FocusType.Passive);
        var e = Event.current;
        if (e.type == EventType.MouseDown && e.button == 0 && rect.Contains(e.mousePosition)) GUIUtility.hotControl = id;
        if (GUIUtility.hotControl != id) return;
        if (e.type == EventType.MouseUp) GUIUtility.hotControl = 0;
        else if (e.type is EventType.MouseDown or EventType.MouseDrag)
        {
            var cell = new Vector2((e.mousePosition.x - rect.x) / rect.width * Columns, (rect.yMax - e.mousePosition.y) / rect.height * Rows);
            if ((cell - Eye).sqrMagnitude > 0.01f) aim = (cell - Eye).normalized;
        }
        else return;
        e.Use();
        Repaint();
    }

    void Draw(VisionCone vision)
    {
        const int width = Columns * PixelsPerCell, height = Rows * PixelsPerCell;
        if (picture == null) picture = new Texture2D(width, height, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
        pixels ??= new Color[width * height];

        var darkness = vision.Darkness;
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var point = new Vector2(x + 0.5f, y + 0.5f) / PixelsPerCell;
                var color = ((int)point.x + (int)point.y) % 2 == 0 ? FloorA : FloorB;
                // A zombie is as visible as its center, like in the game.
                var zombie = new Vector2(Mathf.Floor(point.x / ZombieSpacing) + 0.5f, Mathf.Floor(point.y / ZombieSpacing) + 0.5f) * ZombieSpacing;
                if ((point - zombie).sqrMagnitude < ZombieRadius * ZombieRadius)
                    color = Color.Lerp(color, ZombieColor, Mathf.Lerp(zombiesSeenOutside / 100f, 1f, vision.Clearness(zombie - Eye, aim)));
                color = Color.Lerp(color, darkness, darkness.a * (1f - vision.Clearness(point - Eye, aim)));
                if ((point - Eye).sqrMagnitude < ZombieRadius * ZombieRadius) color = PlayerColor;
                color.a = 1f;
                pixels[y * width + x] = color;
            }
        picture.SetPixels(pixels);
        picture.Apply();
    }
}
