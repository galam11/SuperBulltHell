using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Developer / presentation keys, kept apart from gameplay input:
/// R regenerates the floor, Tab toggles the debug view, P toggles the autopilot.
/// Disable this component in a release build.
/// </summary>
public class DevHotkeys : MonoBehaviour
{
    [SerializeField] RunManager run;
    [SerializeField] PathAutopilot autopilot;

    [SerializeField] Key regenerateKey = Key.R;
    [SerializeField] Key debugKey = Key.Tab;
    [SerializeField] Key autopilotKey = Key.P;

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard[debugKey].wasPressedThisFrame) DebugView.Toggle();
        if (keyboard[autopilotKey].wasPressedThisFrame && autopilot != null) autopilot.Toggle();
        if (keyboard[regenerateKey].wasPressedThisFrame && run != null) run.Regenerate();
    }
}
