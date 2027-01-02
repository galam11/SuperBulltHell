# SuperBulltHell project guide

For AI agents (Claude Code, Codex) and teammates. This file is loaded in every session, so it holds only what every
session needs. `CLAUDE.md` just loads it: never write anything there. The rest is in `Docs/Guide/`; read a file when
your work needs it:

| Your work | Read |
|---|---|
| Continue where the last session stopped, or check what already works | `Docs/Guide/Status.md` |
| Choose, claim or plan work; difficulty problems | `Docs/Guide/Backlog.md` |
| Change how the game behaves, looks or is edited | that subject in `Docs/Guide/Decisions.md` |
| Write or change code, prefabs or settings assets | that subject in `Docs/Guide/Architecture.md` |
| Test or play by hand | "Not verified yet" in `Docs/Guide/Status.md` |
| Art | `Docs/Art Handoff/HANDOFF.md`, and "Art and sound" in the guide files |
| Story, texts, music | `Docs/Story.md`, and "Story" in `Docs/Guide/Status.md` |

## The game

A cop descends a zombie-infested skyscraper floor by floor, from the roof to the basement lab where the outbreak
started. Each floor must be crossed to the stairwell on the opposite side.

- **Zombies are bullets.** They don't act as individual enemies: they stream out of doors, elevators, vents and
  windows in bullet-hell patterns (lines, fans, walls with a gap, spirals, bursts, crossfire).
- **SUPERHOT time.** Time moves when the player moves; standing still nearly freezes the world. Other things can push
  time too (a gunshot makes the world lurch forward).
- **The goal is to reach the stairwell, not to kill.** Limited ammo punches holes in streams.
- **PCG (the course focus).** A "director" uses a knapsack algorithm to pick which horde patterns each floor gets
  under a budget that grows with depth, rewarding variety and capping density per zone. A BFS check guarantees a safe
  path from entrance to exit; otherwise the floor is regenerated.
- **Roguelike loop.** Death sends the cop back to the roof (helicopter extraction). Every 5th floor is a safe
  survivors floor. The final floor holds the boss (the source of the infection). This is the design;
  what is in the tower today is in `Docs/Guide/Status.md`.

## Do not break things

- **Do not run SuperBulltHell > Rebuild Prefabs now**: `PrefabDefaults` still holds the old shapes, so it would undo
  the new art of Player, Zombie and PlayerShot.
- Never hand-delete or hand-write `.meta` files of existing assets. Moving or renaming an asset must move its `.meta`
  too, or GUID references break. Unity makes the `.meta` of new files on import.
- Avoid hand-editing `.unity` / `.prefab` / `.asset` YAML unless necessary; use Editor commands or scripts (see
  `GameSceneBuilder`).
- Don't edit build output: `Library/`, `Temp/`, `Logs/`, `UserSettings/`, generated `*.csproj` / `*.slnx`.
- Use the new Input System only, never legacy `UnityEngine.Input`.

## Big tasks (Gal)

- The main session only manages: it reads, decides and writes exact briefs. Separate sessions at medium effort write
  the changes, each with its own files, so two never edit the same file.
- The main session reviews every result, sends back what is not good, merges everything into one branch, and checks
  that it compiles and plays.
- `main` does not change until Gal approves.
- Simplify code only where it is needed. Clear cleanup (dead code, duplicates) goes ahead. A change in how Gal works
  in Unity (a menu, a settings asset, an Inspector field) is brought to Gal first, with a recommendation.

## Working together

- **Pull `main` before starting** and branch from it as `feat/<short-name>`, one feature per branch (not `demo/...`:
  it clashes with the `demo` branch).
- **Claim** the backlog item (name + branch) in `Docs/Guide/Backlog.md` first, in a tiny commit to `main` or in your PR.
- **Small, focused merges** back to `main` with `--no-ff`; merge `main` into your branch often.
- **Don't edit the same scene or prefab in parallel**: Unity YAML merges badly. Prefer code and `Settings/` assets; if
  the scene must change, use `GameSceneBuilder` or tell the team.
- **Never commit a broken build**: compile (`unity recompile`) and press Play in `Game.unity` before merging.
- Commit messages: a short title line, then what changed and why.

**Update the guide at the end of every work session** (people and AI agents), in the same commit or PR as the work.
Short and factual, each fact in one file only:

- `Status.md`: add what now works, remove what changed, known problems, what was not verified; update date and names.
- `Backlog.md`: remove finished items, add new ones you discovered, keep claims current.
- `Decisions.md`: every decision, who made it and the reason, so nobody re-argues it.
- `Architecture.md`: one line for each new system or changed responsibility (its tunables go in a
  settings asset).
