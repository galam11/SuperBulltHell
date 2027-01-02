using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// A sample world for the <see cref="VisionCone"/> Inspector: a floor of the tower, generated like in the game, with its horde walking
/// on it, drawn the way the player would see it. Nothing is created in the scene.
/// </summary>
public class VisionWorld
{
    const float StepSeconds = 1f / 60f, PlayerRadius = 0.27f, ZombieRadius = 0.25f;
    const int ShadePixelsPerCell = 6;
    static readonly Color FloorA = new(0.29f, 0.31f, 0.39f), FloorB = new(0.26f, 0.28f, 0.36f), WallColor = new(0.42f, 0.32f, 0.62f),
        DeskColor = new(0.6f, 0.46f, 0.42f), GlassColor = new(0.6f, 0.85f, 1f, 0.45f), DoorColor = new(1f, 0.4f, 0.25f),
        EntranceColor = new(0.2f, 0.36f, 0.55f), ExitColor = new(0.95f, 0.76f, 0.2f), ZombieColor = new(0.4f, 0.8f, 0.3f), PlayerColor = new(0.35f, 0.6f, 1f);

    readonly PreviewHorde horde = new();
    readonly SightReach sight = new();
    readonly List<PatternPlayer> patterns = new();
    FloorGrid grid;
    Texture2D shade;
    Color[] pixels, blurred;
    float blurredBy = -1f;
    float zombieSpeed = 1f, unspent;
    int dragButton = -1;
    Vector2 eye, aim = Vector2.right;

    public bool IsReady => grid != null;

    /// <summary>Build a floor of the tower. The player stands in the middle of its safe path.</summary>
    public void Build(TowerAsset tower, int floorNumber, int seed)
    {
        grid = null;
        blurred = null;
        patterns.Clear();
        horde.Walkers.Clear();
        var run = Find<RunSettings>();
        var settings = Find<HordeSettings>();
        if (tower == null || run == null || settings == null || tower.TemplateFor(floorNumber) == null) return;

        var floor = TowerPipeline.Generate(tower, floorNumber, seed, run);
        grid = floor.Grid;
        eye = FloorGrid.Center(floor.SafePath != null ? floor.SafePath[floor.SafePath.Count / 2] : grid.Entrance);
        zombieSpeed = floor.Rules.SpeedMultiplierFor(floorNumber);
        if (floor.Director == null) return;
        foreach (var pick in floor.Director.Picks)
        {
            if (!pick.Placed) continue;
            var stage = new PatternStage { Point = pick.Point, Partner = pick.Partner, Zone = grid.Zones[pick.Zone], Grid = grid, Settings = settings };
            patterns.Add(new PatternPlayer(pick.Pattern, stage, 0f, Launch));
        }
        Advance(3f); // start with zombies all over the floor
    }

    void Launch(ZombieLaunch launch)
    {
        launch.Velocity *= zombieSpeed;
        launch.Curve *= zombieSpeed;
        launch.Acceleration *= zombieSpeed * zombieSpeed;
        if (launch.Entry.Seconds > 0f) launch.Entry = launch.Entry.Faster(zombieSpeed);
        horde.Add(launch);
    }

    /// <summary>Run the horde for some game seconds.</summary>
    public void Advance(float seconds)
    {
        if (grid == null) return;
        for (unspent += seconds; unspent >= StepSeconds; unspent -= StepSeconds)
        {
            foreach (var pattern in patterns) pattern.Advance(StepSeconds, eye);
            horde.Step(StepSeconds, grid);
        }
    }

