using UnityEngine;

/// <summary>Draws the held weapon: puts its grip in the player's hand and turns it toward the aim.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class WeaponView : MonoBehaviour
{
    SpriteRenderer art;
    WeaponDefinition weapon;

    SpriteRenderer Art => art != null ? art : art = GetComponent<SpriteRenderer>();

    /// <summary>Show a weapon, or nothing for null.</summary>
    public void Show(WeaponDefinition shown)
    {
        weapon = shown;
        Art.enabled = weapon != null;
        if (weapon != null) Apply(Art, weapon);
    }

    /// <summary>Hold the weapon at <paramref name="hand"/>, pointing along <paramref name="aim"/>.</summary>
    public void Point(Vector2 hand, Vector2 aim)
    {
        if (weapon == null) return;
        Apply(Art, weapon); // keeps up with edits made while playing
        bool left = aim.x < 0f; // mirrored, so the weapon is never upside down
        var scale = transform.localScale;
        scale.y = Mathf.Abs(scale.y) * (left ? -1f : 1f);
        transform.localScale = scale;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
        Vector2 center = Vector2.Scale(new Vector2(0.5f, 0.5f) - weapon.gripPoint, weapon.WorldSize);
        transform.position = hand + ToWorld(center, aim) - (Vector2)transform.TransformVector(PivotToCenter(weapon));
    }

    /// <summary>Where bullets leave a weapon held at <paramref name="hand"/>.</summary>
    public static Vector2 Muzzle(WeaponDefinition weapon, Vector2 hand, Vector2 aim) => hand + ToWorld(weapon.GripToMuzzle, aim);

    /// <summary>Give a renderer the weapon's picture, tint and world size.</summary>
    public static void Apply(SpriteRenderer renderer, WeaponDefinition weapon)
    {
        renderer.sprite = weapon.picture;
        renderer.color = weapon.pictureTint;
        if (weapon.picture == null) return;
        float scale = weapon.length / Mathf.Max(weapon.picture.bounds.size.x, 1e-4f);
        renderer.transform.localScale = new Vector3(scale, scale, 1f);
    }

    static Vector3 PivotToCenter(WeaponDefinition weapon) => weapon.picture != null ? weapon.picture.bounds.center : Vector3.zero;

    /// <summary>From weapon space (x along the barrel, y up on the picture) to world space, mirrored when aiming left.</summary>
    static Vector2 ToWorld(Vector2 offset, Vector2 aim)
    {
        Vector2 up = aim.x < 0f ? new Vector2(aim.y, -aim.x) : new Vector2(-aim.y, aim.x);
        return aim * offset.x + up * offset.y;
    }
}
