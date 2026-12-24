using System.Collections.Generic;

/// <summary>Lasting effects that were turned on together, and when they end.</summary>
public class EffectRun
{
    readonly PlayerItems player;
    readonly List<ItemEffect> effects = new();
    // Copied, so what is running does not change if the asset is edited while playing.
    readonly ItemLifetime lifetime;
    readonly PlayerEvent until;

    public bool IsTimed => lifetime == ItemLifetime.Seconds;
    /// <summary>Real seconds left, only when <see cref="IsTimed"/>.</summary>
    public float SecondsLeft { get; private set; }
    public bool Ended { get; private set; }

    /// <summary>Turns on the lasting ones of <paramref name="source"/>.</summary>
    public EffectRun(PlayerItems player, List<ItemEffect> source, EffectDuration duration)
    {
        this.player = player;
        lifetime = duration.lifetime;
        until = duration.until;
        SecondsLeft = duration.seconds;
        foreach (var effect in source)
        {
            if (effect == null || !effect.Lasts) continue;
            effect.Apply(player);
            effects.Add(effect);
        }
    }

    public void Restart(float seconds) => SecondsLeft = seconds;

    public void Tick(float realSeconds)
    {
        if (!IsTimed) return;
        SecondsLeft -= realSeconds;
        if (SecondsLeft <= 0f) End();
    }

    public void On(PlayerEvent happened)
    {
        if (lifetime == ItemLifetime.UntilEvent && happened == until) End();
    }

    public void EndFloor()
    {
        if (lifetime == ItemLifetime.ThisFloor) End();
    }

    public void End()
    {
        if (Ended) return;
        Ended = true;
        foreach (var effect in effects) effect.Remove(player);
    }
}