    /// <summary>Left drag aims, right drag moves the player. True when something changed.</summary>
    public bool HandleMouse(Rect area)
    {
        if (grid == null) return false;
        int id = GUIUtility.GetControlID(FocusType.Passive);
        var e = Event.current;
        if (e.type == EventType.ContextClick && area.Contains(e.mousePosition)) e.Use(); // the right button moves the player here
        if (e.type == EventType.MouseDown && e.button <= 1 && area.Contains(e.mousePosition))
        {
            GUIUtility.hotControl = id;
            dragButton = e.button;
        }
        if (GUIUtility.hotControl != id) return false;
        if (e.type == EventType.MouseUp)
        {
            GUIUtility.hotControl = 0;
            e.Use();
            return false;
        }
        if (e.type is not (EventType.MouseDown or EventType.MouseDrag)) return false;

        var point = new Vector2((e.mousePosition.x - area.x) / area.width * grid.Width, (area.yMax - e.mousePosition.y) / area.height * grid.Height);
        if (dragButton == 1)
            eye = new Vector2(Mathf.Clamp(point.x, 1.3f, grid.Width - 1.3f), Mathf.Clamp(point.y, 1.3f, grid.Height - 1.3f));
        else if ((point - eye).sqrMagnitude > 0.01f) aim = (point - eye).normalized;
        e.Use();
        return true;
    }

    /// <summary>Width divided by height.</summary>
    public float Aspect => grid != null ? (float)grid.Width / grid.Height : 1.75f;

    /// <param name="gameSeconds">Since the last drawing, for zombies that fade out after they were seen.</param>
    /// <summary>Draw in the game's order: floor, darkness, zombies, then walls and doors, which stay bright.</summary>
    public void Draw(Rect area, VisionCone vision, float zombiesSeenOutside, float gameSeconds)
    {
        if (grid == null)
        {
            EditorGUI.HelpBox(area, "This floor can't be built. Check in SuperBulltHell > Tower Builder that its section has a template.", MessageType.Info);
            return;
        }
        float scale = area.width / grid.Width;
        sight.Trace(grid, eye);
        Rect Cell(float x, float y, float width = 1f, float height = 1f) => new(area.x + x * scale, area.yMax - (y + height) * scale, width * scale, height * scale);
        Vector3 Point(Vector2 p) => new(area.x + p.x * scale, area.yMax - p.y * scale);

        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                EditorGUI.DrawRect(Cell(x, y), (x + y) % 2 == 0 ? FloorA : FloorB);
                if (grid.Get(x, y) == CellType.Glass) EditorGUI.DrawRect(Cell(x, y), GlassColor);
            }
        foreach (var desk in grid.DeskCells) EditorGUI.DrawRect(Cell(desk.x + 0.05f, desk.y + 0.05f, 0.9f, 0.9f), DeskColor);
        foreach (var spawn in grid.SpawnPoints)
            if (spawn.IsVent && spawn.InUse) EditorGUI.DrawRect(Cell(spawn.Cell.x + 0.15f, spawn.Cell.y + 0.15f, 0.7f, 0.7f), DoorColor);
        EditorGUI.DrawRect(Cell(grid.Entrance.x, grid.Entrance.y), EntranceColor);
        EditorGUI.DrawRect(Cell(grid.Exit.x, grid.Exit.y), ExitColor);

        UpdateShade(vision);
        GUI.DrawTexture(area, shade);

