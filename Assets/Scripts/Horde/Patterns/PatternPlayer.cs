using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Plays a <see cref="PatternDefinition"/> on a <see cref="PatternStage"/>: decides when each zombie comes out,
/// where and how fast, and hands it to an emit callback. Plain C#, shared by <see cref="HordeEmitter"/> in the
/// game and by the pattern Inspector's preview.
/// Spacing is derived from the zombie size: volleys are at least PitchAlong apart, and fans / rings start far
/// enough back that side-by-side zombies are PitchAcross apart when they enter the room. A row starts as one
/// point in the doorway and opens into a straight line while it walks.
/// </summary>
public class PatternPlayer
{
    const float WallDepth = 0.6f;      // how far behind the wall face a stream starts
    const float MaxBackOffset = 2.2f;
    const float VentRadius = 0.35f;
    const float RingWallAngle = 80f;   // rings from a wall keep only zombies within this of "into the room"
    const float RowEdge = 0.4f;
    const float RowStartDepth = 0.3f;  // rows start in the doorway itself
    const int MaxCellsBeforeOpening = 4;
    const int MaxVolleysPerFrame = 8;

    struct LayerState
    {
        public int Step, Repeat, RepeatCount;
        public float Timer, Time, Spin, StepAngle, Opening;
    }

    readonly PatternDefinition definition;
    readonly PatternStage stage;
    readonly Action<ZombieLaunch> emit;
    readonly List<float> slots = new();
    LayerState[] states = Array.Empty<LayerState>();

    public PatternPlayer(PatternDefinition definition, PatternStage stage, float startDelay, Action<ZombieLaunch> emit)
    {
        this.definition = definition;
        this.stage = stage;
        this.emit = emit;
        Restart(startDelay);
    }

    /// <summary>Start over from the first step of every layer.</summary>
    public void Restart(float startDelay = 0f)
    {
        states = new LayerState[definition.layers.Count];
        for (int i = 0; i < states.Length; i++)
        {
            var layer = definition.layers[i];
            states[i].Timer = startDelay + layer.startDelay;
            states[i].Spin = layer.randomStartAngle ? Random.Range(0f, 360f) : 0f;
            BeginStep(ref states[i], layer, 0);
        }
    }

    /// <summary>Advance by <paramref name="dt"/> game seconds. <paramref name="target"/> = the player's position.</summary>
    public void Advance(float dt, Vector2? target)
    {
        if (dt <= 0f) return;
        if (states.Length != definition.layers.Count) Restart(); // layers were added / removed while playing
        for (int i = 0; i < states.Length; i++)
            AdvanceLayer(ref states[i], definition.layers[i], dt, target);
    }

    void AdvanceLayer(ref LayerState state, PatternLayer layer, float dt, Vector2? target)
    {
        if (layer.steps.Count == 0) return;
        if (state.Step >= layer.steps.Count) BeginStep(ref state, layer, 0); // steps were removed while playing

        state.Time += dt;
        state.Spin = Mathf.Repeat(state.Spin + layer.steps[state.Step].spin * dt, 360f);
        state.Timer -= dt;
        int volleys = 0;
        while (state.Timer <= 0f && volleys++ < MaxVolleysPerFrame)
        {
            var step = layer.steps[state.Step];
            Fire(step, state, target);
            float tightest = stage.Settings.PitchAlong / SpeedOf(step);
            float wait = Mathf.Max(tightest, step.repeatDelay);
            if (++state.Repeat >= state.RepeatCount)
            {
                wait = Mathf.Max(wait, step.pauseAfter);
                BeginStep(ref state, layer, (state.Step + 1) % layer.steps.Count);
            }
            state.Timer += wait;
        }
        if (state.Timer < 0f) state.Timer = 0f;
    }

