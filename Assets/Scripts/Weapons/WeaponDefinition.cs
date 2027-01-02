using UnityEngine;

/// <summary>How the trigger works.</summary>
public enum WeaponFireMode
{
    /// <summary>One trigger pull per click.</summary>
    Single,
    /// <summary>Keeps firing while the button is held.</summary>
    Automatic,
}

/// <summary>
/// One weapon as an asset: its picture, how it fires, what its bullets do and how much it pushes the world's time.
/// Make and try weapons in SuperBulltHell > Weapon Builder (or in this asset's Inspector).
/// </summary>
[CreateAssetMenu(menuName = "SuperBulltHell/Weapon", fileName = "New Weapon")]
public class WeaponDefinition : ScriptableObject
{
    // No [Header]s: WeaponDefinitionEditor draws the groups.

    [Tooltip("2D picture of the weapon, seen from above, barrel pointing right.")]
    public Sprite picture;
    public Color pictureTint = Color.white;
    [Tooltip("Length of the weapon in the world, in cells (the player is about 0.45 wide).")]
    [Min(0.05f)] public float length = 0.8f;
    [Tooltip("Where the hand holds the picture (0..1 from its bottom left corner). Drag it on the picture.")]
    public Vector2 gripPoint = new(0.25f, 0.35f);
    [Tooltip("Where bullets come out of the picture (0..1 from its bottom left corner). Drag it on the picture.")]
    public Vector2 muzzlePoint = new(1f, 0.7f);

    [Tooltip("Shots in a full weapon. When they run out the player throws the weapon away.")]
    [Min(1)] public int ammo = 6;
    public WeaponFireMode fireMode = WeaponFireMode.Single;
    [Tooltip("Shots fired one after another by one trigger pull (3 = burst). Each one uses 1 ammo.")]
    [Min(1)] public int shotsPerTrigger = 1;
    [Tooltip("Real seconds between the shots of one trigger pull.")]
    [Min(0.01f)] public float burstInterval = 0.07f;
    [Tooltip("Real seconds after a trigger pull before the next one.")]
    [Min(0f)] public float cooldown = 0.2f;
    [Tooltip("Bullets that leave together in every shot (shotgun). They use 1 ammo together.")]
    [Min(1)] public int bulletsPerShot = 1;
    [Tooltip("Angle the bullets of one shot are spread over, in degrees.")]
    [Range(0f, 180f)] public float spreadAngle;
    [Tooltip("Random error added to every bullet, up to this many degrees to each side.")]
    [Range(0f, 45f)] public float randomAngle;

    [Tooltip("Bullet speed, cells per real second (bullets ignore slow time).")]
    [Min(1f)] public float bulletSpeed = 22f;
    [Tooltip("How far a bullet flies, in cells.")]
    [Min(0.5f)] public float bulletRange = 30f;
    [Tooltip("Zombies one bullet can kill before it stops.")]
    [Min(1)] public int bulletPierce = 1;
    [Tooltip("Damage a bullet deals to a desk.")]
    [Min(0)] public int bulletDeskDamage = 2;
    public Color bulletColor = new(1f, 0.95f, 0.55f);
    [Tooltip("Size of the bullet's picture and its hit area (1 = normal).")]
    [Range(0.25f, 4f)] public float bulletScale = 1f;

    [Tooltip("How hard every shot pushes the world's time: 0 = time stays slow, 1 = full speed. " +
             "The strongest push wins, so shooting while running costs nothing extra.")]
    [Range(0f, 1f)] public float timePush = 0.6f;
    [Tooltip("Real seconds until the push fades out. Longer = zombies get closer for every shot.")]
    [Min(0.01f)] public float timePushSeconds = 0.5f;

    /// <summary>Width and height of the held weapon in world units.</summary>
    public Vector2 WorldSize
    {
        get
        {
            if (picture == null) return new Vector2(length, length * 0.3f);
            Vector2 size = picture.bounds.size;
            return new Vector2(length, length * size.y / Mathf.Max(size.x, 1e-4f));
        }
    }

    /// <summary>From the hand to the muzzle, in world units (x along the barrel).</summary>
    public Vector2 GripToMuzzle => Vector2.Scale(muzzlePoint - gripPoint, WorldSize);
}
