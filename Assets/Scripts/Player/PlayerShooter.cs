using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Limited-ammo gun. Aim with the mouse (or right stick), fire with left click (or right trigger).
/// Each shot pierces up to N zombies, punching a hole in a stream.
/// </summary>
public class PlayerShooter : MonoBehaviour
{
    [SerializeField] PlayerSettings settings;
    [SerializeField] PlayerShot shotPrefab;
    [Tooltip("Optional child that points toward the aim.")]
    [SerializeField] Transform gun;
    [Tooltip("Optional marker placed at the aim point.")]
    [SerializeField] Transform reticle;
    [SerializeField, Min(0f)] float gunDistance = 0.42f;
    [Tooltip("Optional. Pulsed on every shot so the world lurches forward a little.")]
    [SerializeField] TimePulseEffector shotPulse;

    public int Ammo { get; private set; }
    public int MaxAmmo => settings != null ? settings.ammoPerFloor : 0;
    public Vector2 AimDirection { get; private set; } = Vector2.right;
    /// <summary>Turned off during floor transitions.</summary>
    public bool CanShoot { get; set; } = true;

    float nextShot;

    void Awake() => Refill();

    public void Refill() => Ammo = MaxAmmo;

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        UpdateAim();

        bool fire = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
                    (Gamepad.current != null && Gamepad.current.rightTrigger.wasPressedThisFrame);
        if (fire && CanShoot && Ammo > 0 && Time.unscaledTime >= nextShot)
            Fire();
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

        if (gun != null)
        {
            gun.position = origin + AimDirection * gunDistance;
            gun.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg - 90f);
        }
        if (reticle != null)
        {
            reticle.position = target;
            reticle.rotation = Quaternion.identity;
        }
    }

    void Fire()
    {
        if (shotPrefab == null || settings == null) return;
        Ammo--;
        nextShot = Time.unscaledTime + settings.shotCooldown;
        var shot = Instantiate(shotPrefab, (Vector2)transform.position + AimDirection * gunDistance, Quaternion.identity);
        shot.Launch(AimDirection * settings.shotSpeed, settings.shotPierce, settings.shotDeskDamage);
        if (shotPulse != null) shotPulse.Pulse();
    }
}