    static void BeginStep(ref LayerState state, PatternLayer layer, int index)
    {
        state.Step = index;
        state.Repeat = 0;
        if (index >= layer.steps.Count) return;
        var step = layer.steps[index];
        state.RepeatCount = Random.Range(step.repeats.x, Mathf.Max(step.repeats.x, step.repeats.y) + 1);
        state.StepAngle = Random.Range(-step.randomAngle, step.randomAngle);
        state.Opening = Random.value;
    }

    void Fire(PatternStep step, in LayerState state, Vector2? target)
    {
        var from = step.source == PatternSource.PartnerSpawn && stage.Partner != null ? stage.Partner : stage.Point;
        float turn = step.angle + state.StepAngle + state.Spin + step.turnPerRepeat * state.Repeat;
        if (step.swing > 0f) turn += step.swing * Mathf.Sin(state.Time * Mathf.PI * 2f / Mathf.Max(0.1f, step.swingPeriod));

        switch (step.shape)
        {
            case PatternShape.Row: FireRow(step, state, from); break;
            case PatternShape.Ring: FireRing(step, from, turn, target); break;
            default: FireFan(step, from, turn, target); break;
        }
    }

    void FireFan(PatternStep step, SpawnPoint from, float turn, Vector2? target)
    {
        int count = Mathf.Max(1, step.zombies);
        float gap = count > 1 ? step.spread / (count - 1) : 0f;
        float back = count > 1 ? BackOffset(gap) : from.IsVent ? VentRadius : WallDepth;
        Vector2 origin = from.IsVent ? from.Mouth : from.Mouth - from.Inward * back;
        Vector2 center = Rotate(Aim(step, from, origin, target), turn);
        for (int i = 0; i < count; i++)
        {
            Vector2 direction = Rotate(center, gap * (i - (count - 1) * 0.5f));
            Emit(step, from.IsVent ? origin + direction * back : origin, direction);
        }
    }

    void FireRing(PatternStep step, SpawnPoint from, float turn, Vector2? target)
    {
        int count = Mathf.Max(1, step.zombies);
        float gap = 360f / count;
        float back = BackOffset(gap);
        Vector2 origin = from.IsVent ? from.Mouth : from.Mouth - from.Inward * Mathf.Max(WallDepth, back);
        Vector2 first = Rotate(Aim(step, from, origin, target), turn);
        for (int i = 0; i < count; i++)
        {
            Vector2 direction = Rotate(first, gap * i);
            if (from.IsVent) Emit(step, origin + direction * back, direction);
            else if (Vector2.Angle(direction, from.Inward) <= RingWallAngle) Emit(step, origin, direction);
        }
    }

    /// <summary>Across the zone from the top / bottom walls, across the room height from the side walls.</summary>
    void FireRow(PatternStep step, in LayerState state, SpawnPoint from)
    {
        if (from.IsVent) return; // a row would appear out of nowhere in the middle of the room
        bool side = from.IsSide;
        float min = side ? 1f + RowEdge : stage.Zone.MinX + RowEdge;
        float max = side ? stage.Grid.Height - 1f - RowEdge : stage.Zone.MaxX + 1f - RowEdge;

        float width = step.openingWidth > 0f ? step.openingWidth : stage.Settings.wallGapWidth;
        int openings = Mathf.Clamp(step.openings, 1, Mathf.Max(1, Mathf.FloorToInt((max - min) / (width * 1.5f))));
        float section = (max - min) / openings; // each opening moves inside its own section
        float room = Mathf.Max(0.01f, section - width);
        float slide = Mathf.PingPong(state.Opening + step.openingShift * state.Repeat / room, 1f);
        float firstOpening = min + width * 0.5f + room * slide;
        float halfOpening = width * 0.5f + stage.Settings.bodySize.x * 0.5f;

        slots.Clear();
        for (float t = min; t <= max; t += stage.Settings.PitchAcross)
        {
            bool open = false;
            for (int i = 0; i < openings && !open; i++)
                open = Mathf.Abs(t - (firstOpening + section * i)) <= halfOpening;
            if (!open) slots.Add(t);
        }
        SendRow(step, from);
    }

