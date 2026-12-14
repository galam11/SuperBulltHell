using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspector for <see cref="RoomStamp"/>: size fields and a small paint grid that reuses the Tower Builder's
/// <see cref="FloorLayoutPainter"/> (walls, glass, desks, vents).
/// </summary>
[CustomEditor(typeof(RoomStamp))]
public class RoomStampEditor : Editor
{
    const float MaxCellSize = 28f;

    readonly FloorLayoutPainter painter = new() { StampMode = true, Brush = LayoutBrush.Wall };
    int newWidth, newHeight;

    void OnEnable()
    {
        var stamp = (RoomStamp)target;
        if (!stamp.IsValid) stamp.Resize(6, 4);
        newWidth = stamp.Width;
        newHeight = stamp.Height;
        painter.Changing = () => Undo.RecordObject(stamp, "Paint room stamp");
    }

    public override void OnInspectorGUI()
    {
        var stamp = (RoomStamp)target;
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("weight"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("anchor"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("canMirror"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("editorColor"));
        serializedObject.ApplyModifiedProperties();

        EditorGUILayout.Space(6);
        DrawSize(stamp);
        DrawBrushes();

        if (stamp.anchor == RoomAnchor.AgainstWall)
            EditorGUILayout.HelpBox("Bottom row = the side against the outer wall. At the top wall the stamp is flipped.",
                MessageType.Info);

        float cell = Mathf.Min(MaxCellSize, (EditorGUIUtility.currentViewWidth - 40f) / Mathf.Max(1, stamp.Width));
        var area = GUILayoutUtility.GetRect(cell * stamp.Width, cell * stamp.Height, GUILayout.ExpandWidth(false));
        if (painter.OnGUI(area, stamp.shape, null, true))
        {
            EditorUtility.SetDirty(stamp);
            Repaint();
        }
        if (stamp.anchor == RoomAnchor.AgainstWall && Event.current.type == EventType.Repaint)
            EditorGUI.DrawRect(new Rect(area.x, area.y + cell * stamp.Height, cell * stamp.Width, 3f),
                new Color(0.55f, 0.57f, 0.63f));
        painter.EndEvent();

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField($"{stamp.Width} x {stamp.Height} cells, {stamp.shape.desks.Count} desks", EditorStyles.miniLabel);
    }

    void DrawSize(RoomStamp stamp)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField("Size", GUILayout.Width(EditorGUIUtility.labelWidth - 4f));
            newWidth = Mathf.Clamp(EditorGUILayout.IntField(newWidth, GUILayout.Width(40)), 1, 24);
            GUILayout.Label("x", GUILayout.Width(10));
            newHeight = Mathf.Clamp(EditorGUILayout.IntField(newHeight, GUILayout.Width(40)), 1, 14);
            using (new EditorGUI.DisabledScope(newWidth == stamp.Width && newHeight == stamp.Height))
                if (GUILayout.Button("Resize", GUILayout.Width(60)))
                {
                    Undo.RecordObject(stamp, "Resize room stamp");
                    stamp.Resize(newWidth, newHeight);
                    EditorUtility.SetDirty(stamp);
                }
        }
    }

    void DrawBrushes()
    {
        using (new EditorGUILayout.HorizontalScope())
            foreach (var (brush, label, tip) in FloorLayoutPainter.Brushes)
            {
                if (!FloorLayoutPainter.IsStampBrush(brush)) continue;
                if (GUILayout.Toggle(painter.Brush == brush, new GUIContent(label, tip), EditorStyles.miniButton))
                    painter.Brush = brush;
            }
    }
}
