using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Limited-ammo gun. Aim with the mouse (or right stick), fire with left click (or right trigger).
/// Each shot pierces up to N zombies, punching a hole in a stream. Ammo refills on every new floor.
/// </summary>
public class PlayerShooter : MonoBehaviour
{
    [SerializeField, Min(0)] int maxAmmo = 6;
    [SerializeField, Min(1)] int pierce = 3;
    [SerializeField, Min(1f)] float shotSpeed = 22f;
    [SerializeField, Min(0f)] float cooldown = 0.2f;

    public int Ammo { get; private set; }
    public int MaxAmmo => maxAmmo;
    public Vector2 AimDirection { get; private set; } = Vector2.right;
    /// <summary>Disabled during floor transitions.</summary>
    public bool CanShoot { get; set; } = true;

    Transform gun;
    Transform reticle;
    float nextShot;

    public void Configure(PlayerConfig cfg)
    {
        maxAmmo = cfg.maxAmmo;
        pierce = cfg.pierce;
        shotSpeed = cfg.shotSpeed;
        cooldown = cfg.shotCooldown;
        Refill();
    }

    public void Refill() => Ammo = maxAmmo;

    void Start()
    {
        gun = DemoArt.Make("Gun", DemoArt.Triangle, transform, transform.position, new Vector2(0.18f, 0.2f),
            new Color(0.9f, 0.95f, 1f), DemoArt.OrderPlayer + 1).transform;
        reticle = DemoArt.Make("Reticle", DemoArt.Circle, null, transform.position, new Vector2(0.22f, 0.22f),
            new Color(1f, 1f, 1f, 0.55f), DemoArt.OrderDebug).transform;
        Refill();
    }

    void OnDestroy()
    {
        if (reticle != null) Destroy(reticle.gameObject);
    }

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
            gun.position = origin + AimDirection * 0.42f;
            gun.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg - 90f);
        }
        if (reticle != null) reticle.position = target;
    }

    void Fire()
    {
        Ammo--;
        nextShot = Time.unscaledTime + cooldown;
        var sr = DemoArt.Make("Shot", DemoArt.Capsule, null, (Vector2)transform.position + AimDirection * 0.4f,
            new Vector2(0.1f, 0.32f), new Color(1f, 0.95f, 0.55f), DemoArt.OrderShot);
        sr.gameObject.AddComponent<PlayerShot>().Launch(AimDirection * shotSpeed, pierce);
    }
}
