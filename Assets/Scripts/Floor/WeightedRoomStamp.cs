using System;
using UnityEngine;

/// <summary>
/// A room stamp as one floor template uses it: the stamp and how often this template picks it.
/// The weight lives on the template, not the stamp, so one stamp can be common on one floor and rare on another.
/// </summary>
[Serializable]
public class WeightedRoomStamp
{
    public RoomStamp stamp;
    [Tooltip("How often this template picks the stamp, relative to its other stamps. 0 = never.")]
    [Min(0f)] public float weight = 1f;

    public bool IsUsable => stamp != null && stamp.IsValid && weight > 0f;
}
