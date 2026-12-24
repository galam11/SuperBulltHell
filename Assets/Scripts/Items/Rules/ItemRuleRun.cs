using System.Collections.Generic;
using UnityEngine;

/// <summary>One <see cref="ItemRule"/> of a working item in play: checks its conditions, counts, waits for its cooldown and runs its effects.</summary>
public class ItemRuleRun
{
    static readonly EffectDuration WhileTrue = new() { lifetime = ItemLifetime.RestOfRun };

    readonly PlayerItems player;
    readonly ItemRule rule;
    readonly List<EffectRun> runs = new();
    int seen, usedThisFloor;
    float cooldownLeft;
    bool on; // only for rules that work all the time

    public ItemRuleRun(PlayerItems player, ItemRule rule)
    {
        this.player = player;
        this.rule = rule;
    }

    public void On(PlayerEvent happened)
    {
        foreach (var run in runs) run.On(happened);
        runs.RemoveAll(r => r.Ended);
        if (rule.when != happened || rule.when == PlayerEvent.Always || !IsReady() || !ConditionsHold()) return;
        if (++seen < rule.everyNth) return;
        seen = 0;
        Fire(rule.lasts);
    }

    public void Tick(float realSeconds)
    {
        cooldownLeft -= realSeconds;
        foreach (var run in runs) run.Tick(realSeconds);
        runs.RemoveAll(r => r.Ended);
        if (rule.when != PlayerEvent.Always) return;

        bool hold = ConditionsHold();
        if (on && !hold)
        {
            on = false;
            Stop();
        }
        else if (!on && hold && IsReady())
        {
            on = true;
            Fire(WhileTrue);
        }
    }

    public void EndFloor()
    {
        usedThisFloor = 0;
        foreach (var run in runs) run.EndFloor();
        runs.RemoveAll(r => r.Ended);
    }

    /// <summary>End everything it turned on.</summary>
    public void Stop()
    {
        foreach (var run in runs) run.End();
        runs.Clear();
    }

    bool IsReady() => cooldownLeft <= 0f && (rule.timesPerFloor <= 0 || usedThisFloor < rule.timesPerFloor);

    bool ConditionsHold()
    {
        foreach (var condition in rule.conditions)
            if (condition != null && !condition.IsTrue(player)) return false;
        return true;
    }

    void Fire(EffectDuration duration)
    {
        bool worked = false;
        foreach (var effect in rule.effects)
        {
            if (effect == null || effect.Lasts || !effect.IsUseful(player)) continue;
            effect.Apply(player);
            worked = true;
        }
        if (rule.HasLastingEffect)
        {
            worked = true;
            if (runs.Count < rule.maxStacks) runs.Add(new EffectRun(player, rule.effects, duration));
            else
            {
                // Full: the oldest starts over and becomes the newest.
                var oldest = runs[0];
                oldest.Restart(duration.seconds);
                runs.RemoveAt(0);
                runs.Add(oldest);
            }
        }
        if (!worked) return; // healing at full HP does not use up the cooldown
        cooldownLeft = rule.cooldown;
        usedThisFloor++;
    }
}
