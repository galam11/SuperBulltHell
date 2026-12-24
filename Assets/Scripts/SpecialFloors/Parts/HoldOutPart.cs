using System;
using UnityEngine;

/// <summary>The stairwell opens only after some time. Game time: standing still makes it last longer.</summary>
[Serializable]
public class HoldOutPart : FloorPart
{
    [Tooltip("Seconds of game time.")]
    [Min(1f)] public float seconds = 20f;
    public string goal = "Hold on";

    public override bool HoldsExit => true;
    public override string Describe() => $"Hold out {seconds:0.#} seconds";
    public override FloorPartRun Play(SpecialFloorRunner floor) => new Run { Part = this, Left = seconds };

    class Run : FloorPartRun
    {
        public HoldOutPart Part;
        public float Left;

        public override bool IsDone => Left <= 0f;
        public override string Goal => $"{Part.goal}: {Mathf.CeilToInt(Left)}";
        public override void Tick(float gameSeconds, float realSeconds) => Left -= gameSeconds;
    }
}
