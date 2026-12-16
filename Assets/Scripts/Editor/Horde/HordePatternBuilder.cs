using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates the standard horde patterns (<see cref="PatternDefinition"/> assets). Only creates what is missing, so
/// patterns you edited are never overwritten. After that, edit the assets in the Inspector.
/// </summary>
public static class HordePatternBuilder
{
    const string PatternDir = "Assets/Settings/Patterns";

    [MenuItem("SuperBulltHell/Create Missing Horde Patterns")]
    static void CreateMissingMenu()
    {
        int created = CreateMissing();
        AssetDatabase.SaveAssets();
        Debug.Log($"Created {created} horde patterns in {PatternDir}. Tick them in a tower (pattern Inspector or Tower Builder) to use them.");
    }

    /// <summary>Create the standard patterns that have no asset yet. Existing ones are kept as they are.</summary>
    static int CreateMissing()
    {
        int created = 0;
        foreach (var (name, cost, interest, density, placement, layers) in Standard())
        {
            string path = $"{PatternDir}/{name}.asset";
            if (AssetDatabase.LoadAssetAtPath<PatternDefinition>(path) != null) continue;
            var pattern = ScriptableObject.CreateInstance<PatternDefinition>();
            pattern.cost = cost;
            pattern.interest = interest;
            pattern.density = density;
            pattern.placement = placement;
            pattern.layers = new List<PatternLayer>(layers);
            EnsureFolder();
            AssetDatabase.CreateAsset(pattern, path);
            created++;
        }
        return created;
    }

    /// <summary>Fill a new tower with every pattern in the project. A tower that already lists patterns is left alone.</summary>
    public static void AddAllTo(TowerAsset tower)
    {
        if (tower.rules.patterns.Length > 0) return;
        CreateMissing();
        var all = new List<PatternDefinition>();
        foreach (var guid in AssetDatabase.FindAssets("t:PatternDefinition"))
            all.Add(AssetDatabase.LoadAssetAtPath<PatternDefinition>(AssetDatabase.GUIDToAssetPath(guid)));
        tower.rules.patterns = all.ToArray();
        EditorUtility.SetDirty(tower);
    }

