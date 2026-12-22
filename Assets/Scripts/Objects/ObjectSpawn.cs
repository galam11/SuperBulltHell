using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Put this on any prefab a floor is made of (desk, tile, wall, door...) and other prefabs can appear on it. It only holds
/// the choices; <see cref="ObjectPlacer"/> rolls them and <see cref="ObjectSpawner"/> creates the objects.
/// </summary>
[DisallowMultipleComponent]
public class ObjectSpawn : MonoBehaviour
{
    /// <summary>Every enabled one that has something to spawn.</summary>
    public static readonly List<ObjectSpawn> All = new();

    [Tooltip("Things appear inside this box around the object's center, in world units.")]
    public Vector2 area = new(0.6f, 0.6f);
    public List<SpawnGroup> groups = new();

    public bool IsUsed => groups.Exists(g => g.IsUsed);

    void OnEnable()
    {
        if (IsUsed) All.Add(this);
    }

    void OnDisable() => All.Remove(this);

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, area);
    }

    // Reset statics when domain reload is disabled (Enter Play Mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();
}
