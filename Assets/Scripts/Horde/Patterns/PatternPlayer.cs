using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Plays a <see cref="PatternDefinition"/> on a <see cref="PatternStage"/>: decides when each zombie comes out,
/// where and how fast, and hands it to an emit callback. Plain C#, shared by <see cref="HordeEmitter"/> in the
/// game and by the pattern Inspector's preview.
/// Spacing is derived from the zombie size: volleys are at least PitchAlong apart, and fans / rings start far
/// enough back that side-by-side zombies are PitchAcross apart when they enter the room. A row leaves its spawn
/// point one zombie at a time; they run to their places and, once all are there, march together.
/// </summary>
public class PatternPlayer
{
    const float WallDepth = 0.6f;      // how far behind the wall face a stream starts
    const float MaxBackOffset = 2.2f;
    const float VentRadius = 0.35f;
    const float RingWallAngle = 80f;   // rings from a wall keep only zombies within this of "into the room"
    const float RowEdge = 0.4f;
    const int RowLanes = 4;            // how many cells into the room a row may look for free space to line up
    const float RowStartDepth = 0.3f;  // rows start in the doorway itself
    const int MaxVolleysPerFrame = 8;

    struct LayerState
    {
        public int Step, Repeat, RepeatCount;
        public float Timer, Time, Spin, StepAngle, Opening;
        /// <summary>Walking time until the last row has cleared the lane along the wall.</summary>
        public float RowBusy;
    }

    /// <summary>A zombie of a row that still waits for its turn to come out.</summary>
    struct Waiting
    {
        public float Delay;
        public ZombieLaunch Launch;
    }