    static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(PatternDir))
            AssetDatabase.CreateFolder(Path.GetDirectoryName(PatternDir), Path.GetFileName(PatternDir));
    }

    static PatternLayer Layer(params PatternStep[] steps) => new() { steps = new List<PatternStep>(steps) };

    static PatternLayer SpiralLayer(params PatternStep[] steps) => new() { randomStartAngle = true, steps = new List<PatternStep>(steps) };

    /// <summary>Interest is slightly above cost for "showy" patterns, so the director likes them.</summary>
    static IEnumerable<(string, int cost, float interest, int density, PatternPlacement, PatternLayer[])> Standard()
    {
        // A stream of 4-6 zombies, then a pause.
        yield return ("Line", 2, 2.0f, 1, PatternPlacement.Wall, new[]
        {
            Layer(new PatternStep { speed = 1.2f, randomAngle = 25f, repeats = new(4, 6), pauseAfter = 1f }),
        });
        // 4 zombies over 60 degrees, aimed at the player.
        yield return ("Fan", 3, 3.2f, 2, PatternPlacement.Wall, new[]
        {
            Layer(new PatternStep { zombies = 4, spread = 60f, aim = PatternAim.AtPlayer, maxAimAngle = 55f, pauseAfter = 1.5f }),
        });
        // A ring out of a vent, or the half that faces the room out of a door.
        yield return ("Burst", 3, 3.0f, 2, PatternPlacement.Any, new[]
        {
            Layer(new PatternStep { shape = PatternShape.Ring, zombies = 10, speed = 0.9f, randomAngle = 180f, pauseAfter = 2f }),
        });
        // 3 rotating arms.
        yield return ("Spiral", 4, 4.6f, 3, PatternPlacement.Vent, new[]
        {
            SpiralLayer(new PatternStep { shape = PatternShape.Ring, zombies = 3, speed = 0.9f, spin = 55f, repeatDelay = 0.37f, pauseAfter = 0f }),
        });
        // A full row with one opening, marching into the room.
        yield return ("Wall with gap", 5, 5.5f, 3, PatternPlacement.Wall, new[]
        {
            Layer(new PatternStep { shape = PatternShape.Row, speed = 0.7f, pauseAfter = 2.8f }),
        });
        // Aimed volleys of 3, alternating between the top and bottom spawn.
        yield return ("Crossfire", 6, 6.8f, 3, PatternPlacement.Pair, new[]
        {
            Layer(
                new PatternStep { aim = PatternAim.AtPlayer, maxAimAngle = 70f, speed = 1.25f, repeats = new(3, 3), pauseAfter = 0.7f },
                new PatternStep { source = PatternSource.PartnerSpawn, aim = PatternAim.AtPlayer, maxAimAngle = 70f, speed = 1.25f,
                    repeats = new(3, 3), pauseAfter = 0.7f }),
        });

        // A stream that sways across the room like a garden hose.
        yield return ("Sweeper", 4, 4.8f, 2, PatternPlacement.Wall, new[]
        {
            Layer(new PatternStep { speed = 1.1f, swing = 50f, swingPeriod = 5f, repeats = new(14, 14), repeatDelay = 0.3f, pauseAfter = 1.2f }),
        });
        // Two marching rows; the second one's openings are shifted, so the player has to weave.
        yield return ("Curtain", 6, 6.9f, 3, PatternPlacement.Wall, new[]
        {
            Layer(new PatternStep { shape = PatternShape.Row, speed = 0.7f, openingWidth = 1.6f, openingShift = 1.4f,
                repeats = new(2, 2), repeatDelay = 1.6f, pauseAfter = 3.4f }),
        });
        // 4 arms whose zombies curve as they walk.
        yield return ("Pinwheel", 5, 5.9f, 3, PatternPlacement.Vent, new[]
        {
            SpiralLayer(new PatternStep { shape = PatternShape.Ring, zombies = 4, speed = 0.95f, spin = 18f, curve = 24f,
                repeats = new(8, 8), repeatDelay = 0.42f, pauseAfter = 1.1f }),
        });
        // Two spirals turning opposite ways: the arms cross and make a lattice.
        yield return ("Double spiral", 6, 7.0f, 3, PatternPlacement.Vent, new[]
        {
            SpiralLayer(new PatternStep { shape = PatternShape.Ring, zombies = 2, speed = 0.9f, spin = 60f, repeatDelay = 0.45f, pauseAfter = 0f }),
            SpiralLayer(new PatternStep { shape = PatternShape.Ring, zombies = 2, speed = 0.9f, spin = -60f, repeatDelay = 0.45f, pauseAfter = 0f }),
        });
        // Three rings, each turned half a step, like petals opening.
        yield return ("Bloom", 5, 6.0f, 3, PatternPlacement.Vent, new[]
        {
            Layer(new PatternStep { shape = PatternShape.Ring, zombies = 8, speed = 0.85f, randomAngle = 22f, turnPerRepeat = 22.5f,
                repeats = new(3, 3), repeatDelay = 0.75f, pauseAfter = 2.6f }),
        });
        // Curving fans from the top and bottom walls that close in from both sides.
        yield return ("Pincer", 6, 6.9f, 3, PatternPlacement.Pair, new[]
        {
            Layer(new PatternStep { zombies = 3, spread = 40f, angle = 30f, curve = -22f, repeats = new(3, 3), repeatDelay = 0.6f, pauseAfter = 1.8f }),
            Layer(new PatternStep { source = PatternSource.PartnerSpawn, zombies = 3, spread = 40f, angle = 30f, curve = -22f,
                repeats = new(3, 3), repeatDelay = 0.6f, pauseAfter = 1.8f }),
        });

        // Zombies creep toward the player, then break into a run.
        yield return ("Charge", 3, 3.7f, 2, PatternPlacement.Wall, new[]
        {
            Layer(new PatternStep { zombies = 3, spread = 36f, aim = PatternAim.AtPlayer, maxAimAngle = 65f, speed = 0.45f, acceleration = 2.2f,
                repeats = new(3, 3), repeatDelay = 0.8f, pauseAfter = 2.2f }),
        });
        // A flying wedge: one fast leader, a wider and slower rank behind it, then another.
        yield return ("Arrowhead", 4, 4.9f, 2, PatternPlacement.Wall, new[]
        {
            Layer(
                new PatternStep { aim = PatternAim.AtPlayer, maxAimAngle = 55f, speed = 1.3f, pauseAfter = 0.25f },
                new PatternStep { zombies = 2, spread = 20f, aim = PatternAim.AtPlayer, maxAimAngle = 55f, speed = 1.2f, pauseAfter = 0.25f },
                new PatternStep { zombies = 3, spread = 40f, aim = PatternAim.AtPlayer, maxAimAngle = 55f, speed = 1.1f, pauseAfter = 2f }),
        });
        // Four quick rows whose opening keeps moving over, so the player zigzags through them.
        yield return ("Slalom", 7, 8.1f, 3, PatternPlacement.Wall, new[]
        {
            Layer(new PatternStep { shape = PatternShape.Row, speed = 0.75f, openingWidth = 1.9f, openingShift = 2f,
                repeats = new(4, 4), repeatDelay = 1.5f, pauseAfter = 4.5f }),
        });
        // A row with one opening, and a group behind it that aims at whoever waits there.
        yield return ("Ambush", 6, 7.0f, 3, PatternPlacement.Wall, new[]
        {
            Layer(
                new PatternStep { shape = PatternShape.Row, speed = 0.7f, openingWidth = 1.8f, pauseAfter = 1.3f },
                new PatternStep { zombies = 3, spread = 30f, aim = PatternAim.AtPlayer, maxAimAngle = 65f, speed = 0.75f,
                    repeats = new(2, 2), repeatDelay = 0.6f, pauseAfter = 2.4f }),
        });
        // Arms that turn one way, then back: the safe lanes bend.
        yield return ("Zigzag", 5, 6.0f, 3, PatternPlacement.Vent, new[]
        {
            SpiralLayer(
                new PatternStep { shape = PatternShape.Ring, zombies = 4, speed = 0.9f, spin = 50f, repeats = new(5, 5), repeatDelay = 0.36f, pauseAfter = 0.36f },
                new PatternStep { shape = PatternShape.Ring, zombies = 4, speed = 0.9f, spin = -50f, repeats = new(5, 5), repeatDelay = 0.36f, pauseAfter = 0.36f }),
        });
        // Two swaying streams from the top and bottom walls that open and close like blades.
        yield return ("Scissors", 6, 7.0f, 3, PatternPlacement.Pair, new[]
        {
            Layer(new PatternStep { speed = 1f, swing = 45f, swingPeriod = 4.5f, repeats = new(16, 16), repeatDelay = 0.32f, pauseAfter = 1f }),
            Layer(new PatternStep { source = PatternSource.PartnerSpawn, speed = 1f, swing = 45f, swingPeriod = 4.5f, repeats = new(16, 16),
                repeatDelay = 0.32f, pauseAfter = 1f }),
        });
    }
}
