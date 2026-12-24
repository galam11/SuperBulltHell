using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Lets the player take the nearest weapon or item in reach with E (gamepad: west button).</summary>
[RequireComponent(typeof(PlayerShooter), typeof(PlayerStats))]
public class PickupCollector : MonoBehaviour
{
    [SerializeField] Key pickUpKey = Key.E;

    PlayerStats stats;

    public PlayerShooter Shooter { get; private set; }
    public PlayerItems Items { get; private set; }
    /// <summary>The nearest thing in reach, or null. It may be useless right now (<see cref="CanTakeNearest"/>).</summary>
    public Pickup Nearest { get; private set; }
    public bool CanTakeNearest => Nearest != null && Nearest.CanBeTakenBy(this);
    public Key PickUpKey => pickUpKey;

    void Awake()
    {
        Shooter = GetComponent<PlayerShooter>();
        Items = GetComponent<PlayerItems>();
        stats = GetComponent<PlayerStats>();
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        var nearest = Shooter.CanShoot ? FindNearest() : null;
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

    /// <summary>Take the nearest thing, if it is of any use.</summary>
    public void PickUp()
    {
        if (!CanTakeNearest) return;
        var pickup = Nearest;
        Nearest = null;
        pickup.GiveTo(this);
    }

    Pickup FindNearest()
    {
        Pickup best = null;
        float reach = stats.Get(PlayerStat.PickupReach);
        float bestDistance = reach * reach;
        foreach (var pickup in Pickup.All)
        {
            if (!pickup.HasContent) continue;
            float distance = ((Vector2)(pickup.transform.position - transform.position)).sqrMagnitude;
            if (distance > bestDistance) continue;
            best = pickup;
            bestDistance = distance;
        }
        return best;
    }
}
