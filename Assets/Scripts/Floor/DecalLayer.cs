using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Flat decorations on the floor, placed from <see cref="EnvironmentPrefabs"/>: zombie splats, desk debris,
/// survivors. Cleared on every new floor. Gameplay code reaches it through <see cref="Instance"/>.
/// </summary>
public class DecalLayer : MonoBehaviour
{
    public static DecalLayer Instance { get; private set; }

    [SerializeField] LevelGenerator level;
    [Tooltip("Decals used when the floor's look has none.")]
    [FormerlySerializedAs("prefabs")]
    [SerializeField] EnvironmentPrefabs defaultPrefabs;
    [Tooltip("Oldest decals are removed past this count.")]
    [SerializeField, Min(10)] int maxDecals = 400;

    [Header("Splats")]
    [Tooltip("Random size multiplier applied to the splat prefab.")]
    [SerializeField] Vector2 splatScale = new(0.85f, 1.2f);

    [Header("Debris")]
    [SerializeField, Min(0)] int debrisPieces = 5;
    [SerializeField, Min(0f)] float debrisSpread = 0.4f;
    [Tooltip("Random size multiplier applied to each debris piece.")]
    [SerializeField] Vector2 debrisScale = new(0.6f, 1.4f);
    [Tooltip("Debris takes the desk color times a random value in this range.")]
    [SerializeField] Vector2 debrisShade = new(0.45f, 0.7f);

    Transform root;
    EnvironmentPrefabs look; // the current floor's set

    /// <summary>A slot from the current floor's look, falling back to the default set.</summary>
    public T Get<T>(System.Func<EnvironmentPrefabs, T> slot) where T : Object => EnvironmentPrefabs.Pick(look, defaultPrefabs, slot);

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void OnEnable()
    {
        if (level != null) level.Generated += OnGenerated;
    }

    void OnDisable()
    {
        if (level != null) level.Generated -= OnGenerated;
    }

    void OnGenerated(GeneratedFloor floor)
    {
        look = floor.Environment;
        Clear();
    }

    public void Clear()
    {
        if (root != null) Destroy(root.gameObject);
        root = new GameObject("Decals").transform;
        root.SetParent(transform, false);
    }

    /// <summary>Place a decal prefab; the oldest decal goes once the cap is reached.</summary>
    public T Add<T>(T prefab, Vector2 position) where T : Object
    {
        if (prefab == null) return null;
        if (root == null) Clear();
        if (root.childCount >= maxDecals) Destroy(root.GetChild(0).gameObject);
        return Instantiate(prefab, position, Quaternion.identity, root);
    }

    public void AddSplat(Vector2 position)
    {
        var splat = Add(Get(p => p.splat), position);
        if (splat != null) splat.transform.localScale *= Random.Range(splatScale.x, splatScale.y);
    }

    /// <summary>Pieces all over <paramref name="broken"/>, the space of the broken object: a longer one leaves more.</summary>
    public void AddDebris(Rect broken, Color color)
    {
        int parts = Mathf.Max(1, Mathf.RoundToInt(broken.width)) * Mathf.Max(1, Mathf.RoundToInt(broken.height));
        var inner = Vector2.Max(Vector2.zero, broken.size - Vector2.one) * 0.5f;
        for (int i = 0; i < debrisPieces * parts; i++)
        {
            var center = broken.center + new Vector2(Random.Range(-inner.x, inner.x), Random.Range(-inner.y, inner.y));
            var piece = Add(Get(p => p.debris), center + Random.insideUnitCircle * debrisSpread);
            if (piece == null) return;
            var t = piece.transform;
            t.localScale = Vector3.Scale(t.localScale,
                new Vector3(Random.Range(debrisScale.x, debrisScale.y), Random.Range(debrisScale.x, debrisScale.y), 1f));
            t.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            var shade = color * Random.Range(debrisShade.x, debrisShade.y);
            shade.a = color.a;
            piece.color = shade;
        }
    }
}
