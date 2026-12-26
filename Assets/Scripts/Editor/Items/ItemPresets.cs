using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>The first items of the game, also starting points for new ones in the Item Builder.</summary>
public static class ItemPresets
{
    public const string ItemDir = "Assets/Settings/Items";
    const string PictureDir = "Assets/Art/Items";

    public class Preset
    {
        /// <summary>Also the name of its picture.</summary>
        public string Name;
        public Action<ItemDefinition> Fill;
        /// <summary>Strong and lasts the whole run: offered on safe floors, not found lying around.</summary>
        public bool IsUpgrade;
    }

    public static readonly List<Preset> All = new()
    {
        new Preset { Name = "Serum Syringe", Fill = i =>
        {
            i.story = "The lab's serum. A second becomes long enough to think in.";
            i.use = ItemUse.WithKey; i.lasts = new() { lifetime = ItemLifetime.Seconds, seconds = 4f }; i.size = 0.6f;
            Stat(i, PlayerStat.TimeWhenMoving, -60f);
        } },
        new Preset { Name = "Stable Serum", Fill = i =>
        {
            i.story = "A vial from the basement, with your name on the label.";
            i.maxCopies = 3; i.size = 0.5f;
            Stat(i, PlayerStat.TimeWhenStill, -35f);
        } },
        new Preset { Name = "Security Vest", Fill = i =>
        {
            i.story = "The lobby guard won't need it anymore.";
            i.size = 0.6f;
            i.effects.Add(new ArmorEffect());
        } },
        new Preset { Name = "First Aid Kit", Fill = i =>
        {
            i.story = "Office safety rules, finally useful.";
            i.effects.Add(new HealEffect());
        } },
        new Preset { Name = "Running Shoes", Fill = i =>
        {
            i.story = "Somebody planned to go to the gym after work.";
            i.maxCopies = 2; i.size = 0.55f;
            Stat(i, PlayerStat.MoveSpeed, 12f);
        } },
        new Preset { Name = "Coffee", Fill = i =>
        {
            i.story = "Still warm. They left in a hurry.";
            i.lasts = new() { lifetime = ItemLifetime.ThisFloor }; i.size = 0.42f;
            Stat(i, PlayerStat.MoveSpeed, 25f);
        } },

        // Upgrades: they stay the whole run and work better together. Stronger than what lies on the floor.
        new Preset { Name = "Steady Hand", IsUpgrade = true, Fill = i =>
        {
            i.story = "Your pulse waits for the shot.";
            i.rules.Add(new ItemRule
            {
                when = PlayerEvent.Always,
                conditions = { new CountCondition { what = PlayerCount.SecondsStill, amount = 0.5f } },
                effects = { Percent(PlayerStat.ShotTimePush, -100f) },
            });
        } },
        new Preset { Name = "Zero Pulse", IsUpgrade = true, Fill = i =>
        {
            i.story = "The world almost stops. So does your heart.";
            Stat(i, PlayerStat.TimeWhenStill, -85f);
            i.effects.Add(new StatEffect { stat = PlayerStat.MaxHp, unit = StatUnit.Flat, amount = -1f });
        } },
        new Preset { Name = "Adrenaline", IsUpgrade = true, Fill = i =>
        {
            i.story = "Pain arrives late. Your legs don't.";
            i.rules.Add(new ItemRule
            {
                when = PlayerEvent.LostHp,
                effects = { Percent(PlayerStat.MoveSpeed, 60f) },
                lasts = new() { lifetime = ItemLifetime.Seconds, seconds = 4f },
            });
        } },
        new Preset { Name = "No Looking Back", IsUpgrade = true, Fill = i =>
        {
            i.story = "Every clean floor, a little faster.";
            i.rules.Add(new ItemRule
            {
                when = PlayerEvent.FloorCleared,
                conditions = { new CountCondition { what = PlayerCount.HitsThisFloor, compare = CountCompare.AtMost, amount = 0f } },
                effects = { Percent(PlayerStat.MoveSpeed, 10f) },
                lasts = new() { lifetime = ItemLifetime.UntilEvent, until = PlayerEvent.LostHp },
                maxStacks = 5,
            });
        } },
        new Preset { Name = "Thick Skin", IsUpgrade = true, Fill = i =>
        {
            i.story = "Something under it is getting harder.";
            i.rules.Add(new ItemRule { when = PlayerEvent.FloorStarted, effects = { new ArmorEffect() } });
        } },
        new Preset { Name = "Shockwave", IsUpgrade = true, Fill = i =>
        {
            i.story = "They feel it too.";
            i.rules.Add(new ItemRule { when = PlayerEvent.ArmorBroke, effects = { new ZombiesAroundEffect { radius = 6f } } });
        } },
        new Preset { Name = "Camera Feed", IsUpgrade = true, Fill = i =>
        {
            i.story = "The security cameras still work. Nobody else is watching.";
            i.maxCopies = 3;
            i.effects.Add(new StatEffect { stat = PlayerStat.ZombiesOutsideVision, unit = StatUnit.Flat, amount = 35f });
        } },
    };

    static void Stat(ItemDefinition item, PlayerStat stat, float percent) =>
        item.effects.Add(Percent(stat, percent));

    static StatEffect Percent(PlayerStat stat, float percent) => new() { stat = stat, unit = StatUnit.Percent, amount = percent };

    public static ItemDefinition Create(Preset preset)
    {
        var item = ScriptableObject.CreateInstance<ItemDefinition>();
        preset.Fill(item);
        item.picture = AssetDatabase.LoadAssetAtPath<Sprite>($"{PictureDir}/{preset.Name}.png");
        return Save(item, preset.Name);
    }

    public static ItemDefinition CreateEmpty() => Save(ScriptableObject.CreateInstance<ItemDefinition>(), "New Item");

    static ItemDefinition Save(ItemDefinition item, string name)
    {
        Directory.CreateDirectory(ItemDir);
        AssetDatabase.Refresh();
        AssetDatabase.CreateAsset(item, AssetDatabase.GenerateUniqueAssetPath($"{ItemDir}/{name}.asset"));
        AssetDatabase.SaveAssets();
        return item;
    }
}
