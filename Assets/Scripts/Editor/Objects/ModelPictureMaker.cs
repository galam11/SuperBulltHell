using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Turns a 3D model into a 2D sprite: a side view (weapons) or the view from above (things on the floor). Draws the triangles itself in plain C#,
/// so the result does not depend on the render pipeline, lights or shaders.
/// </summary>
public static class ModelPictureMaker
{
    public const string PictureDir = "Assets/Art/Weapons";
    const int PixelsLong = 256, Padding = 4, Supersample = 3;
    const float FarPartFactor = 20f;

    /// <summary>First word found in the material's name wins.</summary>
    static readonly (string word, Color color)[] ColorsByName =
    {
        ("Wood", new(0.55f, 0.34f, 0.18f)), ("Dark", new(0.24f, 0.25f, 0.29f)), ("Black", new(0.2f, 0.21f, 0.24f)),
        ("Yellow", new(0.9f, 0.7f, 0.25f)), ("Tip", new(0.8f, 0.45f, 0.25f)), ("Red", new(0.75f, 0.2f, 0.18f)),
        ("Barrel", new(0.36f, 0.38f, 0.43f)), ("Magazine", new(0.3f, 0.31f, 0.35f)), ("Metal", new(0.58f, 0.61f, 0.67f)),
    };

    static readonly Vector3 LightDirection = new Vector3(-0.35f, 0.8f, 0.6f).normalized;

    struct Triangle
    {
        public Vector3 A, B, C;
        public Color Color;
    }

    /// <summary>Draw <paramref name="model"/> from the side, save it as a sprite and return the sprite.</summary>
    public static Sprite Make(GameObject model, bool flipX, bool flipY) =>
        Make(model, PictureDir, bounds => SideView(bounds, flipX, flipY));

    /// <summary>Draw <paramref name="model"/> as seen from above, save it in <paramref name="directory"/> and return the sprite.</summary>
    public static Sprite MakeFromAbove(GameObject model, string directory) =>
        Make(model, directory, bounds => v => { v -= bounds.center; return new Vector3(v.x, v.z, v.y); });

