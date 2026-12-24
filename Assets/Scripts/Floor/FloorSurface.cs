using System;
using UnityEngine;

/// <summary>What the floor of some cells looks like when it differs from the rest: tiles of another look, or a picture on every cell.</summary>
[Serializable]
public class FloorSurface
{
    [Tooltip("Tiles (and walls, glass) of this look. Empty = the floor's own.")]
    public EnvironmentPrefabs look;
    [Tooltip("Covers every floor cell with this picture. Empty = the tile as it is.")]
    public Sprite picture;
    [Tooltip("Colors the picture or the tile. White = as it is.")]
    public Color tint = Color.white;

    public bool SameAs(FloorSurface other) => other != null && look == other.look && picture == other.picture && tint == other.tint;

    public FloorSurface Copy() => (FloorSurface)MemberwiseClone();

    /// <summary>Dress a freshly placed 1x1 tile.</summary>
    public void ApplyTo(GameObject tile)
    {
        var art = tile.GetComponentInChildren<SpriteRenderer>();
        if (art == null) return;
        if (picture == null)
        {
            art.color *= tint;
            return;
        }
        art.sprite = picture;
        art.color = tint;
        Vector2 size = picture.bounds.size;
        art.transform.localScale = new Vector3(1f / size.x, 1f / size.y, 1f);
    }
}
