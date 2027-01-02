using UnityEngine;

/// <summary>
/// Time pushes forward as zombies get close to the player: standing still next to a horde is not safe.
/// Influence = 1 at <c>innerRadius</c> or closer, 0 at <c>outerRadius</c> or farther (closest zombie wins).
/// Turn the component on or off on the Player prefab.
/// </summary>
public class ZombieProximityEffector : TimeEffector
{
    [SerializeField, Min(0f)] float innerRadius = 0.6f;
    [SerializeField, Min(0.01f)] float outerRadius = 2f;

    float cached;
    int cachedFrame = -1;

    public override string Label => "Zombie close";

    protected override float RawInfluence
    {
        get
        {
            if (cachedFrame == Time.frameCount) return cached;
            cachedFrame = Time.frameCount;

            Vector2 p = transform.position;
            float outer2 = outerRadius * outerRadius;
            float closest2 = float.MaxValue;
            var zombies = Zombie.All;
            for (int i = 0; i < zombies.Count; i++)
            {
                float d2 = ((Vector2)zombies[i].transform.position - p).sqrMagnitude;
                if (d2 < closest2) closest2 = d2;
            }

            cached = closest2 >= outer2
                ? 0f
                : 1f - Mathf.InverseLerp(innerRadius, outerRadius, Mathf.Sqrt(closest2));
            return cached;
        }
    }
}
