using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Pools bullets per prefab and knows the area bullets despawn outside of: the whole floor, also the part the camera
/// does not show. Without a floor, the camera view.
/// Usage: <c>BulletPool.Spawn(prefab, position, velocity);</c>
/// Created automatically if no BulletPool exists in the scene.
/// </summary>
[DefaultExecutionOrder(-100)] // refresh bounds before bullets update
public class BulletPool : MonoBehaviour
{
    [SerializeField, Min(0)] int defaultCapacity = 256;
    [SerializeField, Min(1)] int maxSize = 4000;
    [Tooltip("World units outside the floor (or the camera view when there is no floor) before bullets despawn.")]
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

    /// <summary>True if the point is on the floor, or inside the camera view when there is no floor (plus margin).</summary>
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

    void OnEnable()
    {
        CurrentFloor.Changed += UseFloor;
        UseFloor(CurrentFloor.Grid);
    }

    void OnDisable() => CurrentFloor.Changed -= UseFloor;

    void UseFloor(FloorGrid grid)
    {
        if (grid != null) bounds = WithMargin(grid.Bounds.center, grid.Bounds.size * 0.5f);
    }

    Rect WithMargin(Vector2 center, Vector2 halfSize)
    {
        halfSize += Vector2.one * boundsMargin;
        return new Rect(center - halfSize, halfSize * 2f);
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
        if (CurrentFloor.Grid != null) return;
        var cam = Camera.main;
        if (cam == null || !cam.orthographic) return;

        bounds = WithMargin(cam.transform.position, new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize));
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
