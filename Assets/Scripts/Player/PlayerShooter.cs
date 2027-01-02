using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The player's hand: aims with the mouse (or right stick) and fires the equipped <see cref="WeaponDefinition"/> with
/// left click (or right trigger). The last shot throws the weapon away; the player is then unarmed until
/// <see cref="PickupCollector"/> picks up a new one.
/// </summary>
[RequireComponent(typeof(PlayerStats))]
public class PlayerShooter : MonoBehaviour
{
    [Tooltip("Weapon in hand at the start of every run. Empty = unarmed.")]
    [SerializeField] WeaponDefinition startingWeapon;
    [Tooltip("Child that draws the held weapon.")]
    [SerializeField] WeaponView weaponView;
    [SerializeField] PlayerShot shotPrefab;
    [SerializeField] ThrownWeapon thrownPrefab;
    [Tooltip("Optional marker placed at the aim point.")]
    [SerializeField] Transform reticle;
    [Tooltip("How far from the player's center the hand holds the weapon.")]
    [SerializeField, Min(0f)] float handDistance = 0.25f;
    [Tooltip("Optional. Every shot pulses it by the weapon's time push, so the world lurches forward.")]
    [SerializeField] TimePulseEffector shotPulse;

    readonly List<Vector2> directions = new();
    WeaponFirer firer;
    PlayerStats stats;

    /// <summary>A shot left the weapon.</summary>
    public event Action Fired;
    /// <summary>The last bullet is gone and the weapon was thrown away.</summary>
    public event Action RanOut;

    /// <summary>The weapon in hand, null when unarmed.</summary>
    public WeaponDefinition Weapon => firer?.Weapon;
    public int Ammo => firer?.Ammo ?? 0;
    public Vector2 AimDirection { get; private set; } = Vector2.right;
    /// <summary>Turned off during floor transitions.</summary>
    public bool CanShoot { get; set; } = true;

    Vector2 Hand => (Vector2)transform.position + AimDirection * handDistance;

    void Awake()
    {
        stats = GetComponent<PlayerStats>();
        EquipStartingWeapon();
    }

    /// <summary>Start of a run: back to the first weapon, fully loaded.</summary>
    public void EquipStartingWeapon() => Equip(startingWeapon, startingWeapon != null ? startingWeapon.ammo : 0);

    /// <summary>Hold a weapon with this much ammo (null = unarmed). The old one is gone.</summary>
    public void Equip(WeaponDefinition weapon, int ammo)
    {
        firer = weapon != null ? new WeaponFirer(weapon, ammo) : null;
        if (weaponView != null) weaponView.Show(weapon);
    }

    /// <summary>More bullets for the weapon in hand, up to a full one.</summary>
    public void AddAmmo(int bullets) => firer?.AddAmmo(bullets);

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        UpdateAim();
        if (firer == null) return;
        if (!CanShoot)
        {
            firer.CancelBurst();
            return;
        }

        var mouse = Mouse.current;
        var pad = Gamepad.current;
        bool pressed = (mouse != null && mouse.leftButton.wasPressedThisFrame) || (pad != null && pad.rightTrigger.wasPressedThisFrame);
        bool held = (mouse != null && mouse.leftButton.isPressed) || (pad != null && pad.rightTrigger.isPressed);
        UseTrigger(pressed, held);
    }

    /// <summary>Run the weapon for this frame with the given trigger state.</summary>
    public void UseTrigger(bool pressed, bool held)
    {
        if (firer == null) return;
        int shots = firer.Advance(Time.unscaledDeltaTime, pressed, held);
        for (int i = 0; i < shots; i++) Fire(firer.Weapon);
        if (firer.Ammo <= 0) ThrowAway();
    }

    void UpdateAim()
    {
        Vector2 origin = transform.position;
        Vector2 target = origin + AimDirection * 3f;

        var pad = Gamepad.current;
        Vector2 stick = pad != null ? pad.rightStick.ReadValue() : Vector2.zero;
        var cam = Camera.main;
        if (stick.sqrMagnitude > 0.09f)
        {
            AimDirection = stick.normalized;
            target = origin + AimDirection * 3f;
        }
        else if (Mouse.current != null && cam != null)
        {
            Vector3 screen = Mouse.current.position.ReadValue();
            screen.z = -cam.transform.position.z;
            target = cam.ScreenToWorldPoint(screen);
            Vector2 to = target - origin;
            if (to.sqrMagnitude > 1e-4f) AimDirection = to.normalized;
        }

        if (weaponView != null) weaponView.Point(Hand, AimDirection);
        if (reticle != null)
        {
            reticle.position = target;
            reticle.rotation = Quaternion.identity;
        }
    }

    void Fire(WeaponDefinition weapon)
    {
        // Bullets start back at the hand (hidden under the weapon), so a zombie closer than the muzzle is hit too.
        Vector2 start = WeaponView.Muzzle(weapon, Hand, AimDirection) - AimDirection * Mathf.Max(0f, weapon.GripToMuzzle.x);
        WeaponFirer.BulletDirections(weapon, AimDirection, directions);
        foreach (var direction in directions)
            Instantiate(shotPrefab, start, Quaternion.identity).Launch(direction, weapon);
        if (shotPulse != null) shotPulse.Pulse(weapon.timePush * stats.Get(PlayerStat.ShotTimePush), weapon.timePushSeconds);
        Fired?.Invoke();
    }

    void ThrowAway()
    {
        if (thrownPrefab != null) Instantiate(thrownPrefab, Hand, Quaternion.identity).Throw(firer.Weapon, AimDirection);
        Equip(null, 0);
        RanOut?.Invoke();
    }
}
