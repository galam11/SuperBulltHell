using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The Texture brush's settings: another look's tiles, a picture and a color, for a whole room at once or cell by cell. Offers the floor
/// pictures of the Kenney pack and every sprite dropped into <see cref="OwnFolder"/>.
/// </summary>
public class SurfacePalette
{
    const string OwnFolder = "Assets/Art/Floor Textures";
    const string PackFolder = "Assets/ThirdParty/Sprites2D/Kenney - Topdown Shooter/Tiles";
    const float ButtonSize = 34f;
    // Full floor tiles of the pack: grass, earth, concrete, tiles, water, wood, carpet, asphalt.
    static readonly string[] PackTiles =
    {
        "01", "05", "06", "07", "10", "11", "12", "13", "14", "16", "19", "42", "43", "46", "69", "70", "73", "96", "97", "100", "101", "326", "344", "400", "86",
    };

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
        if (GUI.Button(area, new GUIContent("", picture != null ? picture.name : "No picture"), GUIStyle.none)) surface.picture = picked ? null : picture;
        if (Event.current.type != EventType.Repaint) return;
        if (picked) EditorGUI.DrawRect(area, new Color(0.3f, 0.6f, 1f));
        DrawPicture(new Rect(area.x + 2f, area.y + 2f, area.width - 4f, area.height - 4f), picture, surface.tint);
    }

    /// <summary>A sprite filling an area.</summary>
    public static void DrawPicture(Rect area, Sprite picture, Color tint)
    {
        var part = picture.textureRect;
        var texture = picture.texture;
        var old = GUI.color;
        GUI.color = tint;
        GUI.DrawTextureWithTexCoords(area, texture,
            new Rect(part.x / texture.width, part.y / texture.height, part.width / texture.width, part.height / texture.height));
        GUI.color = old;
    }

    static void FindAll()
    {
        pictures = new List<Sprite>();
        if (AssetDatabase.IsValidFolder(OwnFolder))
            pictures.AddRange(AssetDatabase.FindAssets("t:Sprite", new[] { OwnFolder }).Select(guid => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid))));
        pictures.AddRange(PackTiles.Select(number => AssetDatabase.LoadAssetAtPath<Sprite>($"{PackFolder}/tile_{number}.png")));
        pictures.RemoveAll(picture => picture == null);
        looks = AssetDatabase.FindAssets("t:EnvironmentPrefabs").Select(guid => AssetDatabase.LoadAssetAtPath<EnvironmentPrefabs>(AssetDatabase.GUIDToAssetPath(guid)))
            .OrderBy(look => look.name).Prepend(null).ToArray();
        lookNames = looks.Select(look => look != null ? look.name : "This floor").ToArray();
    }
}
