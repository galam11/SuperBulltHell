using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>A boss that stands on the floor and sends out horde patterns, in phases by its HP. The stairwell opens when it is dead.</summary>
[Serializable]
public class BossPart : FloorPart
{
    const float LineSeconds = 3f;
    const float FirstPatternDelay = 1f;

    public string name = "Boss";
    [Tooltip("A prefab with a Boss component.")]
    public Boss prefab;
    public FloorSpot spot = new();
    [Tooltip("Bullets it takes.")]
    [Min(1)] public int hitPoints = 30;
    public List<BossPhase> phases = new() { new BossPhase() };

    public override bool HoldsExit => true;
    public override string Describe() => $"{name}: {hitPoints} HP, {phases.Count} {(phases.Count == 1 ? "phase" : "phases")}";
    public override FloorPartRun Play(SpecialFloorRunner floor) => prefab != null ? new Run(this, floor) : null;

    /// <summary>The phase with the lowest limit that was already reached.</summary>
    BossPhase PhaseAt(float hpPercent) =>
        phases.Where(p => hpPercent <= p.fromHpPercent).OrderBy(p => p.fromHpPercent).FirstOrDefault();

    class Run : FloorPartRun
    {
        readonly BossPart part;
        readonly SpecialFloorRunner floor;
        readonly Boss boss;
        readonly SpawnPoint mouth;
        readonly List<HordeEmitter> emitters = new();
        BossPhase phase;
        bool dead;

        public Run(BossPart part, SpecialFloorRunner floor)
        {
            this.part = part;
            this.floor = floor;
            var grid = floor.Floor.Grid;
            var cell = part.spot.CellOn(grid);
            int reach = Mathf.CeilToInt(part.prefab.Radius);
            for (int y = -reach; y <= reach; y++)
                for (int x = -reach; x <= reach; x++) grid.KeepClear.Add(cell + new Vector2Int(x, y));
            boss = Object.Instantiate(part.prefab, FloorGrid.Center(cell), Quaternion.identity, floor.Root);
            boss.Init(part.name, part.hitPoints);
            mouth = SpawnPoint.Create(SpawnKind.Vent, cell, 1, WallSide.Inside, grid);
            floor.Boss = boss;
        }

        public override bool IsDone => dead;
        public override string Goal => $"Kill {part.name}";

        public override void Tick(float gameSeconds, float realSeconds)
        {
            if (dead) return;
            if (boss.IsDead)
            {
                Die();
                return;
            }
            var now = part.PhaseAt(boss.HpPercent);
            if (now == phase) return;
            StopPatterns();
            phase = now;
            if (phase == null) return;
            if (phase.line != "") floor.Say(phase.line, LineSeconds);
            foreach (var pattern in phase.patterns)
                if (pattern != null) emitters.Add(floor.Horde.Play(pattern, mouth, null, FirstPatternDelay, phase.pace));
        }

        void Die()
        {
            dead = true;
            StopPatterns();
            BulletPool.Instance.ClearAll();
            if (floor.Boss == boss) floor.Boss = null;
            Object.Destroy(boss.gameObject);
        }

        void StopPatterns()
        {
            foreach (var emitter in emitters) floor.Horde.Stop(emitter);
            emitters.Clear();
        }

        public override void End() => StopPatterns();
    }
}
