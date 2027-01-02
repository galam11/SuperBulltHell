using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>SuperBulltHell > Open Game Scene.</summary>
public static class GameSceneMenu
{
    [MenuItem("SuperBulltHell/Open Game Scene")]
    static void OpenScene()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
    }
}
