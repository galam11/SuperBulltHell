using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The items the player has: the ones working now and one in the pocket, used with Q (gamepad: north button).
/// Passes what happens (<see cref="PlayerMonitor"/>) to the working items; what they do is up to their effects and rules.
/// </summary>
[RequireComponent(typeof(PlayerStats), typeof(PlayerHealth), typeof(PlayerShooter))]
[RequireComponent(typeof(PlayerMonitor))]
public class PlayerItems : MonoBehaviour
{
    [SerializeField] Key useKey = Key.Q;

    readonly List<ActiveItem> active = new();
    readonly List<PlayerEvent> happened = new();

    public PlayerStats Stats { get; private set; }
    public PlayerHealth Health { get; private set; }
    public PlayerShooter Shooter { get; private set; }
    public PlayerMonitor Monitor { get; private set; }
    public IReadOnlyList<ActiveItem> Active => active;
    /// <summary>The item waiting for the use key, or null.</summary>
    public ItemDefinition Pocket { get; private set; }
    public Key UseKey => useKey;

    void Awake()
    {
        Stats = GetComponent<PlayerStats>();
        Health = GetComponent<PlayerHealth>();
        Shooter = GetComponent<PlayerShooter>();
        Monitor = GetComponent<PlayerMonitor>();
    }

    void OnEnable() => Monitor.Happened += happened.Add;
    void OnDisable() => Monitor.Happened -= happened.Add;

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        // Only what happened until now: what the items cause waits for the next frame, so a chain of items can't loop forever.
        int count = happened.Count;
        for (int e = 0; e < count; e++)
            for (int i = active.Count - 1; i >= 0; i--) active[i].On(happened[e]);
        happened.RemoveRange(0, count);
        for (int i = active.Count - 1; i >= 0; i--) active[i].Tick(Time.unscaledDeltaTime);
        active.RemoveAll(a => a.Ended);

        bool pressed = (Keyboard.current != null && Keyboard.current[useKey].wasPressedThisFrame) ||
                       (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);
        if (pressed && Shooter.CanShoot) UsePocket();
    }

    /// <summary>True when taking the item from the floor would change something.</summary>
    public bool CanTake(ItemDefinition item) => item.use == ItemUse.WithKey ? item != Pocket : CanApply(item);

    /// <summary>Take an item. Returns the item that had to leave the pocket for it, or null.</summary>
    public ItemDefinition Take(ItemDefinition item)
    {
        Monitor.Raise(PlayerEvent.TookItem);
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
        Monitor.Raise(PlayerEvent.UsedPocket);
    }

    /// <summary>A new floor: what lasts one floor ends.</summary>
    public void EndFloor()
    {
        foreach (var item in active) item.EndFloor();
        active.RemoveAll(a => a.Ended);
    }

    /// <summary>A new run: lose everything.</summary>
    public void Clear()
    {
        foreach (var item in active) item.End();
        active.Clear();
        happened.Clear();
        Pocket = null;
    }

    /// <summary>How many of this item work now.</summary>
    public int Copies(ItemDefinition item)
    {
        int copies = 0;
        foreach (var other in active)
            if (other.Item == item) copies++;
        return copies;
    }

    bool CanApply(ItemDefinition item)
    {
        if (item.KeepsWorking && (item.lasts.lifetime == ItemLifetime.Seconds || Copies(item) < item.maxCopies)) return true;
        return item.effects.Exists(e => e != null && !e.Lasts && e.IsUseful(this));
    }

    void Apply(ItemDefinition item)
    {
        foreach (var effect in item.effects)
            if (effect != null && !effect.Lasts && effect.IsUseful(this)) effect.Apply(this);
        if (!item.KeepsWorking) return;

        if (Copies(item) < item.maxCopies)
        {
            active.Add(new ActiveItem(this, item));
            return;
        }
        // Full: the copy closest to its end starts over (matters only for items with seconds).
        ActiveItem oldest = null;
        foreach (var other in active)
            if (other.Item == item && (oldest == null || other.SecondsLeft < oldest.SecondsLeft)) oldest = other;
        oldest.Restart();
    }
}
