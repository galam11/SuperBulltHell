using System;
using UnityEngine;

/// <summary>One piece of <see cref="Furniture"/> on a floor or in a room stamp: which prefab, where and how it is turned.</summary>
[Serializable]
public class PlacedFurniture
{
    public Furniture prefab;
    [Tooltip("Bottom-left cell it covers, after turning.")]
    public Vector2Int cell;
    [Tooltip("Turns of 90 degrees counter-clockwise (0-3).")]
    [Range(0, 3)] public int quarterTurns;
    [Tooltip("Flipped left-right before it is turned.")]
    public bool mirrored;

    /// <summary>Lies on the floor and blocks nothing (see <see cref="Furniture.IsFlat"/>).</summary>
    public bool IsFlat => prefab != null && prefab.IsFlat;

    bool Sideways => (quarterTurns & 1) == 1;
    public int Width => prefab == null ? 0 : Sideways ? prefab.Cells.y : prefab.Cells.x;
    public int Height => prefab == null ? 0 : Sideways ? prefab.Cells.x : prefab.Cells.y;
    public RectInt Rect => new(cell.x, cell.y, Width, Height);
    public Vector2 Center => new(cell.x + Width * 0.5f, cell.y + Height * 0.5f);
    public Quaternion Rotation => Quaternion.Euler(0f, 0f, 90f * (quarterTurns & 3));

    public bool Covers(Vector2Int c) => Rect.Contains(c);

    public PlacedFurniture Copy() => (PlacedFurniture)MemberwiseClone();

    public PlacedFurniture MovedBy(Vector2Int offset)
    {
        var copy = Copy();
        copy.cell += offset;
        return copy;
    }
}
