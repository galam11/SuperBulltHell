using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// The visual of one spawn point (door, elevator, window, vent). Authored lying in the top wall and
/// <see cref="cells"/> widthInCells wide; <see cref="SpawnMarkers"/> places, rotates and stretches it.
/// When the director gave the point a pattern, the body pulses so the player sees where zombies come from.
/// </summary>
public class SpawnMarker : MonoBehaviour
{
    [Tooltip("Renderer that pulses when this spawn point is active.")]
    [SerializeField] SpriteRenderer body;
    [Tooltip("How many wall widthInCells wide the prefab is drawn (door 1, elevator 2). Wider points stretch it.")]
    [FormerlySerializedAs("cells")]
    [SerializeField, Min(1)] int widthInCells = 1;
    [SerializeField] Color activeTint = new(1f, 0.25f, 0.2f);
    [SerializeField, Min(0f)] float pulseSpeed = 6f;

    Color baseColor;

    public int WidthInCells => widthInCells;

    /// <summary>Turn the warning pulse on or off (the point has a pattern).</summary>
    public void SetWarning(bool isActive)
    {
        if (body != null) baseColor = body.color;
        enabled = isActive && body != null;
    }

    void Update()
    {
        // Real time, so markers pulse even while the world is slowed.
        float t = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed);
        body.color = Color.Lerp(baseColor, activeTint, 0.45f + 0.4f * t);
    }
}
