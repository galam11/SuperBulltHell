using System;
using UnityEngine;

/// <summary>Global on/off switch for in-game debug visuals (overlay, debug panel). Toggled by <see cref="DevHotkeys"/>.</summary>
public static class DebugView
{
    public static bool Visible { get; private set; }
    public static event Action<bool> Changed;

    public static void Set(bool visible)
    {
        if (Visible == visible) return;
        Visible = visible;
        Changed?.Invoke(visible);
    }

    public static void Toggle() => Set(!Visible);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Visible = false;
        Changed = null;
    }
}
