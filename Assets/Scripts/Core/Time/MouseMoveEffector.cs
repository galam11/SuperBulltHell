using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Time pushes forward while the mouse moves, like looking around in SUPERHOT: aiming is not free.
/// Influence = 1 when the mouse crosses <c>fullPushSpeed</c> screen heights per real second, and fades out after it stops.
/// Turn the component on or off on the Player prefab; its weight caps how much time it can push.
/// </summary>
public class MouseMoveEffector : TimeEffector
{
    [Tooltip("Mouse speed for the full push, in screen heights per real second. Lower = more sensitive.")]
    [SerializeField, Min(0.05f)] float fullPushSpeed = 1.5f;
    [Tooltip("Slower than this does nothing (a shaking hand), in screen heights per real second.")]
    [SerializeField, Min(0f)] float ignoredSpeed = 0.05f;
    [Tooltip("Real seconds for a full push to fade after the mouse stops.")]
    [SerializeField, Min(0.01f)] float fadeSeconds = 0.2f;

    float push;

    public override string Label => "Mouse";

    protected override float RawInfluence => push;

    protected override void OnDisable()
    {
        push = 0f;
        base.OnDisable();
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (Time.timeScale <= 0f || dt <= 0f) return;

        var mouse = Mouse.current;
        float speed = mouse != null ? mouse.delta.ReadValue().magnitude / Mathf.Max(1, Screen.height) / dt : 0f;
        float measured = speed > ignoredSpeed ? Mathf.Clamp01(speed / fullPushSpeed) : 0f;
        push = Mathf.Max(measured, push - dt / fadeSeconds); // rises at once, fades smoothly
    }
}
