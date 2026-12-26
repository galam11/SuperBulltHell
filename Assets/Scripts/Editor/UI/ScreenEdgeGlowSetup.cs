using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Creates the picture and the prefab of the <see cref="ScreenEdgeGlow"/> (only if missing) and puts it in the open scene.</summary>
public static class ScreenEdgeGlowSetup
{
    const string PictureDir = "Assets/Art/UI", PrefabDir = "Assets/Prefabs/UI";
    const string PicturePath = PictureDir + "/Screen Edge Glow.png", PrefabPath = PrefabDir + "/Screen Edge Glow.prefab";
    const int PictureSize = 256, BorderPixels = 124; // the few pixels between the borders stay empty

    [MenuItem("SuperBulltHell/Set Up Screen Edge Glow")]
    static void SetUp()
    {
        var hud = Object.FindAnyObjectByType<HudView>();
        if (hud == null)
        {
            Debug.LogWarning("Open the Game scene first.");
            return;
        }
        ConnectScene();
        EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
    }

    /// <summary>Adds the glow under the UI object, if the scene has none, and connects it to the player.</summary>
    public static void ConnectScene()
    {
        var glow = Object.FindAnyObjectByType<ScreenEdgeGlow>();
        if (glow == null)
        {
            var parent = Object.FindAnyObjectByType<HudView>().transform;
            glow = ((GameObject)PrefabUtility.InstantiatePrefab(LoadOrCreatePrefab(), parent)).GetComponent<ScreenEdgeGlow>();
        }
        Fill(glow, "zombieProximity", Object.FindAnyObjectByType<ZombieProximityEffector>(FindObjectsInactive.Include));
    }

    static GameObject LoadOrCreatePrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (existing != null) return existing;

        var go = new GameObject("Screen Edge Glow", typeof(Canvas), typeof(CanvasScaler));
        // Overlay = above everything in the world; the OnGUI texts are drawn after it, so they stay readable.
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, GuiStyles.ReferenceHeight);
        scaler.matchWidthOrHeight = 1f;

        var frame = new GameObject("Frame", typeof(Image)).GetComponent<Image>();
        frame.transform.SetParent(go.transform, false);
        frame.rectTransform.anchorMin = Vector2.zero;
        frame.rectTransform.anchorMax = Vector2.one;
        frame.rectTransform.offsetMin = frame.rectTransform.offsetMax = Vector2.zero;
        frame.sprite = LoadOrCreatePicture();
        frame.type = Image.Type.Sliced;
        frame.fillCenter = false;
        frame.raycastTarget = false;
        frame.color = Color.clear;
        Fill(go.AddComponent<ScreenEdgeGlow>(), "frame", frame);

        Directory.CreateDirectory(PrefabDir);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    /// <summary>A white frame that fades to nothing towards the middle, cut into nine parts so it fits any screen.</summary>
    static Sprite LoadOrCreatePicture()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(PicturePath);
        if (existing != null) return existing;

        var texture = new Texture2D(PictureSize, PictureSize, TextureFormat.RGBA32, false);
        for (int y = 0; y < PictureSize; y++)
            for (int x = 0; x < PictureSize; x++)
            {
                float strength = Mathf.Clamp01(new Vector2(Depth(x), Depth(y)).magnitude);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, strength * strength));
            }
        Directory.CreateDirectory(PictureDir);
        File.WriteAllBytes(PicturePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(PicturePath);

        var importer = (TextureImporter)AssetImporter.GetAtPath(PicturePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spriteBorder = Vector4.one * BorderPixels;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed; // compression shows steps in a soft fade
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(PicturePath);
    }

    /// <summary>1 on the outer pixel, 0 from the border inwards.</summary>
    static float Depth(int pixel) =>
        Mathf.Clamp01(1f - Mathf.Min(pixel, PictureSize - 1 - pixel) / (float)BorderPixels);

    static void Fill(Object target, string property, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(property).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
