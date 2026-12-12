using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu: SuperBulltHell > Create Demo Scene. Builds Assets/Scenes/Demo.unity with a camera and a
/// DemoBootstrap (which builds everything else at runtime) and adds it to the build settings.
/// </summary>
public static class DemoSceneCreator
{
    const string ScenePath = "Assets/Scenes/Demo.unity";

    [MenuItem("SuperBulltHell/Create Demo Scene")]
    static void Create()
    {
        if (System.IO.File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("Demo scene exists", $"{ScenePath} already exists. Replace it?", "Replace", "Cancel"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 9.4f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.045f, 0.05f, 0.07f);
        camGo.transform.position = new Vector3(14f, 8.7f, -10f);
        camGo.AddComponent<CameraRig>();

        new GameObject("Demo").AddComponent<DemoBootstrap>();

        EditorSceneManager.SaveScene(scene, ScenePath);

        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.All(s => s.path != ScenePath))
        {
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
        Debug.Log($"Created {ScenePath}. Press Play.");
    }

    [MenuItem("SuperBulltHell/Open Demo Scene")]
    static void Open()
    {
        if (!System.IO.File.Exists(ScenePath))
        {
            Create();
            return;
        }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(ScenePath);
    }
}
