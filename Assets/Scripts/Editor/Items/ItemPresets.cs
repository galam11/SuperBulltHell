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
    }

    public static readonly List<Preset> All = new()
    {
        new Preset { Name = "Serum Syringe", Fill = i =>
        {
            i.story = "The lab's serum. A second becomes long enough to think in.";
            i.use = ItemUse.WithKey; i.lifetime = ItemLifetime.Seconds; i.seconds = 4f; i.size = 0.6f;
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
            i.lifetime = ItemLifetime.ThisFloor; i.size = 0.42f;
            Stat(i, PlayerStat.MoveSpeed, 25f);
        } },
    };

    static void Stat(ItemDefinition item, PlayerStat stat, float percent) =>
        item.effects.Add(new StatEffect { stat = stat, unit = StatUnit.Percent, amount = percent });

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
