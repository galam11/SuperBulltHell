using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspector of the <see cref="VisionCone"/> with a <see cref="VisionWorld"/> to try the numbers in without playing:
/// pick a floor, aim, walk around and let the zombies move.
/// </summary>
[CustomEditor(typeof(VisionCone))]
public class VisionConeEditor : Editor
{
    const float LongestFrame = 0.1f;

    readonly VisionWorld world = new();
    TowerAsset tower;
    int floorNumber = 17, seed = 1; // a crowded floor with walls inside
    float timeSpeed = 0.4f, zombiesSeenOutside;
    double lastTime;

    public override bool RequiresConstantRepaint() => timeSpeed > 0f && world.IsReady;

    void OnEnable()
    {
        var level = FindAnyObjectByType<LevelGenerator>();
        tower = level != null ? level.Tower : null;
        if (tower == null)
        {
            var towers = AssetDatabase.FindAssets($"t:{nameof(TowerAsset)}");
            if (towers.Length > 0) tower = AssetDatabase.LoadAssetAtPath<TowerAsset>(AssetDatabase.GUIDToAssetPath(towers[0]));
        }
        lastTime = EditorApplication.timeSinceStartup;
        Rebuild();
    }

    void OnDisable() => world.Dispose();

    void Rebuild() => world.Build(tower, floorNumber, seed);

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.HelpBox("Changes made while the game is running are lost when it stops.", MessageType.None);

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Sample world (works without Play)", EditorStyles.boldLabel);
        if (tower == null)
        {
            EditorGUILayout.HelpBox("No tower with floors was found.", MessageType.Info);
            return;
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUI.BeginChangeCheck();
            floorNumber = EditorGUILayout.IntSlider("Floor", floorNumber, 1, Mathf.Max(1, tower.TotalFloors));
            bool changed = EditorGUI.EndChangeCheck();
            if (GUILayout.Button("Another one", GUILayout.Width(90f)))
            {
                seed++;
                changed = true;
            }
            if (changed) Rebuild();
        }
        timeSpeed = EditorGUILayout.Slider(new GUIContent("Time", "0 = the zombies stand still, 1 = full speed."), timeSpeed, 0f, 1f);
        zombiesSeenOutside = EditorGUILayout.Slider(new GUIContent("Zombies seen outside",
            "Only for this picture: 0 = start of a run, 35 = one Camera Feed. The real start value is in Player Settings > Vision."), zombiesSeenOutside, 0f, 100f);

        var area = GUILayoutUtility.GetAspectRect(world.Aspect);
        if (world.HandleMouse(area)) Repaint();
        if (Event.current.type == EventType.Repaint)
        {
            double now = EditorApplication.timeSinceStartup;
            float gameSeconds = Mathf.Min((float)(now - lastTime), LongestFrame) * timeSpeed;
            world.Advance(gameSeconds);
            lastTime = now;
            world.Draw(area, (VisionCone)target, zombiesSeenOutside, timeSpeed > 0f ? gameSeconds : float.MaxValue); // standing still: no trail of old aims
        }
        EditorGUILayout.LabelField("Left drag: aim.  Right drag: move the player.", EditorStyles.centeredGreyMiniLabel);
    }
}
