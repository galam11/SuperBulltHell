using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Put this on any prefab a floor is made of (desk, tile, wall, door...) and other prefabs can appear on it or beside it. It only holds
/// the choices; <see cref="ObjectPlacer"/> rolls them and <see cref="ObjectSpawner"/> creates the objects.
/// </summary>
[DisallowMultipleComponent]
public class ObjectSpawn : MonoBehaviour
{
    /// <summary>Every enabled one, also those with nothing to spawn (Tile Alt holds what Tile asks for).</summary>
    public static readonly List<ObjectSpawn> All = new();

    [Tooltip("What this object is. The same in every look (Desk, Server Room Desk). " +
             "Objects of one kind share their groups and amounts (Tile and Tile Alt are both Tile). Empty = the prefab's name.")]
    [SerializeField] string kind = "";
    [Tooltip("Things appear inside this box around the object's center, in world units.")]
    public Vector2 area = new(0.6f, 0.6f);
    public List<SpawnGroup> groups = new();

    public bool IsUsed => groups.Exists(g => g.IsUsed);

    public string Kind => kind != "" ? kind : name.Replace("(Clone)", "");

    /// <summary><see cref="area"/> as it lies on the floor (width and height swap on a turned object).</summary>
    public Vector2 AreaOnFloor => Desk.IsSideways(transform) ? new Vector2(area.y, area.x) : area;

    /// <summary>The cells it stands on: one, or all cells of a piece of <see cref="Furniture"/>.</summary>
    public RectInt CellsOnFloor => TryGetComponent<Furniture>(out var furniture) ? furniture.CellsOnFloor
        : new RectInt(FloorGrid.CellOf(transform.position), Vector2Int.one);

    void OnEnable() => All.Add(this);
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
