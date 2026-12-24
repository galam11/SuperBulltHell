using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>The example special floors: starting points for new ones. After that, edit the assets themselves.</summary>
public static class SpecialFloorPresets
{
    public const string FloorDir = "Assets/Settings/Special Floors";
    public const string BossPath = PickupPrefabs.BaseDir + "/Boss.prefab";
    const string WeaponDir = "Assets/Prefabs/Weapons";

    public static readonly (string name, Action<SpecialFloor> fill)[] All =
    {
        ("Roof", FillRoof),
        ("Safe Zone", FillSafeZone),
        ("Subject Zero", FillBoss),
    };

    public static SpecialFloor Create(string name, Action<SpecialFloor> fill)
    {
        if (!AssetDatabase.IsValidFolder(FloorDir)) AssetDatabase.CreateFolder("Assets/Settings", "Special Floors");
        var floor = ScriptableObject.CreateInstance<SpecialFloor>();
        // An open floor without rooms.
        floor.template = AssetDatabase.LoadAssetAtPath<FloorSettings>("Assets/Settings/Game/SafeFloorSettings.asset");
        fill(floor);
        AssetDatabase.CreateAsset(floor, AssetDatabase.GenerateUniqueAssetPath($"{FloorDir}/{name}.asset"));
        AssetDatabase.SaveAssets();
        return floor;
    }

    /// <summary>A normal floor turned into a hand-made special floor: same map, same hordes, ready to change.</summary>
    public static SpecialFloor CreateFrom(GeneratedFloor made, TowerSection section) => Create($"{section.name} {made.FloorNumber}", floor =>
    {
        floor.title = section.name.ToUpperInvariant();
        floor.template = made.Template;
        floor.environment = section.environmentOverride;
        floor.handMade = true;
        floor.layout = FloorLayout.FromGenerated(made, made.Template);
    });

    static void FillRoof(SpecialFloor floor)
    {
        floor.title = "ROOF";
        floor.openingLine = "The helicopter leaves. The only way is down.";
        floor.zombies = false;
        floor.parts.Add(new GuidePart
        {
            onlyFirstRun = true,
            steps = new List<GuideStep>
            {
                Until(PlayerEvent.StartedMoving, "Move with WASD."),
                Until(PlayerEvent.Stopped, "Now stand still, and the world almost stops with you."),
                Until(PlayerEvent.Shot, "Aim with the mouse and click to shoot. Every shot pushes time forward."),
                new() { text = "You have only a few bullets. Reach the stairwell on the other side.", seconds = 5f },
            },
        });
    }

    static void FillSafeZone(SpecialFloor floor)
    {
        floor.title = "SAFE ZONE";
        floor.openingLine = "Survivors patch you up. Take one upgrade.";
        floor.zombies = false;
        floor.parts.Add(new HealPart());
        floor.parts.Add(new SurvivorsPart());
        floor.parts.Add(new UpgradesPart { pool = AssetDatabase.LoadAssetAtPath<UpgradePool>("Assets/Settings/Game/UpgradePool.asset") });
    }

    static void FillBoss(SpecialFloor floor)
    {
        floor.title = "SUBJECT ZERO";
        floor.openingLine = "The first one the serum broke.";
        floor.zombies = false;
        floor.hordeSpeedsUp = false;
        floor.parts.Add(new BossPart
        {
            name = "Subject Zero",
            prefab = AssetDatabase.LoadAssetAtPath<Boss>(BossPath),
            hitPoints = 30,
            phases = new List<BossPhase>
            {
                new() { fromHpPercent = 100f, patterns = { Pattern("Spiral") } },
                new() { fromHpPercent = 60f, patterns = { Pattern("Double spiral") }, line = "The whole horde moves like one hand." },
                new() { fromHpPercent = 25f, patterns = { Pattern("Bloom"), Pattern("Spiral") }, pace = 1.3f, line = "It is losing control." },
            },
        });
        // The player's own bullets are not enough for a boss.
        floor.parts.Add(Weapon("Pistol", FloorAnchor.Entrance, new Vector2Int(4, 4)));
        floor.parts.Add(Weapon("Pistol", FloorAnchor.Entrance, new Vector2Int(4, -4)));
    }

    static GuideStep Until(PlayerEvent until, string text) => new() { ends = GuideStepEnd.Event, until = until, text = text };

    static PatternDefinition Pattern(string name) => AssetDatabase.LoadAssetAtPath<PatternDefinition>($"Assets/Settings/Patterns/{name}.asset");

    static PlacePart Weapon(string name, FloorAnchor from, Vector2Int offset) => new()
    {
        prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{WeaponDir}/{name}.prefab"),
        spot = new FloorSpot { from = from, offset = offset },
        againAfterSeconds = 8f,
    };
}
