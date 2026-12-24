using System.Collections.Generic;

/// <summary>One copy of an item that works on the player right now: its own lasting effects and its rules.</summary>
public class ActiveItem
{
    readonly EffectRun effects;
    readonly List<ItemRuleRun> rules = new();

    public ItemDefinition Item { get; }
    public bool IsTimed => effects.IsTimed;
    /// <summary>Real seconds left, only when <see cref="IsTimed"/>.</summary>
    public float SecondsLeft => effects.SecondsLeft;
    public bool Ended => effects.Ended;

    public ActiveItem(PlayerItems player, ItemDefinition item)
    {
        Item = item;
        effects = new EffectRun(player, item.effects, item.lasts);
        foreach (var rule in item.rules) rules.Add(new ItemRuleRun(player, rule));
    }

    public void Restart() => effects.Restart(Item.lasts.seconds);

    public void On(PlayerEvent happened)
    {
        effects.On(happened);
        if (Ended) End();
        else foreach (var rule in rules) rule.On(happened);
    }

    public void Tick(float realSeconds)
    {
        effects.Tick(realSeconds);
        if (Ended) End();
        else foreach (var rule in rules) rule.Tick(realSeconds);
    }

    public void EndFloor()
    {
        effects.EndFloor();
        if (Ended) End();
        else foreach (var rule in rules) rule.EndFloor();
    }

    public void End()
    {
        effects.End();
        foreach (var rule in rules) rule.Stop();
    }
}
