using UnityEditor;
using UnityEngine;

/// <summary>
/// Window for new <see cref="Furniture"/>: drop a 3D model or a picture, pick its size in cells, create. The new prefab shows up in the
/// Furniture brush of room stamps and the Special Floors window.
/// </summary>
public class FurnitureMakerWindow : EditorWindow
{
    const float PreviewCell = 40f;

    [SerializeField] GameObject model;
    [SerializeField] Sprite picture;
    [SerializeField] FurnitureMaker.Recipe recipe = new();
    string message;

    [MenuItem("SuperBulltHell/Furniture Maker")]
    static void Open() => GetWindow<FurnitureMakerWindow>("Furniture Maker").Show();

    [MenuItem("Assets/SuperBulltHell/Make Furniture")]
    static void OpenWithSelection()
    {
        var window = GetWindow<FurnitureMakerWindow>("Furniture Maker");
        string path = AssetDatabase.GetAssetPath(Selection.activeObject);
        window.model = Selection.activeObject as GameObject;
        window.picture = window.model != null ? null : AssetDatabase.LoadAssetAtPath<Sprite>(path);
        window.recipe.name = ObjectNames.NicifyVariableName(Selection.activeObject.name);
        window.Show();
    }

    [MenuItem("Assets/SuperBulltHell/Make Furniture", true)]
    static bool CanOpenWithSelection() => Selection.activeObject is GameObject or Sprite or Texture2D;

    void OnGUI()
    {
        var window = new SerializedObject(this);
        EditorGUI.BeginChangeCheck();
        model = (GameObject)EditorGUILayout.ObjectField(new GUIContent("3D model", "Drawn from above into a picture"), model, typeof(GameObject), false);
        if (EditorGUI.EndChangeCheck() && model != null) picture = null;
        if (model != null && picture == null && GUILayout.Button("Draw picture from the model")) picture = FurnitureMaker.PictureOf(model);
        picture = (Sprite)EditorGUILayout.ObjectField("Picture", picture, typeof(Sprite), false, GUILayout.Height(EditorGUIUtility.singleLineHeight));

        window.Update();
        var field = window.FindProperty("recipe");
        var end = field.GetEndProperty();
        for (bool enter = true; field.NextVisible(enter) && !SerializedProperty.EqualContents(field, end); enter = false)
            EditorGUILayout.PropertyField(field, true);
        window.ApplyModifiedProperties();
        recipe.cells = Vector2Int.Min(Vector2Int.Max(recipe.cells, Vector2Int.one), new Vector2Int(12, 12));

        DrawPreview();
        using (new EditorGUI.DisabledScope(picture == null || string.IsNullOrWhiteSpace(recipe.name) || string.IsNullOrWhiteSpace(recipe.folder)))
            if (GUILayout.Button("Create prefab", GUILayout.Height(26f)))
            {
                var made = FurnitureMaker.Make(picture, recipe);
                message = made != null ? $"Created {recipe.name}. It is in the Furniture brush under {recipe.folder}."
                    : $"{recipe.folder} already has a {recipe.name}: pick another name or edit that prefab.";
                if (made != null) EditorGUIUtility.PingObject(made);
            }
        if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, MessageType.Info);
    }

    void DrawPreview()
    {
        var size = (Vector2)recipe.cells * PreviewCell;
        var area = GUILayoutUtility.GetRect(size.x + 8f, size.y + 8f, GUILayout.ExpandWidth(false));
        if (Event.current.type != EventType.Repaint) return;
        for (int y = 0; y < recipe.cells.y; y++)
            for (int x = 0; x < recipe.cells.x; x++)
                EditorGUI.DrawRect(new Rect(area.x + 4f + x * PreviewCell, area.y + 4f + y * PreviewCell, PreviewCell - 1f, PreviewCell - 1f),
                    new Color(0.2f, 0.21f, 0.24f));
        if (picture == null) return;
        var drawn = FurnitureMaker.SizeOf(picture, recipe) * PreviewCell;
        var center = area.position + Vector2.one * 4f + size * 0.5f;
        var matrix = GUI.matrix;
        if (recipe.turnPicture)
        {
            GUIUtility.RotateAroundPivot(-90f, center);
            drawn = new Vector2(drawn.y, drawn.x);
        }
        GUI.DrawTexture(new Rect(center - drawn * 0.5f, drawn), picture.texture);
        GUI.matrix = matrix;
    }
}
