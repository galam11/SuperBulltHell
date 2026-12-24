using System;

/// <summary>Full HP when the floor starts.</summary>
[Serializable]
public class HealPart : FloorPart
{
    public override string Describe() => "Full HP";

    public override FloorPartRun Play(SpecialFloorRunner floor)
    {
        floor.Player.Health.Restore();
        return null;
    }
}
