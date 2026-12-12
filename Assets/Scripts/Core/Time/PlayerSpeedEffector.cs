using UnityEngine;

/// <summary>
/// The SUPERHOT rule: time moves when the player moves. Reads a measured speed from an
/// <see cref="ISpeedSource"/> (PlayerMovement does the measuring) and maps it through a curve.
/// </summary>
public class PlayerSpeedEffector : TimeEffector
{
    [Tooltip("Component implementing ISpeedSource. Empty = one on this object, else PlayerMovement.Instance.")]
    [SerializeField] MonoBehaviour speedSource;
    [Tooltip("Maps normalized speed (x) to influence (y).")]
    [SerializeField] AnimationCurve response = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    ISpeedSource source;

    public override string Label => "Moving";

    void OnValidate()
    {
        if (speedSource != null && speedSource is not ISpeedSource)
        {
            Debug.LogWarning($"{speedSource.GetType().Name} does not implement ISpeedSource.", this);
            speedSource = null;
        }
    }

    protected override float RawInfluence
    {
        get
        {
            source ??= speedSource as ISpeedSource ?? GetComponent<ISpeedSource>() ?? PlayerMovement.Instance;
            return source != null ? response.Evaluate(source.NormalizedSpeed) : 0f;
        }
    }
}
