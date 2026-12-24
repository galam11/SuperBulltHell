using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>What ends one line of a <see cref="GuidePart"/>.</summary>
public enum GuideStepEnd
{
    [InspectorName("After some seconds")] Seconds = 0,
    [InspectorName("When something happens")] Event = 1,
}

[Serializable]
public class GuideStep
{
    [TextArea(1, 3)] public string text = "";
    public GuideStepEnd ends;
    [Tooltip("Real seconds.")]
    [Min(0.1f)] public float seconds = 4f;
    [Tooltip("Used when it ends with something that happens.")]
    public PlayerEvent until = PlayerEvent.StartedMoving;
}

/// <summary>Lines on the screen, one after the other: a story moment, or a lesson that waits until the player did it.</summary>
[Serializable]
public class GuidePart : FloorPart
{
    /// <summary>A line that waits for the player is shown again every frame, so it only needs to outlive one.</summary>
    const float KeepShowing = 0.5f;

    public List<GuideStep> steps = new() { new GuideStep() };
    [Tooltip("On: only in the first run since the game was opened, not after every death.")]
    public bool onlyFirstRun;
    [Tooltip("On: the stairwell opens after the last line.")]
    public bool holdsExit;

    public override bool HoldsExit => holdsExit;
    public override string Describe() => $"{steps.Count} {(steps.Count == 1 ? "line" : "lines")} of text{(onlyFirstRun ? ", first run only" : "")}";

    public override FloorPartRun Play(SpecialFloorRunner floor) =>
        steps.Count == 0 || onlyFirstRun && floor.RunNumber > 1 ? null : new Run { Part = this, Floor = floor, SecondsLeft = steps[0].seconds };

    class Run : FloorPartRun
    {
        public GuidePart Part;
        public SpecialFloorRunner Floor;
        public float SecondsLeft;
        int step;

        public override bool IsDone => step >= Part.steps.Count;

        public override void Tick(float gameSeconds, float realSeconds)
        {
            if (IsDone) return;
            var now = Part.steps[step];
            Floor.Say(now.text, KeepShowing);
            if (now.ends != GuideStepEnd.Seconds) return;
            SecondsLeft -= realSeconds;
            if (SecondsLeft <= 0f) Next();
        }

        public override void On(PlayerEvent happened)
        {
            if (!IsDone && Part.steps[step].ends == GuideStepEnd.Event && Part.steps[step].until == happened) Next();
        }

        void Next()
        {
            step++;
            if (!IsDone) SecondsLeft = Part.steps[step].seconds;
        }
    }
}
