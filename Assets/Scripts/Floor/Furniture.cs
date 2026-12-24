using UnityEngine;

/// <summary>
/// Makes a prefab paintable on floors and room stamps as one piece of any size in cells. With a <see cref="Desk"/> on it, it blocks
/// the way (a car, a long table); without one it lies flat on the floor (parking lines, a mat) and other things may stand on it. The prefab is drawn unturned: <see cref="cells"/> wide and high around its center.
/// </summary>
[DisallowMultipleComponent]
public class Furniture : MonoBehaviour
{
    [Tooltip("Cells it takes on the floor (width, height) before it is turned.")]
    [SerializeField] Vector2Int cells = Vector2Int.one;

    public Vector2Int Cells => Vector2Int.Max(Vector2Int.one, cells);

    /// <summary>Lies on the floor and blocks nothing.</summary>
    public bool IsFlat => !TryGetComponent<Desk>(out _);

    /// <summary>The cells under this copy where it stands now.</summary>
    public RectInt CellsOnFloor
    {
        get
        {
            var size = Desk.IsSideways(transform) ? new Vector2Int(Cells.y, Cells.x) : Cells;
            Vector2 corner = (Vector2)transform.position - (Vector2)size * 0.5f;
            return new RectInt(Vector2Int.RoundToInt(corner), size);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(Cells.x, Cells.y));
    }
}
