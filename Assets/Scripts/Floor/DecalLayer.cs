using UnityEngine;

/// <summary>
/// Flat decorations on the floor: zombie splats, desk debris, survivors. Cleared on every new floor.
/// Gameplay code reaches it through <see cref="Instance"/> so it does not need scene references.
/// </summary>
public class DecalLayer : MonoBehaviour
{
    public static DecalLayer Instance { get; private set; }

    [SerializeField] LevelGenerator level;
    [SerializeField] ArtSettings art;
    [Tooltip("Oldest decals are removed past this count.")]
    [SerializeField, Min(10)] int maxDecals = 400;

    Transform root;

    public ArtSettings Art => art;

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

    void OnGenerated(GeneratedFloor _) => Clear();

    public void Clear()
    {
        if (root != null) Destroy(root.gameObject);
        root = new GameObject("Decals").transform;
        root.SetParent(transform, false);
    }

    public SpriteRenderer Add(Vector2 position, Sprite sprite, Vector2 size, Color color, int order = SortingOrders.Decal)
    {
        if (root == null) Clear();
        if (root.childCount >= maxDecals) Destroy(root.GetChild(0).gameObject);
        return SpriteFactory.Make("Decal", sprite, root, position, size, color, order);
    }

    public void AddSplat(Vector2 position)
    {
        var splat = Add(position, art.circle, Vector2.one * Random.Range(0.35f, 0.5f), art.splat);
        splat.transform.localScale = Vector3.Scale(splat.transform.localScale, new Vector3(1f, 0.7f, 1f));
    }

    public void AddDebris(Vector2 center, Color color)
    {
        for (int i = 0; i < 5; i++)
        {
            float s = Random.Range(0.12f, 0.28f);
            var piece = Add(center + Random.insideUnitCircle * 0.4f, art.square, new Vector2(s, s * Random.Range(0.4f, 1f)),
                color * Random.Range(0.45f, 0.7f));
            piece.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }
    }
}
