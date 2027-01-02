using UnityEngine;

/// <summary>
/// The SUPERHOT rule: time moves when the player moves. Reads the speed measured by
/// <see cref="PlayerMovement"/> (the one on this object, else the active player) and maps it through a curve.
/// </summary>
public class PlayerSpeedEffector : TimeEffector
{
    [Tooltip("Maps normalized speed (x) to influence (y).")]
    [SerializeField] AnimationCurve response = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    PlayerMovement player;

    public override string Label => "Moving";

    protected override float RawInfluence
    {
        get
        {
            if (player == null && !TryGetComponent(out player)) player = PlayerMovement.Instance;
            return player != null ? response.Evaluate(player.NormalizedSpeed) : 0f;
        }
    }
}
