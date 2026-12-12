# CLAUDE.md

This file provides guidance to Claude Code when working in this repository.

## Project

SuperBulltHell — a 2D bullet-hell game built with Unity.

- Unity Editor: `6000.3.10f1` (Unity 6.3)
- Render pipeline: URP 2D (`Assets/Settings/UniversalRP.asset`, `Assets/Settings/Renderer2D.asset`)
- Input: new Input System only (`activeInputHandler: 1`); actions live in `Assets/InputSystem_Actions.inputactions`. Do not use legacy `UnityEngine.Input`.
- Main scene: `Assets/Scenes/Game.unity` (built by menu SuperBulltHell > Build Game Scene). `SampleScene.unity` is the old sandbox.
- Key packages: 2D Animation, Aseprite importer, PSD importer, Tilemap (+extras), Timeline, uGUI, Test Framework.

## Architecture

- **Time (core mechanic):** `TimeManager` owns `Time.timeScale`. Each frame it reads every enabled `TimeEffector` (influence 0..1) and runs time at the **strongest** one, blending between slow (no push) and full (push = 1); effects never stack. It also scales `Time.fixedDeltaTime`. Effectors only measure: `PlayerSpeedEffector` (reads the player's `ISpeedSource`), `TimePulseEffector` (fading burst, pulsed by `PlayerShooter` on each shot), `ZombieProximityEffector` (optional, off by default). Add a new time source by subclassing `TimeEffector`.
- **Scaled vs unscaled time:** the player (`PlayerMovement`, `PlayerHitbox` invulnerability) runs on unscaled time. Everything that should slow down (bullets, emitters, enemies) must use `Time.deltaTime`. Systems treat `timeScale == 0` as paused.
- **Speed source:** `PlayerMovement` implements `ISpeedSource` (`Speed`, `NormalizedSpeed`, `IsMoving`, `SpeedChanged` event). Access via `PlayerMovement.Instance`.
- **Bullets:** always spawn through `BulletPool.Spawn(prefab, pos, velocity, angularVelocity, acceleration)`. Never `Instantiate`/`Destroy` bullets; call `bullet.Despawn()`. Hits are circle distance checks against `PlayerHitbox.Instance`, not colliders. `BulletPool.Instance.ClearAll()` clears the screen.
- **Patterns:** `BulletEmitter` combines shape (Fan/Ring), count, spread, aim-at-player, spin and per-bullet curve/acceleration.

## Game architecture (endless descent)

One job per component; systems talk through events, not direct calls into each other's internals.

- **Settings (ScriptableObjects, `Assets/Settings/Game/`)**: `FloorSettings`, `RunSettings`, `DirectorSettings` (incl. pattern catalog), `HordeSettings` (zombie/player body size), `PlayerSettings`, `ArtSettings` (sprites + palette). Tune here, not in code.
- **Prefabs (`Assets/Prefabs/Game/`)**: `Player`, `Zombie` (pooled Bullet + Zombie), `PlayerShot`. Menu SuperBulltHell > Rebuild Prefabs regenerates them from settings.
- **PCG pipeline (plain C#, no scene side effects)**: `FloorGenerator` (layout) -> `KnapsackDirector` (patterns under budget + per-zone density cap) -> `PathValidator` (BFS safe path), orchestrated by `FloorPipeline.Generate`.
- **LevelGenerator**: runs the pipeline, sets `CurrentFloor`, raises `Generated`. Floor visuals subscribe to it: `FloorView`, `SpawnMarkers`, `DecalLayer`, `FloorDebugOverlay`.
- **HordeManager**: spawns/clears `HordeEmitter`s for a generated floor; depth speed + linger fire-rate multipliers.
- **PlayerSpawner**: teleports the player to the entrance, refills ammo, frames the camera. **PlayerHealth**: HP over `PlayerHitbox`, raises `Died`.
- **RunManager**: only the loop (floor number, seeds, descend/death transitions). Calls LevelGenerator -> HordeManager -> PlayerSpawner; raises `FloorStarted`, `Descending`, `Downed`. UI (`HudView`, `BannerView`, `DebugPanelView`) and `SurvivorGroup` listen.
- **Dev tools**: `DevHotkeys` (R regenerate, Tab `DebugView`, P `PathAutopilot`), `FloorPreview` (edit-mode Scene-view preview with seed/floor context menu), `FloorDebugGizmos`.
- **Statics**: `CurrentFloor.Grid` (grid for zombies, collision, shots), `DebugView.Visible`, `HordeEmitter.RateMultiplier/SpeedMultiplier`, `DecalLayer.Instance`.

## Unity CLI

The `unity` CLI (`~/.unity/bin/unity`) can drive the running Editor. Prefer it over asking the user to click around.

```sh
unity status                     # connected Editors (port, project, state)
unity recompile                  # recompile scripts in the running Editor, report compile errors
unity cmd                        # list commands available on the connected Editor
unity cmd <command> [args...]    # run an Editor command (play, capture, etc.)
unity test .                     # run EditMode/PlayMode tests, write results report
unity build .                    # batch-mode build
unity docs <Class>               # docs matched to this Editor version
```

After editing C# scripts, run `unity recompile` and fix any errors before reporting work done.

## Conventions

- Game scripts go under `Assets/Scripts/` (create subfolders by feature, e.g. `Player/`, `Enemies/`, `Bullets/`, `UI/`).
- Editor-only scripts go under an `Editor/` folder.
- Never hand-delete or hand-write `.meta` files for existing assets; moving/renaming an asset must move its `.meta` too, or GUID references break. New files get `.meta` files generated by Unity on import.
- Avoid hand-editing `.unity` / `.prefab` / `.asset` YAML unless necessary; prefer making changes through Editor commands or scripts.
- Bullet-hell performance: pool bullets (e.g. `UnityEngine.Pool.ObjectPool<T>`) instead of `Instantiate`/`Destroy` per shot; avoid per-frame allocations in `Update`.
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`, and generated `*.csproj` / `*.slnx` are build output — don't edit them.