    static Sprite Make(GameObject model, string directory, System.Func<Bounds, System.Func<Vector3, Vector3>> view)
    {
        // Mesh data is only available while the model is imported with Read/Write on.
        string modelPath = AssetDatabase.GetAssetPath(model);
        var modelImporter = AssetImporter.GetAtPath(modelPath) as ModelImporter;
        bool unlock = modelImporter != null && !modelImporter.isReadable;
        if (unlock) model = SetReadable(modelImporter, modelPath, true);
        var triangles = Collect(model, view);
        string pictureName = model.name;
        if (unlock) SetReadable(modelImporter, modelPath, false);

        if (triangles.Count == 0)
        {
            Debug.LogError($"{pictureName} has no meshes to draw.");
            return null;
        }
        var texture = Draw(triangles);
        Directory.CreateDirectory(directory);
        string path = $"{directory}/{pictureName}.png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = true; // drawn much smaller than its pixels
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static GameObject SetReadable(ModelImporter importer, string path, bool readable)
    {
        importer.isReadable = readable;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    /// <summary>Turns points so the longest side is x, the next one y, and the camera looks along z.</summary>
    static System.Func<Vector3, Vector3> SideView(Bounds bounds, bool flipX, bool flipY)
    {
        int[] axes = { 0, 1, 2 };
        System.Array.Sort(axes, (a, b) => bounds.size[b].CompareTo(bounds.size[a]));
        return v =>
        {
            v -= bounds.center;
            return new Vector3(v[axes[0]] * (flipX ? -1f : 1f), v[axes[1]] * (flipY ? -1f : 1f), v[axes[2]]);
        };
    }

    /// <summary>All triangles of the model, turned by <paramref name="view"/>.</summary>
    static List<Triangle> Collect(GameObject model, System.Func<Bounds, System.Func<Vector3, Vector3>> view)
    {
        var triangles = new List<Triangle>();
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
        {
            var skinned = renderer as SkinnedMeshRenderer;
            Mesh mesh = skinned != null ? skinned.sharedMesh
                : renderer.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
            if (mesh == null) continue;

            var points = mesh.vertices;
            var uvs = mesh.uv;
            var bones = BoneMatrices(skinned, mesh);
            var weights = mesh.boneWeights;
            for (int i = 0; i < points.Length; i++)
                points[i] = bones != null && i < weights.Length ? Skin(points[i], weights[i], bones) : renderer.transform.TransformPoint(points[i]);

            var materials = renderer.sharedMaterials;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var material = materials.Length > 0 ? materials[Mathf.Min(s, materials.Length - 1)] : null;
                var color = ColorOf(material);
                var paint = uvs.Length == points.Length ? PaintOf(material) : null;
                var indices = mesh.GetTriangles(s);
                for (int i = 0; i < indices.Length; i += 3)
                {
                    if (paint != null)
                    {
                        var uv = (uvs[indices[i]] + uvs[indices[i + 1]] + uvs[indices[i + 2]]) / 3f;
                        color = paint.GetPixelBilinear(uv.x, uv.y);
                    }
                    triangles.Add(new Triangle { A = points[indices[i]], B = points[indices[i + 1]], C = points[indices[i + 2]], Color = color });
                }
                if (paint != null) Object.DestroyImmediate(paint);
            }
        }
        RemoveFarParts(triangles);
        if (triangles.Count == 0) return triangles;

        var bounds = new Bounds(triangles[0].A, Vector3.zero);
        foreach (var t in triangles)
        {
            bounds.Encapsulate(t.A);
            bounds.Encapsulate(t.B);
            bounds.Encapsulate(t.C);
        }
        var turn = view(bounds);
        for (int i = 0; i < triangles.Count; i++)
        {
            var t = triangles[i];
            triangles[i] = new Triangle { A = turn(t.A), B = turn(t.B), C = turn(t.C), Color = t.Color };
        }
        return triangles;
    }

    /// <summary>A readable copy of the material's texture (KayKit models take their colors from one), or null.</summary>
    static Texture2D PaintOf(Material material)
    {
        var texture = material == null ? null : material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap")
            : material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
        string path = texture != null ? AssetDatabase.GetAssetPath(texture) : "";
        if (!path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) return null;
        var copy = new Texture2D(2, 2);
        copy.LoadImage(File.ReadAllBytes(path));
        return copy;
    }

    /// <summary>The material's color. Models without colors (white materials) get one from the material's name.</summary>
    static Color ColorOf(Material material)
    {
        if (material == null) return Color.gray;
        var color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor")
            : material.HasProperty("_Color") ? material.GetColor("_Color") : Color.gray;
        bool isWhite = color.r > 0.85f && Mathf.Approximately(color.r, color.g) && Mathf.Approximately(color.g, color.b);
        if (!isWhite) return color;
        foreach (var (word, named) in ColorsByName)
            if (material.name.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0) return named;
        return new Color(0.4f, 0.42f, 0.46f);
    }

    /// <summary>
    /// Some models keep loose parts far from the rest (the revolver's speed loader is parked under it): drop triangles
    /// much further from the middle than most.
    /// </summary>
    static void RemoveFarParts(List<Triangle> triangles)
    {
        if (triangles.Count == 0) return;
        static float Median(IEnumerable<float> values)
        {
            var sorted = new List<float>(values);
            sorted.Sort();
            return sorted[sorted.Count / 2];
        }
        Vector3 Center(Triangle t) => (t.A + t.B + t.C) / 3f;
        var middle = new Vector3(Median(triangles.Select(t => Center(t).x)), Median(triangles.Select(t => Center(t).y)), Median(triangles.Select(t => Center(t).z)));
        float limit = FarPartFactor * Median(triangles.Select(t => (Center(t) - middle).magnitude));
        triangles.RemoveAll(t => (Center(t) - middle).magnitude > limit);
    }

    static Matrix4x4[] BoneMatrices(SkinnedMeshRenderer renderer, Mesh mesh)
    {
        if (renderer == null || renderer.bones.Length == 0) return null;
        var bones = renderer.bones;
        var bindposes = mesh.bindposes;
        if (bindposes.Length < bones.Length) return null;
        var matrices = new Matrix4x4[bones.Length];
        for (int i = 0; i < matrices.Length; i++)
            matrices[i] = bones[i] != null ? bones[i].localToWorldMatrix * bindposes[i] : Matrix4x4.identity;
        return matrices;
    }

    static Vector3 Skin(Vector3 v, BoneWeight w, Matrix4x4[] m) =>
        m[w.boneIndex0].MultiplyPoint3x4(v) * w.weight0 + m[w.boneIndex1].MultiplyPoint3x4(v) * w.weight1 +
        m[w.boneIndex2].MultiplyPoint3x4(v) * w.weight2 + m[w.boneIndex3].MultiplyPoint3x4(v) * w.weight3;

    static Texture2D Draw(List<Triangle> triangles)
    {
        Vector2 half = Vector2.one * 1e-4f;
        void Grow(Vector3 p) => half = Vector2.Max(half, new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)));
        foreach (var t in triangles)
        {
            Grow(t.A);
            Grow(t.B);
            Grow(t.C);
        }
        float scale = (PixelsLong - 2 * Padding) / (2f * Mathf.Max(half.x, half.y));
        int width = Mathf.CeilToInt(half.x * 2f * scale) + 2 * Padding, height = Mathf.CeilToInt(half.y * 2f * scale) + 2 * Padding;
        int w = width * Supersample, h = height * Supersample;
        scale *= Supersample;

        var pixels = new Color[w * h];
        var depth = new float[w * h];
        System.Array.Fill(depth, float.NegativeInfinity);
        Vector3 ToPixel(Vector3 p) => new(p.x * scale + w * 0.5f, p.y * scale + h * 0.5f, p.z);

        foreach (var t in triangles)
        {
            Vector3 a = ToPixel(t.A), b = ToPixel(t.B), c = ToPixel(t.C);
            float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            if (Mathf.Abs(area) < 1e-6f) continue;
            var normal = Vector3.Cross(t.B - t.A, t.C - t.A);
            normal /= Mathf.Max(normal.magnitude, 1e-20f);
            if (normal.z < 0f) normal = -normal; // the visible side faces the camera
            var color = t.Color * (0.55f + 0.6f * Mathf.Max(0f, Vector3.Dot(normal, LightDirection)));
            color.a = 1f;

            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float wa = ((b.x - px) * (c.y - py) - (b.y - py) * (c.x - px)) / area;
                    float wb = ((c.x - px) * (a.y - py) - (c.y - py) * (a.x - px)) / area;
                    float wc = 1f - wa - wb;
                    if (wa < 0f || wb < 0f || wc < 0f) continue;
                    float z = wa * a.z + wb * b.z + wc * c.z;
                    int i = y * w + x;
                    if (z <= depth[i]) continue;
                    depth[i] = z;
                    pixels[i] = color;
                }
        }

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var sum = Color.clear;
                for (int sy = 0; sy < Supersample; sy++)
                    for (int sx = 0; sx < Supersample; sx++)
                        sum += pixels[(y * Supersample + sy) * w + x * Supersample + sx];
                texture.SetPixel(x, y, sum.a > 0f
                    ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a / (Supersample * Supersample)) : Color.clear);
            }
        texture.Apply();
        return texture;
    }
}
