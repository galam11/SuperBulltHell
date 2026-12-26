using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Colors the frame of the screen to show what is happening to the player: blue while time is slow, red when a zombie
/// is close. The more it happens, the stronger the color. Only displays: it reads the time scale and the closest zombie.
/// </summary>
[DefaultExecutionOrder(200)] // after the TimeManager has set this frame's time scale
public class ScreenEdgeGlow : MonoBehaviour
{
    [Tooltip("The picture stretched over the screen. Only its frame is drawn, the middle stays empty.")]
    [SerializeField] Image frame;
    [Tooltip("Measures the closest zombie. Red also works while that component is off, it then just does not push time.")]
    [SerializeField] ZombieProximityEffector zombieProximity;

    [Header("Look")]
    [SerializeField] Color slowTimeColor = new(0.15f, 0.5f, 1f);
    [SerializeField] Color zombieCloseColor = new(1f, 0.1f, 0.08f);
    [Tooltip("How visible the blue is at the very edge if time stops completely.")]
    [SerializeField, Range(0f, 1f)] float slowTimeStrength = 0.45f;
    [Tooltip("How visible the red is at the very edge when a zombie touches the player.")]
    [SerializeField, Range(0f, 1f)] float zombieCloseStrength = 0.8f;
    [Tooltip("How far the color reaches into the screen, on a screen 1080 high.")]
    [SerializeField, Range(10f, 400f)] float thickness = 130f;

    [Header("Fade (real seconds)")]
    [Tooltip("About how long the color takes to get stronger.")]
    [SerializeField, Min(0f)] float fadeInSeconds = 0.12f;
    [Tooltip("About how long the color takes to get weaker. Longer than the fade in, so it does not flicker.")]
    [SerializeField, Min(0f)] float fadeOutSeconds = 0.35f;

    float slowTime, zombieClose; // what is shown now, 0..1

    void OnEnable()
    {
        slowTime = zombieClose = 0f;
        ApplyThickness();
        Show();
        if (frame != null) frame.enabled = true;
    }

    void OnDisable()
    {
        if (frame != null) frame.enabled = false;
    }

    void OnValidate() => ApplyThickness();

    void Update()
    {
        if (Time.timeScale <= 0f) return; // paused: keep the picture as it is
        slowTime = Fade(slowTime, SlowTimeNow());
        zombieClose = Fade(zombieClose, zombieProximity != null ? zombieProximity.Influence : 0f);
        Show();
    }

    /// <summary>0 = time runs at full speed, 1 = time stands still.</summary>
    static float SlowTimeNow()
    {
        var time = TimeManager.Instance;
        return time != null && time.isActiveAndEnabled ? Mathf.Clamp01(1f - Time.timeScale / time.FullTimeScale) : 0f;
    }

    float Fade(float shown, float target)
    {
        float seconds = target > shown ? fadeInSeconds : fadeOutSeconds;
        return seconds > 0f ? Mathf.Lerp(shown, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime / seconds)) : target;
    }

    void Show()
    {
        if (frame == null) return;
        // Red takes the place of blue as the zombie gets closer.
        float red = zombieClose * zombieCloseStrength;
        float blue = slowTime * slowTimeStrength * (1f - zombieClose);
        float alpha = red + blue;
        var color = alpha > 0f ? Color.Lerp(slowTimeColor, zombieCloseColor, red / alpha) : slowTimeColor;
        color.a = alpha;
        frame.color = color;
    }

    void ApplyThickness()
    {
        if (frame == null || frame.sprite == null) return;
        frame.pixelsPerUnitMultiplier = frame.sprite.border.x / thickness;
    }
}