    readonly PatternDefinition definition;
    readonly PatternStage stage;
    readonly Action<ZombieLaunch> emit;
    readonly List<Waiting> waiting = new();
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
        waiting.Clear();
        states = new LayerState[definition.layers.Count];
        for (int i = 0; i < states.Length; i++)
        {
            var layer = definition.layers[i];
            states[i].Timer = startDelay + layer.startDelay;
            states[i].Spin = layer.randomStartAngle ? Random.Range(0f, 360f) : 0f;
            BeginStep(ref states[i], layer, 0);
        }
    }

    /// <summary>
    /// Advance by <paramref name="dt"/> seconds of firing time (sped up by lingering) and <paramref name="walkDt"/>
    /// seconds of walking time (sped up by depth). <paramref name="target"/> = the player's position.
    /// </summary>
    public void Advance(float dt, float walkDt, Vector2? target)
    {
        if (dt <= 0f) return;
        if (states.Length != definition.layers.Count) Restart(); // layers were added / removed while playing
        for (int i = 0; i < states.Length; i++)
        {
            states[i].RowBusy -= walkDt;
            AdvanceLayer(ref states[i], definition.layers[i], dt, target);
        }
        ReleaseWaiting(walkDt);
    }

    void ReleaseWaiting(float walkDt)
    {
        for (int i = waiting.Count - 1; i >= 0; i--)
        {
            var next = waiting[i];
            next.Delay -= walkDt;
            waiting[i] = next;
            if (next.Delay > 0f) continue;
            next.Launch.Entry.Seconds = Mathf.Max(0.01f, next.Launch.Entry.Seconds + next.Delay); // a late start still arrives on time
            waiting.RemoveAt(i);
            emit(next.Launch);
        }
    }

    void AdvanceLayer(ref LayerState state, PatternLayer layer, float dt, Vector2? target)
    {
        if (layer.steps.Count == 0) return;
        if (state.Step >= layer.steps.Count) BeginStep(ref state, layer, 0); // steps were removed while playing

        state.Time += dt;
        state.Spin = Mathf.Repeat(state.Spin + layer.steps[state.Step].spin * dt, 360f);
        state.Timer -= dt;
        int volleys = 0;
        while (state.Timer <= 0f && state.RowBusy <= 0f && volleys++ < MaxVolleysPerFrame)
        {
            var step = layer.steps[state.Step];
            Fire(step, ref state, target);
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

    void Fire(PatternStep step, ref LayerState state, Vector2? target)
    {
        var from = step.source == PatternSource.PartnerSpawn && stage.Partner != null ? stage.Partner : stage.Point;
        float turn = step.angle + state.StepAngle + state.Spin + step.turnPerRepeat * state.Repeat;
        if (step.swing > 0f) turn += step.swing * Mathf.Sin(state.Time * Mathf.PI * 2f / Mathf.Max(0.1f, step.swingPeriod));

        switch (step.shape)
        {
            case PatternShape.Row: FireRow(step, ref state, from); break;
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
    void FireRow(PatternStep step, ref LayerState state, SpawnPoint from)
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
        SendRow(step, ref state, from);
    }

    /// <summary>
    /// Zombies leave the spawn point in single file, the farthest place first, and stand at their places until
    /// the last one arrives; then the whole row marches into the room.
    /// </summary>
    void SendRow(PatternStep step, ref LayerState state, SpawnPoint from)
    {
        bool side = from.IsSide;
        float center = side ? from.Mouth.y : from.Mouth.x;
        slots.Sort((a, b) => Mathf.Abs(b - center).CompareTo(Mathf.Abs(a - center)));

        Vector2 start = from.Mouth - from.Inward * RowStartDepth;
        Vector2 corner = from.Mouth + from.Inward * FreestLane(from);
        float speed = SpeedOf(step) * Mathf.Max(1f, stage.Settings.rowFormSpeed);
        float interval = stage.Settings.PitchAlong / speed;
        EntryPath PathTo(float slot) => new()
        {
            From = start, Corner = corner, To = side ? new Vector2(corner.x, slot) : new Vector2(slot, corner.y), Speed = speed,
        };

        float ready = 0f; // when the whole row stands in line
        for (int i = 0; i < slots.Count; i++)
            ready = Mathf.Max(ready, interval * i + PathTo(slots[i]).Length / speed);

        for (int i = 0; i < slots.Count; i++)
        {
            float delay = interval * i;
            var path = PathTo(slots[i]);
            path.Seconds = ready - delay;
            waiting.Add(new Waiting
            {
                Delay = delay,
                Launch = new ZombieLaunch
                {
                    Position = start, Velocity = from.Inward * SpeedOf(step), Curve = step.curve, Acceleration = step.acceleration,
                    Entry = path,
                },
            });
        }
        // The next row may only start once this one has marched out of its way.
        state.RowBusy = ready + stage.Settings.PitchAlong / SpeedOf(step);
    }

    /// <summary>
    /// How far from the wall the row lines up: the closest lane from which most places can be reached without
    /// running into walls or desks (a door may open into a small room).
    /// </summary>
    float FreestLane(SpawnPoint from)
    {
        float best = stage.Settings.rowFormDistance;
        int bestReached = -1;
        for (int lane = 0; lane < RowLanes; lane++)
        {
            float distance = stage.Settings.rowFormDistance + lane;
            Vector2 corner = from.Mouth + from.Inward * distance;
            if (Blocked(corner)) break; // cannot even walk straight in this far
            int reached = 0;
            foreach (float slot in slots)
                if (LaneClear(corner, slot, from.IsSide)) reached++;
            if (reached <= bestReached) continue;
            bestReached = reached;
            best = distance;
        }
        return best;
    }

    bool LaneClear(Vector2 corner, float slot, bool side)
    {
        int first = Mathf.FloorToInt(side ? corner.y : corner.x), last = Mathf.FloorToInt(slot);
        int step = last >= first ? 1 : -1;
        for (int i = first; i != last + step; i += step)
            if (Blocked(side ? new Vector2(corner.x, i + 0.5f) : new Vector2(i + 0.5f, corner.y))) return false;
        return true;
    }

    bool Blocked(Vector2 position)
    {
        var cell = FloorGrid.CellOf(position);
        return !stage.Grid.IsInterior(cell.x, cell.y) || stage.Grid.Get(cell) == CellType.Wall || stage.Grid.DeskCells.Contains(cell);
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
