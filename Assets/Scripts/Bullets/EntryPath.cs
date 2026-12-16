using UnityEngine;

/// <summary>
/// A walk at constant speed along two legs with a rounded corner, then standing at the end until the time is up.
/// A bullet may follow one before its normal flight, e.g. zombies that leave a door one by one, turn toward
/// their place in a row and wait there for the others.
/// </summary>
public struct EntryPath
{
    const float CornerRadius = 0.6f;

    public Vector2 From, Corner, To;
    public float Speed;
    /// <summary>Game seconds until normal flight starts, standing included. 0 = no entry path.</summary>
    public float Seconds;

    /// <summary>Distance from the corner at which the turn starts and ends.</summary>
    readonly float Radius => Mathf.Min(CornerRadius, Vector2.Distance(From, Corner), Vector2.Distance(Corner, To));

    /// <summary>Walking distance (the two legs must be at a right angle).</summary>
    public readonly float Length =>
        Vector2.Distance(From, Corner) + Vector2.Distance(Corner, To) - Radius * (2f - Mathf.PI * 0.5f);

    /// <summary>Where the walker is after <paramref name="time"/> seconds and where it is heading (zero = standing).</summary>
    public readonly Vector2 At(float time, out Vector2 direction)
    {
        Vector2 first = (Corner - From).normalized, second = (To - Corner).normalized;
        float radius = Radius, arc = radius * Mathf.PI * 0.5f;
        float distance = time * Speed;

        float straight = Vector2.Distance(From, Corner) - radius;
        if (distance < straight)
        {
            direction = first;
            return From + first * distance;
        }
        distance -= straight;
        if (distance < arc)
        {
            float angle = distance / radius;
            direction = first * Mathf.Cos(angle) + second * Mathf.Sin(angle);
            Vector2 center = Corner - first * radius + second * radius;
            return center + first * (Mathf.Sin(angle) * radius) - second * (Mathf.Cos(angle) * radius);
        }
        distance += radius - arc;
        bool arrived = distance >= Vector2.Distance(Corner, To);
        direction = arrived ? Vector2.zero : second;
        return arrived ? To : Corner + second * distance;
    }
}
