using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The Texture brush's settings: another look's tiles, a picture and a color, for a whole room at once or cell by cell. Offers every
/// sprite dropped into <see cref="OwnFolder"/>.
/// </summary>
public class SurfacePalette
{
    const string OwnFolder = "Assets/Art/Floor Textures";
    const float ButtonSize = 34f;

    static List<Sprite> pictures;
    static EnvironmentPrefabs[] looks;
    static string[] lookNames;

    [InitializeOnLoadMethod]
    static void WatchProject() => EditorApplication.projectChanged += () => pictures = null;

    public void Draw(FloorLayoutPainter painter, float width)
    {
        if (pictures == null) FindAll();
        var surface = painter.Surface;
        using (new EditorGUILayout.HorizontalScope())
        {
            painter.SurfaceWholeRoom = GUILayout.Toolbar(painter.SurfaceWholeRoom ? 0 : 1,
                new[] { new GUIContent("Whole room", "A click fills the room stamp or the closed room under the mouse"), new GUIContent("Cell by cell", "Click and drag") },
                EditorStyles.miniButton) == 0;
            painter.SurfaceErase = GUILayout.Toggle(painter.SurfaceErase, new GUIContent("Remove texture", "Back to the floor's own look"), EditorStyles.miniButton);
        }
        if (painter.SurfaceErase) return;

        surface.look = looks[EditorGUILayout.Popup("Tiles of", Mathf.Max(0, System.Array.IndexOf(looks, surface.look)), lookNames)];
        int perRow = Mathf.Max(1, Mathf.FloorToInt(width / (ButtonSize + 3f)));
        for (int i = 0; i < pictures.Count; i += perRow)
            using (new EditorGUILayout.HorizontalScope())
                foreach (var picture in pictures.Skip(i).Take(perRow)) DrawButton(surface, picture);
        using (new EditorGUILayout.HorizontalScope())
        {
            surface.picture = (Sprite)EditorGUILayout.ObjectField(new GUIContent("Picture", $"Any sprite. Sprites in {OwnFolder} get a button here."),
                surface.picture, typeof(Sprite), false, GUILayout.Height(EditorGUIUtility.singleLineHeight));
            surface.tint = EditorGUILayout.ColorField(surface.tint, GUILayout.Width(60f));
        }
    }

    static void DrawButton(FloorSurface surface, Sprite picture)
    {
        var area = GUILayoutUtility.GetRect(ButtonSize, ButtonSize, GUILayout.ExpandWidth(false));
        bool picked = surface.picture == picture;
        if (GUI.Button(area, new GUIContent("", picture.name), GUIStyle.none)) surface.picture = picked ? null : picture;
        if (Event.current.type != EventType.Repaint) return;
        if (picked) EditorGUI.DrawRect(area, new Color(0.3f, 0.6f, 1f));
        DrawPicture(new Rect(area.x + 2f, area.y + 2f, area.width - 4f, area.height - 4f), picture, surface.tint);
    }

    /// <summary>A sprite filling an area.</summary>
    public static void DrawPicture(Rect area, Sprite picture, Color tint) => SpriteGUI.Draw(area, picture, picture.textureRect, tint);

    static void FindAll()
    {
        pictures = new List<Sprite>();
        if (AssetDatabase.IsValidFolder(OwnFolder))
            pictures.AddRange(AssetDatabase.FindAssets("t:Sprite", new[] { OwnFolder }).Select(guid => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid))));
        pictures.RemoveAll(picture => picture == null);
        looks = AssetDatabase.FindAssets("t:EnvironmentPrefabs").Select(guid => AssetDatabase.LoadAssetAtPath<EnvironmentPrefabs>(AssetDatabase.GUIDToAssetPath(guid)))
            .OrderBy(look => look.name).Prepend(null).ToArray();
        lookNames = looks.Select(look => look != null ? look.name : "This floor").ToArray();
    }
}
