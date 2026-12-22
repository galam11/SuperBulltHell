using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lets the player pick up the nearest weapon in reach with E (gamepad: west button). A weapon already in hand is
/// left in its place with the ammo it still has.
/// </summary>
[RequireComponent(typeof(PlayerShooter))]
public class WeaponPicker : MonoBehaviour
{
    [Tooltip("How close (cells) the player must be. Desks block walking, so keep it above 0.8.")]
    [SerializeField, Min(0.1f)] float reach = 1.1f;
    [SerializeField] Key pickUpKey = Key.E;

    PlayerShooter shooter;

    /// <summary>The weapon the key would pick up now, or null.</summary>
    public WeaponPickup Nearest { get; private set; }
    public Key PickUpKey => pickUpKey;

    void Awake() => shooter = GetComponent<PlayerShooter>();

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        var nearest = shooter.CanShoot ? FindNearest() : null;
        if (nearest != Nearest)
        {
            if (Nearest != null) Nearest.SetHighlighted(false);
            if (nearest != null) nearest.SetHighlighted(true);
            Nearest = nearest;
        }

        bool pressed = (Keyboard.current != null && Keyboard.current[pickUpKey].wasPressedThisFrame) ||
                       (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);
        if (pressed) PickUp();
    }

    /// <summary>Take the nearest weapon, if any is in reach.</summary>
    public void PickUp()
    {
        if (Nearest == null) return;
        var pickup = Nearest;
        var (oldWeapon, oldAmmo) = (shooter.Weapon, shooter.Ammo);
        shooter.Equip(pickup.Weapon, pickup.Ammo);
        Nearest = null;
        if (oldWeapon != null) pickup.Set(oldWeapon, oldAmmo);
        else Destroy(pickup.gameObject);
    }

    WeaponPickup FindNearest()
    {
        WeaponPickup best = null;
        float bestDistance = reach * reach;
        foreach (var pickup in WeaponPickup.All)
        {
            if (pickup.Weapon == null) continue; // its weapon asset was deleted
            float distance = ((Vector2)(pickup.transform.position - transform.position)).sqrMagnitude;
            if (distance > bestDistance) continue;
            best = pickup;
            bestDistance = distance;
        }
        return best;
    }
}
