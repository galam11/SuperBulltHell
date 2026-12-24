using System;
using UnityEngine;

/// <summary>A choice of one upgrade out of a few.</summary>
[Serializable]
public class UpgradesPart : FloorPart
{
    public UpgradePool pool;
    [Tooltip("On: the stairwell opens after choosing.")]
    public bool mustChoose;

    public override bool HoldsExit => mustChoose;
    public override string Describe() => pool != null ? $"Choose 1 of {pool.choices} upgrades" : "Choose an upgrade (no pool)";

    public override FloorPartRun Play(SpecialFloorRunner floor)
    {
        if (pool == null) return null;
        floor.Upgrades.Show(floor.Floor, pool);
        return new Run { Offer = floor.Upgrades };
    }

    class Run : FloorPartRun
    {
        public UpgradeOffer Offer;

        public override bool IsDone => Offer.Choices.Count == 0;
        public override void End() => Offer.Clear();
    }
}
