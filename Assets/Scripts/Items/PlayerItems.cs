using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The items the player has: the ones working now and one in the pocket, used with Q (gamepad: north button).
/// Starts and ends their effects; what an effect does is up to each <see cref="ItemEffect"/>.
/// </summary>
[RequireComponent(typeof(PlayerStats), typeof(PlayerHealth), typeof(PlayerShooter))]
public class PlayerItems : MonoBehaviour
{
    [SerializeField] Key useKey = Key.Q;

    readonly List<ActiveItem> active = new();
    PlayerShooter shooter;

    public PlayerStats Stats { get; private set; }
    public PlayerHealth Health { get; private set; }
    public IReadOnlyList<ActiveItem> Active => active;
    /// <summary>The item waiting for the use key, or null.</summary>
    public ItemDefinition Pocket { get; private set; }
    public Key UseKey => useKey;

    void Awake()
    {
        Stats = GetComponent<PlayerStats>();
        Health = GetComponent<PlayerHealth>();
        shooter = GetComponent<PlayerShooter>();
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (active[i].Lifetime != ItemLifetime.Seconds) continue;
            active[i].SecondsLeft -= Time.unscaledDeltaTime;
            if (active[i].SecondsLeft <= 0f) End(i);
        }

        bool pressed = (Keyboard.current != null && Keyboard.current[useKey].wasPressedThisFrame) ||
                       (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);
        if (pressed && shooter.CanShoot) UsePocket();
    }

    /// <summary>True when taking the item from the floor would change something.</summary>
    public bool CanTake(ItemDefinition item) => item.use == ItemUse.WithKey ? item != Pocket : CanApply(item);

    /// <summary>Take an item. Returns the item that had to leave the pocket for it, or null.</summary>
    public ItemDefinition Take(ItemDefinition item)
    {
        if (item.use == ItemUse.WhenPickedUp)
        {
            Apply(item);
            return null;
        }
        var old = Pocket;
        Pocket = item;
        return old;
    }

    /// <summary>Use the item in the pocket. It stays there if it would be wasted.</summary>
    public void UsePocket()
    {
        if (Pocket == null || !CanApply(Pocket)) return;
        var item = Pocket;
        Pocket = null;
        Apply(item);
    }

    /// <summary>A new floor: items that last one floor end.</summary>
    public void EndFloor()
    {
        for (int i = active.Count - 1; i >= 0; i--)
            if (active[i].Lifetime == ItemLifetime.ThisFloor) End(i);
    }

    /// <summary>A new run: lose everything.</summary>
    public void Clear()
    {
        for (int i = active.Count - 1; i >= 0; i--) End(i);
        Pocket = null;
    }

    bool CanApply(ItemDefinition item)
    {
        bool roomForCopy = item.lifetime == ItemLifetime.Seconds || Copies(item) < item.maxCopies;
        foreach (var effect in item.effects)
            if (effect != null && (effect.Lasts ? roomForCopy : effect.IsUseful(this))) return true;
        return false;
    }

    void Apply(ItemDefinition item)
    {
        foreach (var effect in item.effects)
            if (effect != null && !effect.Lasts) effect.Apply(this);
        if (!item.HasLastingEffect) return;

        if (Copies(item) >= item.maxCopies)
        {
            // Full: the copy closest to its end starts over (only items with seconds run out by themselves).
            ActiveItem oldest = null;
            foreach (var other in active)
                if (other.Item == item && (oldest == null || other.SecondsLeft < oldest.SecondsLeft)) oldest = other;
            oldest.SecondsLeft = item.seconds;
            return;
        }
        var started = new ActiveItem(item);
        foreach (var effect in item.effects)
        {
            if (effect == null || !effect.Lasts) continue;
            effect.Apply(this);
            started.Effects.Add(effect);
        }
        active.Add(started);
    }

    void End(int index)
    {
        var ended = active[index];
        active.RemoveAt(index);
        foreach (var effect in ended.Effects) effect.Remove(this);
    }

    int Copies(ItemDefinition item)
    {
        int copies = 0;
        foreach (var other in active)
            if (other.Item == item) copies++;
        return copies;
    }
}