        for (int i = 0; i < horde.Walkers.Count; i++)
        {
            var walker = horde.Walkers[i];
            if (!walker.Entered) continue;
            var color = ZombieColor;
            float clear = vision.Clearness(walker.Position - eye, aim, sight);
            float inSight = Mathf.Lerp(vision.OutsideVisibility(zombiesSeenOutside), 1f, clear);
            color.a = walker.Visibility = vision.Remember(walker.Visibility, inSight, gameSeconds);
            horde.Walkers[i] = walker;
            if (color.a <= 0f) continue;
            DrawZombie(Point(walker.Position), color, 1f - clear, vision, scale);
        }

        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
                if (grid.Get(x, y) == CellType.Wall) EditorGUI.DrawRect(Cell(x, y), WallColor);
        foreach (var spawn in grid.SpawnPoints)
        {
            if (spawn.IsVent || !spawn.InUse) continue;
            EditorGUI.DrawRect(spawn.IsSide ? Cell(spawn.Cell.x + 0.2f, spawn.Cell.y, 0.6f, spawn.Width) : Cell(spawn.Cell.x, spawn.Cell.y + 0.2f, spawn.Width, 0.6f), DoorColor);
        }
        Handles.color = PlayerColor;
        Handles.DrawSolidDisc(Point(eye), Vector3.forward, PlayerRadius * scale);
    }

    /// <summary>In the game the darkness lies over zombies too: outside the cone they are dimmed and smeared like the floor.</summary>
    static void DrawZombie(Vector3 at, Color color, float outside, VisionCone vision, float scale)
    {
        const int rings = 6;
        float strength = color.a * (1f - vision.Darkness.a * outside), smear = vision.Blur * outside;
        if (smear < 0.02f)
        {
            Handles.color = new Color(color.r, color.g, color.b, strength);
            Handles.DrawSolidDisc(at, Vector3.forward, ZombieRadius * scale);
            return;
        }
        float widest = ZombieRadius + smear * 0.7f, spread = ZombieRadius / widest;
        float each = 1f - Mathf.Pow(1f - Mathf.Clamp(strength * Mathf.Min(1f, 2.5f * spread * spread), 0f, 0.99f), 1f / rings);
        Handles.color = new Color(color.r, color.g, color.b, each);
        for (int i = 1; i <= rings; i++) Handles.DrawSolidDisc(at, Vector3.forward, widest * i / rings * scale);
    }

    void UpdateShade(VisionCone vision)
    {
        int width = grid.Width * ShadePixelsPerCell, height = grid.Height * ShadePixelsPerCell;
        if (shade == null || shade.width != width || shade.height != height)
        {
            Dispose();
            shade = new Texture2D(width, height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            pixels = new Color[width * height];
        }
        if (blurred == null || blurredBy != vision.Blur) blurred = BlurFloor(width, height, blurredBy = vision.Blur);
        var darkness = vision.Darkness;
        var solid = new Color(darkness.r, darkness.g, darkness.b);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var offset = new Vector2(x + 0.5f, y + 0.5f) / ShadePixelsPerCell - eye;
                var color = Color.Lerp(blurred[y * width + x], solid, darkness.a);
                color.a = 1f - vision.Clearness(offset, aim, sight);
                pixels[y * width + x] = color;
            }
        shade.SetPixels(pixels);
        shade.Apply();
    }

    /// <summary>The floor and what stands on it, smeared like in VisionCone.shader.</summary>
    Color[] BlurFloor(int width, int height, float cells)
    {
        var picture = new Color[width * height];
        for (int i = 0; i < picture.Length; i++)
        {
            var cell = new Vector2Int(i % width / ShadePixelsPerCell, i / width / ShadePixelsPerCell);
            picture[i] = grid.DeskCells.Contains(cell) ? DeskColor : cell == grid.Entrance ? EntranceColor : cell == grid.Exit ? ExitColor
                : (cell.x + cell.y) % 2 == 0 ? FloorA : FloorB;
            if (grid.Get(cell) == CellType.Glass) picture[i] = Color.Lerp(picture[i], new Color(GlassColor.r, GlassColor.g, GlassColor.b), GlassColor.a);
        }
        int reach = Mathf.CeilToInt(cells * ShadePixelsPerCell);
        if (reach == 0) return picture;
        return Smear(Smear(picture, true), false);

        Color[] Smear(Color[] from, bool sideways)
        {
            var to = new Color[from.Length];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    var sum = Color.clear;
                    float total = 0f;
                    for (int d = -reach; d <= reach; d++)
                    {
                        int fromX = Mathf.Clamp(sideways ? x + d : x, 0, width - 1), fromY = Mathf.Clamp(sideways ? y : y + d, 0, height - 1);
                        float part = d / (cells * ShadePixelsPerCell), weight = Mathf.Exp(-2f * part * part);
                        sum += from[fromY * width + fromX] * weight;
                        total += weight;
                    }
                    to[y * width + x] = sum / total;
                }
            return to;
        }
    }

    public void Dispose()
    {
        if (shade != null) Object.DestroyImmediate(shade);
    }

    static T Find<T>() where T : ScriptableObject
    {
        var found = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
        return found.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(found[0])) : null;
    }
}
