using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Pools bullets per prefab and tracks the camera bounds bullets despawn outside of.
/// Usage: <c>BulletPool.Spawn(prefab, position, velocity);</c>
/// Created automatically if no BulletPool exists in the scene.
/// </summary>
[DefaultExecutionOrder(-100)] // refresh bounds before bullets update
public class BulletPool : MonoBehaviour
{
    [SerializeField, Min(0)] int defaultCapacity = 256;
    [SerializeField, Min(1)] int maxSize = 4000;
    [Tooltip("World units outside the camera view before bullets despawn.")]
    [SerializeField, Min(0f)] float boundsMargin = 1f;

    static BulletPool instance;
    static Rect bounds = new(-1e6f, -1e6f, 2e6f, 2e6f);

    readonly Dictionary<Bullet, ObjectPool<Bullet>> pools = new();
    readonly HashSet<Bullet> active = new();

    public static BulletPool Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<BulletPool>();
                if (instance == null)
                    instance = new GameObject(nameof(BulletPool)).AddComponent<BulletPool>();
            }
            return instance;
        }
    }

    /// <summary>World units outside the camera view before bullets despawn.</summary>
    public float BoundsMargin
    {
        get => boundsMargin;
        set => boundsMargin = Mathf.Max(0f, value);
    }

    /// <summary>Bullets currently alive.</summary>
    public int ActiveCount => active.Count;

    // Reset statics when domain reload is disabled (Enter Play Mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        bounds = new Rect(-1e6f, -1e6f, 2e6f, 2e6f);
    }

    /// <summary>Spawn a bullet from the pool for <paramref name="prefab"/>.</summary>
    public static Bullet Spawn(Bullet prefab, Vector2 position, Vector2 velocity,
        float angularVelocity = 0f, float acceleration = 0f)
    {
        if (prefab == null)
        {
            Debug.LogError("BulletPool.Spawn: prefab is null.");
            return null;
        }

        var bullet = Instance.GetPool(prefab).Get();
        bullet.Launch(position, velocity, angularVelocity, acceleration);
        return bullet;
    }

    /// <summary>True if the point is inside the camera view (plus margin).</summary>
    public static bool InBounds(Vector2 position) => bounds.Contains(position);

    /// <summary>Despawn every live bullet (bombs, player death, stage end).</summary>
    public void ClearAll()
    {
        foreach (var bullet in new List<Bullet>(active))
            bullet.Despawn();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        foreach (var pool in pools.Values) pool.Dispose();
        pools.Clear();
        active.Clear();
    }

    void Update()
    {
        var cam = Camera.main;
        if (cam == null || !cam.orthographic) return;

        float halfHeight = cam.orthographicSize + boundsMargin;
        float halfWidth = cam.orthographicSize * cam.aspect + boundsMargin;
        Vector2 center = cam.transform.position;
        bounds = new Rect(center.x - halfWidth, center.y - halfHeight, halfWidth * 2f, halfHeight * 2f);
    }

    ObjectPool<Bullet> GetPool(Bullet prefab)
    {
        if (pools.TryGetValue(prefab, out var pool)) return pool;

        pool = new ObjectPool<Bullet>(
            createFunc: () =>
            {
                var bullet = Instantiate(prefab, transform);
                bullet.Pool = pools[prefab];
                return bullet;
            },
            actionOnGet: bullet =>
            {
                bullet.gameObject.SetActive(true);
                active.Add(bullet);
            },
            actionOnRelease: bullet =>
            {
                bullet.gameObject.SetActive(false);
                active.Remove(bullet);
            },
            actionOnDestroy: bullet =>
            {
                active.Remove(bullet);
                if (bullet != null) Destroy(bullet.gameObject);
            },
            collectionCheck: false,
            defaultCapacity: defaultCapacity,
            maxSize: maxSize);

        pools[prefab] = pool;
        return pool;
    }
}
