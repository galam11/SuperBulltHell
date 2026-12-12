using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Each press of the spawn button (default: E key / gamepad north button) clears the old wave
/// and its bullets, then spawns Min..Max random enemies at random spots on screen.
/// Can also be called from a UI Button via SpawnWave() or SpawnRandom().
/// Enemy lifetime runs on game time, so it is slowed by the time-slow mechanic.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Tooltip("Prefabs to pick from at random (e.g. objects with a BulletEmitter).")]
    [SerializeField] GameObject[] enemyPrefabs;

    [Header("Input")]
    [SerializeField] InputAction spawnAction = new("Spawn Enemy", InputActionType.Button);
    [Tooltip("Each press spawns a random count between Min and Max (inclusive).")]
    [SerializeField, Min(1)] int minPerPress = 3;
    [SerializeField, Min(1)] int maxPerPress = 5;
    [Tooltip("Remove existing enemies before spawning the new wave.")]
    [SerializeField] bool clearEnemiesOnPress = true;
    [Tooltip("Remove all bullets on screen before spawning the new wave.")]
    [SerializeField] bool clearBulletsOnPress = true;

    [Header("Spawn Area (viewport, 0..1)")]
    [SerializeField] Vector2 areaMin = new(0.1f, 0.55f);
    [SerializeField] Vector2 areaMax = new(0.9f, 0.92f);
    [Tooltip("Don't spawn closer than this to the player (world units).")]
    [SerializeField, Min(0f)] float minDistanceFromPlayer = 2.5f;

    [Header("Limits")]
    [SerializeField, Min(1)] int maxEnemies = 10;
    [Tooltip("Game-time seconds before an enemy is removed. 0 = lives forever.")]
    [SerializeField, Min(0f)] float enemyLifetime = 15f;

    const int PositionAttempts = 10;

    readonly List<GameObject> alive = new();

    public int AliveCount
    {
        get
        {
            alive.RemoveAll(e => e == null);
            return alive.Count;
        }
    }

    void Reset()
    {
        spawnAction = new InputAction("Spawn Enemy", InputActionType.Button);
        AddDefaultBindings();
    }

    void Awake()
    {
        if (spawnAction.bindings.Count == 0) AddDefaultBindings();
    }

    void AddDefaultBindings()
    {
        spawnAction.AddBinding("<Keyboard>/e");
        spawnAction.AddBinding("<Gamepad>/buttonNorth");
    }

    void OnEnable()
    {
        spawnAction.performed += OnSpawnPressed;
        spawnAction.Enable();
    }

    void OnDisable()
    {
        spawnAction.performed -= OnSpawnPressed;
        spawnAction.Disable();
    }

    void OnSpawnPressed(InputAction.CallbackContext _)
    {
        if (Time.timeScale <= 0f) return; // paused
        SpawnWave();
    }

    /// <summary>Clear (optional) and spawn a new wave of Min..Max random enemies.</summary>
    public void SpawnWave()
    {
        if (clearEnemiesOnPress) ClearEnemies();
        if (clearBulletsOnPress) BulletPool.Instance.ClearAll();

        int count = Random.Range(minPerPress, Mathf.Max(minPerPress, maxPerPress) + 1);
        for (int i = 0; i < count; i++)
            SpawnRandom();
    }

    /// <summary>Spawn one random enemy. Returns null if at the limit or nothing to spawn.</summary>
    public GameObject SpawnRandom()
    {
        if (enemyPrefabs == null || enemyPrefabs.Length == 0)
        {
            Debug.LogWarning("EnemySpawner: no enemy prefabs assigned.", this);
            return null;
        }
        if (AliveCount >= maxEnemies) return null;

        var prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
        if (prefab == null) return null;

        var enemy = Instantiate(prefab, RandomPosition(), Quaternion.identity, transform);
        alive.Add(enemy);
        if (enemyLifetime > 0f) Destroy(enemy, enemyLifetime);
        return enemy;
    }

    /// <summary>Remove every spawned enemy.</summary>
    public void ClearEnemies()
    {
        foreach (var enemy in alive)
            if (enemy != null) Destroy(enemy);
        alive.Clear();
    }

    Vector3 RandomPosition()
    {
        var cam = Camera.main;
        if (cam == null) return transform.position;

        var player = PlayerMovement.Instance;
        Vector3 position = transform.position;

        for (int i = 0; i < PositionAttempts; i++)
        {
            var viewport = new Vector3(
                Random.Range(areaMin.x, areaMax.x),
                Random.Range(areaMin.y, areaMax.y),
                cam.nearClipPlane);
            position = cam.ViewportToWorldPoint(viewport);
            position.z = 0f;

            if (player == null ||
                Vector2.Distance(position, player.transform.position) >= minDistanceFromPlayer)
                break;
        }
        return position;
    }
}