- `AGENTS.md`: only when a rule, a warning or the way to run changes. It stays short: at most 150 lines and 12 KB.

## Code standards

Keep the code as organized as it is now. Before adding something, find where it belongs; if nothing fits, create a new
small component rather than growing an existing one.

- **One job per component.** If a class "generates AND draws", split it. Orchestrators (`RunManager`) only coordinate.
- **Abstractions at extension points.** When a second variant appears, add a base class / interface and subclass
  (`TimeEffector` -> `PlayerSpeedEffector`, `TimePulseEffector`). Systems depend on the abstraction.
- **Measure and act are separate.** `PlayerMovement` measures, `TimeManager` decides what to do with it.
- **Events over reaching into others.** Publish `event Action<...>` (`LevelGenerator.Generated`,
  `RunManager.FloorStarted`); subscribe in `OnEnable`, unsubscribe in `OnDisable`.
- **Algorithms are plain C#** without scene side effects (generator, director, validator), so the Editor can preview
  them and tests can run them.
- **Data in ScriptableObjects, not in code.** No magic numbers in gameplay code: tunables go in a `Settings` asset, or
  a `[SerializeField]` with `[Tooltip]` for one component.
- **Visuals are prefabs**, never built in code. A new kind of object = a new prefab + a slot in a settings asset
  (`EnvironmentPrefabs`).
- **References are wired in the scene/prefab** (`[SerializeField] private`), not found at runtime (`Find`,
  `FindObjectOfType` only as a last resort). Keep statics to the documented few.
- **Names say what the thing is, in the game's words**, even if longer: `fallbackFloorSettings`,
  `spawnRoomsPerFloor`, `startingWeapon`, `safeFloorEvery`, `FloorNumber`, `SafePath`. No vague `count`, `radius`,
  `gap`, `cfg`, `Big` when it could mean several things.
- Renaming a serialized field: add `[FormerlySerializedAs("oldName")]` so scenes, prefabs and assets keep their
  values, and update the `FindProperty("...")` strings in editor code.
- Comments in English only. Every public class gets a `/// <summary>` saying its one job.
- `PascalCase` types/methods/properties, `camelCase` fields and locals. Private `[SerializeField]` fields, not public
  ones; expose read-only properties. One class per file, file name = class name, in its feature folder.
- Scaled or unscaled time is a deliberate choice: the world uses `Time.deltaTime`; player, UI and time logic use
  `Time.unscaledDeltaTime`.
- No per-frame allocations in `Update` (no LINQ, no `new List`); pool anything spawned often.
- Reset statics with `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` (domain reload may be off).

## How to run

Unity `6000.3.10f1` (Unity 6.3), URP 2D (`Assets/Settings/UniversalRP.asset`, `Assets/Settings/Renderer2D.asset`), new
Input System (`activeInputHandler: 1`, actions in `Assets/InputSystem_Actions.inputactions`). Key packages: 2D
Animation, Aseprite importer, PSD importer, Tilemap (+extras), Timeline, uGUI, Test Framework.

1. Open `Assets/Scenes/Game.unity` (or **SuperBulltHell > Open Game Scene**) and press Play.
2. **WASD** move, **mouse** aim, **click** shoot, **E** pick up, **Q** use the pocket item. Dev keys: **G** next weapon,
   **R** regenerate the floor, **Tab** debug view, **V** zombies outside the vision cone seen dimly / hidden,
   **P** autopilot (walks the BFS path, does not dodge).
3. Without playing: select `Level > Floor Preview (edit mode)`; its component menu has next/previous seed and floor.
   The Scene view shows the floor, picks and path.
4. Tower: **SuperBulltHell > Tower Builder** (or double-click `Tower.asset`). "Use in scene" assigns it to the open
   scene's LevelGenerator; "Play from here" starts Play on the selected floor.
5. Rebuild: **SuperBulltHell > Build Game Scene** makes the scene, **SuperBulltHell > Create Missing Environment
   Prefabs** only deleted environment prefabs. Settings assets are created only if missing.

The Editor pauses Play mode when it is not the focused app, and simulated mouse clicks do not reach the Input System:
use the autopilot (P) for unattended play tests.

## Unity CLI

`unity` (`~/.unity/bin/unity`) drives the running Editor. Prefer it over asking the user to click around. After editing
C# scripts, run `unity recompile` and fix any errors before reporting work done.

```sh
unity status                     # connected Editors (port, project, state)
unity recompile                  # recompile scripts, report compile errors
unity cmd                        # list commands of the connected Editor
unity cmd <command> [args...]    # run an Editor command (play, capture, etc.)
unity test .                     # run EditMode/PlayMode tests, write results report
unity build .                    # batch-mode build
unity docs <Class>               # docs matched to this Editor version
```