    /// <summary>All zombies leave the doorway together and slide apart to their places while walking into the room.</summary>
    void SendRow(PatternStep step, SpawnPoint from)
    {
        Vector2 start = from.Mouth - from.Inward * RowStartDepth;
        float center = from.IsSide ? start.y : start.x;
        float speed = SpeedOf(step);
        float straight = BestOpeningStart(from, start, center);
        foreach (float slot in slots)
        {
            emit(new ZombieLaunch
            {
                Position = start, Velocity = from.Inward * speed, Curve = step.curve, Acceleration = step.acceleration,
                Entry = RowPath(from, start, slot - center, straight, speed),
            });
        }
    }

    EntryPath RowPath(SpawnPoint from, Vector2 start, float sideways, float straight, float speed) => new()
    {
        From = start, Forward = from.Inward * speed, Side = (from.IsSide ? Vector2.up : Vector2.right) * sideways,
        SideDelay = straight / speed, Seconds = (straight + stage.Settings.rowOpenDistance) / speed,
    };

    /// <summary>
    /// How far the row walks before it starts to open: as little as possible, but further when walls or desks
    /// next to the door would stop more of its zombies (a door may open into a small room).
    /// </summary>
    float BestOpeningStart(SpawnPoint from, Vector2 start, float center)
    {
        float best = 0f;
        int bestReached = -1;
        for (int cells = 0; cells <= MaxCellsBeforeOpening; cells++)
        {
            float straight = cells == 0 ? 0f : cells + RowStartDepth;
            int reached = 0;
            foreach (float slot in slots)
                if (PathClear(RowPath(from, start, slot - center, straight, 1f), from)) reached++;
            if (reached <= bestReached) continue;
            bestReached = reached;
            best = straight;
        }
        return best;
    }

    bool PathClear(EntryPath path, SpawnPoint from)
    {
        const int samples = 24;
        for (int i = 1; i <= samples; i++)
        {
            Vector2 position = path.At(path.Seconds * i / samples, out _);
            if (Vector2.Dot(position - from.Mouth, from.Inward) <= 0f) continue; // still in the doorway
            var cell = FloorGrid.CellOf(position);
            if (!stage.Grid.IsInterior(cell.x, cell.y) || stage.Grid.Get(cell) == CellType.Wall || stage.Grid.DeskCells.Contains(cell))
                return false;
        }
        return true;
    }

    void Emit(PatternStep step, Vector2 position, Vector2 direction) =>
        emit(new ZombieLaunch { Position = position, Velocity = direction * SpeedOf(step), Curve = step.curve, Acceleration = step.acceleration });

    float SpeedOf(PatternStep step) => Mathf.Max(0.1f, stage.Settings.baseSpeed * step.speed);

    /// <summary>Distance from the center at which zombies <paramref name="degrees"/> apart no longer overlap.</summary>
    float BackOffset(float degrees) =>
        Mathf.Clamp(stage.Settings.PitchAcross / Mathf.Max(degrees * Mathf.Deg2Rad, 1e-3f), VentRadius, MaxBackOffset);

    static Vector2 Aim(PatternStep step, SpawnPoint from, Vector2 origin, Vector2? target)
    {
        Vector2 forward = from.IsVent ? Vector2.right : from.Inward;
        if (step.aim != PatternAim.AtPlayer || target == null) return forward;
        Vector2 toTarget = target.Value - origin;
        if (toTarget.sqrMagnitude < 1e-4f) return forward;
        if (from.IsVent) return toTarget.normalized;
        return Rotate(forward, Mathf.Clamp(Vector2.SignedAngle(forward, toTarget), -step.maxAimAngle, step.maxAimAngle));
    }

    static Vector2 Rotate(Vector2 v, float degrees)
    {
        float r = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(r), s = Mathf.Sin(r);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }
}
