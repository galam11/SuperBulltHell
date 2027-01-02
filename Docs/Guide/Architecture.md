# Architecture

The systems and where they live. One job per component; systems talk through events. The rules for new code are in
`AGENTS.md`.

## The run, settings and prefabs

- **RunManager**: only the loop (floor number, seeds, descend/death transitions). Calls LevelGenerator -> HordeManager
  -> PlayerSpawner; raises `FloorStarted`, `Descending`, `Downed`. UI (`HudView`, `BannerView`, `DebugPanelView`) and
  `SpecialFloorRunner` listen.
- **LevelGenerator**: runs the pipeline (`tower`, or `fallbackFloorSettings` when the tower has no sections / a
  section has no template), sets `CurrentFloor`, raises `Generated`. Floor visuals subscribe to it and place prefabs
  from `EnvironmentPrefabs`: `FloorView`, `SpawnMarkers`, `DecalLayer`, `FloorDebugOverlay`.
- **Settings (ScriptableObjects, `Assets/Settings/Game/`)**: `FloorSettings`, `RunSettings`, `HordeSettings`
  (zombie/player body size), `PlayerSettings`, `PrefabDefaults` (was `ArtSettings`: sprites + character colors used
  only when creating prefabs), `EnvironmentPrefabs` (a **look**: every floor prefab; one asset per look, e.g.
  `Server Room.asset`). Tune here, not in code.
- **Prefabs (`Assets/Prefabs/Game/`)**: `Player` (movement, hitbox, health, collider, shooter, time effectors),
  `Zombie` (pooled Bullet + Zombie), `PlayerShot`, `HordeEmitter`. Menu SuperBulltHell > Rebuild Prefabs regenerates
  Player/Zombie/PlayerShot from settings (**do not run it now**, see `AGENTS.md`).
- **Statics**: `HordeEmitter.Opened`, `Boss.Appeared/WasShot/Died` (events), `CurrentFloor.Grid` (grid for zombies,
  collision, shots), `DebugView.Visible`, `HordeEmitter.FireRateMultiplier/ZombieSpeedMultiplier`,
  `DecalLayer.Instance`, `TimeEffector.Active`.

## Time and player

- **Time (core mechanic):** `TimeManager` owns `Time.timeScale`. Each frame it reads every enabled `TimeEffector`
  (influence 0..1) and runs time at the **strongest** one, blending between slow (no push) and full (push = 1);
  effects never stack. Effectors only measure: `PlayerSpeedEffector` (reads `PlayerMovement`), `TimePulseEffector`
  (fading burst, pulsed by `PlayerShooter` on each shot), `ZombieProximityEffector` and `MouseMoveEffector` (optional,
  turn on or off in the Player prefab). Add a new time source by subclassing `TimeEffector`.
- Value in use: the Game scene's `Systems > TimeManager` has Slow Time Scale 0.2 (code default 0.1).
- **Scaled vs unscaled time:** the player (`PlayerMovement`, `PlayerHitbox` invulnerability) runs on unscaled time.
  Everything that should slow down (bullets, emitters, enemies) must use `Time.deltaTime`. Systems treat
  `timeScale == 0` as paused.
- **Player numbers**: `PlayerSettings` (values without items) -> `PlayerStats` (plus active `StatEffect`s; flat first,
  then percents) -> read by `PlayerMovement`, `PlayerHitbox`, `PlayerHealth`, `PickupCollector`; it also sets
  `TimeManager.StillFactor / MovingFactor`. New number: add to `PlayerStat` (never renumber) and
  `PlayerStats.BaseValue`. The cone's numbers without items stay on `VisionCone` (`VisionCone.BaseValue`), so they are
  tuned next to the sample world.
- **PlayerSpawner**: teleports the player to the entrance, frames the camera. **PlayerHealth**: loses HP on
  `PlayerHitbox.Hit`, raises `Died`.
- **CameraRig** (`Scripts/Game/`, on the Main Camera): follows the player and stops at the edges of the floor, or
  shows the whole floor (`FixedFit`). Runs on unscaled time.
- **Vision**: `VisionCone` (on the player) feeds `VisionCone.shader` (darkness and blur, child `Vision Darkness`) and
  sets `Zombie.SetVisibility` (`SightReach` = how far a wall lets the eye see in 720 directions, for both) with the
  same shape in C#: change both together. Editor: `VisionConeSetup`, `VisionConeEditor` + `VisionWorld` (a sample
  world in the Inspector, without Play: a generated floor of the tower with its horde walking; aim, move the player,
  pick a floor). `PreviewHorde` walks the zombies there and in `PatternPreview`.
- **Sorting layers**: `Default` (floor, furniture, items, people, zombies) is what the vision darkness dims and blurs;
  `Above Darkness` (player, shots, walls, doors) stays sharp. The blur reads the picture of `Default` from the Camera
  Sorting Layer Texture (`Renderer2D.asset`). A new sprite in front needs `SortingOrders.LayerOf`; a new Light2D must
  list both layers.
- **Screen edge glow**: `ScreenEdgeGlow` (`Scripts/UI/`, on a uGUI overlay prefab under `UI` in the scene) only
  displays: reads `Time.timeScale` and `ZombieProximityEffector.Influence` (red works also while that component is
  off). Editor: `ScreenEdgeGlowSetup` (menu Set Up Screen Edge Glow).

## Zombies and patterns

- **Bullets:** always spawn through `BulletPool.Spawn(prefab, pos, velocity, angularVelocity, acceleration)`. Never
  `Instantiate`/`Destroy` bullets; call `bullet.Despawn()`. Hits are circle distance checks against
  `PlayerHitbox.Instance`, not colliders. `BulletPool.Instance.ClearAll()` clears the screen.
- **Patterns (`Assets/Scripts/Horde/Patterns/`)**: `PatternDefinition` > `PatternLayer` > `PatternStep` (data),
  `PatternStage` (spawn, partner, zone, grid, tuning), `PatternPlayer` (plain C#: when and where each zombie comes
  out; hands out a `ZombieLaunch`, optionally with an `EntryPath` the `Bullet` walks before its normal flight).
  `HordeEmitter` feeds it game time and spawns from the pool; the Inspector preview (`PatternPreview`) uses the same
  player. Editor (`Scripts/Editor/Horde/`): `PatternDefinitionEditor`, `PatternStepDrawer` (shows only fields the
  shape uses), `HordePatternBuilder` (menu SuperBulltHell > Create Missing Horde Patterns, never overwrites).
- **HordeManager**: instantiates/clears `HordeEmitter` prefabs for a generated floor; depth speed + linger fire-rate
  multipliers; the head start (`GiveHeadStart`: steps emitters and zombies before the player arrives, keeps the
  entrance free; not on special floors).
- **ZombieSeparation**: pushes zombies apart; the distance comes from `HordeSettings` (body size + gap).

## Floors and rooms

- **PCG pipeline (plain C#, no scene side effects)**: `FloorGenerator` (outer walls, entrance/exit, zones;
  `RoomPlacer` stamps the template's `RoomStamp`s, which bring the walls, desks and spawns) -> `KnapsackDirector`
  (`Choose` picks patterns under budget and total density, `Place` gives them spawn points under the per-zone cap and
  counts the cost of what was really placed) -> `PathValidator` (`DangerMap` = cells near the spawn points in use,
  then the BFS safe path), orchestrated by `FloorPipeline.Generate`. `GeneratedFloor.Director` empty = no zombies.
- **Floor data**: `FloorGrid` (cells as `CellType`, `Zone`s, `SpawnPoint`s with their `SpawnKind` and `WallSide`);
  `SpawnSpec` (`Scripts/Tower/`) = a spawn point on a hand-made floor and its pattern.
- **Tower (`Assets/Scripts/Tower/`)**: `TowerAsset` (sections + `SpecialFloorSlot` by number), `FloorLayout` (a whole
  floor as data; `FromGenerated` bakes a pipeline result, `ToGrid` rebuilds it), `TowerPipeline.Generate` (hand-made
  special floor -> `FloorPipeline.FromLayout`; section template -> `FloorPipeline.Generate`; tower without sections ->
  fallback). `LevelGenerator.tower` selects it. `RunManager.Won` after the last floor; `DevStartFloor` carries the
  window's start floor into Play. `SpawnPoint.Create` derives mouth/inward from a `WallSide`
  (top/bottom/left/right/inside).
- **Environment prefabs** (`Assets/Prefabs/Environment/`: Tile, Tile Alt, Wall, Glass, Entrance, Stairwell, Outside,
  Desk; `SpawnPoints/`: Door, Elevator, Window, Vent (`SpawnMarker`: drawn in the top wall, `cells` wide,
  rotated/stretched in code, pulses when active); `Decals/`: Splat, Debris, Survivor; `Debug/`: Debug Cell, Debug
  Dot). Listed in `EnvironmentPrefabs`. Menu SuperBulltHell > Create Missing Environment Prefabs
  (`EnvironmentPrefabBuilder`) only creates missing ones, never overwrites an edited prefab. `Desk` has its own
  collision `size`, separate from its art.
- **Floor looks**: `GeneratedFloor.Environment` (set in `FloorPipeline` from the template, replaced in `TowerPipeline`
  when a special floor has its own). `FloorView`, `SpawnMarkers`, `DecalLayer` read slots through
  `EnvironmentPrefabs.Pick(look, defaultPrefabs, slot)`. `EnvironmentThemeCreator` (editor) clones a set as variants.
- **Floor drawing**: `FloorBuilder` places a floor's prefabs, for the game (`FloorView`, `SpawnMarkers`) and for the
  editor. `FloorSurface` = texture of some cells, stored in `FloorLayout.surfaces` + `surfaceOfCell`, read through
  `FloorGrid.SurfaceAt`.
- **Furniture**: `PlacedFurniture` (prefab, cell, turns, flip) on `FloorLayout.furniture` and `FloorGrid.Furniture`;
  blocked cells also go into `DeskCells`. Editor: `FurniturePalette`, `FurniturePicture`, `FurnitureMaker` + window.
- **Object spawns (`Assets/Scripts/Objects/`)**: `ObjectSpawn` (on prefabs: `SpawnGroup`s of `SpawnChance`s,
  `BesideRule`), `ObjectPlacer` (plain C#: rolls what, where, seeded), `ObjectSpawner` (creates them a frame after
  `FloorStarted`; items on items up to 3 deep), `LooseItem` (rides a desk, flies, slides), `LooseItemPusher` (zombies,
  player, `PlayerShot.Moved`), `RandomLook` (random picture / size per copy). `Desk.Hit` tells riders about hits;
  `Desk` can have its own hit points, shove and debris color; without them `Desk.Init` takes hit points and shove from
  the floor template. Editor (`Scripts/Editor/Objects/`): `ObjectSpawnEditor`, `SpawnChanceDrawer`,
  `ObjectSpawnSetup`, `BloodSetup`, `ModelPictureMaker` (3D model -> sprite, side or top view).

## Special floors

- **Special floors (`Assets/Scripts/SpecialFloors/`)**: `SpecialFloor` (data), `FloorPart` (base; subclass it and it
  appears in the "Add part" menu; no run state in it) -> `FloorPartRun` (its state on the floor: `Tick`,
  `On(PlayerEvent)`, `IsDone`, `Goal`, `End`), `SpecialFloorRunner` (scene: plays the parts, `ExitIsOpen` read by
  `RunManager`, `Say`), `FloorSpot` (a place on a floor of any size), `ShotTarget` (stops bullets; base of `Boss`).
  `TowerAsset.SpecialAt / SetSpecial` / `GeneratedFloor.Special`; `FloorGrid.KeepClear` = cells where nothing random
  goes; `HordeManager.Play / Stop` = patterns outside the director. UI: `SpecialFloorView`. Editor
  (`Scripts/Editor/SpecialFloors/`): `FloorObjectsStage` (opens a floor's things in Prefab Mode, draws the floor under
  them, never saved), `FloorObjectsOverlay` (its palette), `RoomPalette`, `SurfacePalette`, `PrefabPicture`,
  `PeopleSetup`, `SpecialFloorsWindow`, `SpecialFloorEditor`, `FloorLayoutTools` (brushes, rooms, zones, spawn
  patterns around the painted grid), `SpecialFloorPresets`, `SpecialFloorSetup`. `FloorObjects` (root of the things
  placed by hand: connects desks, loose items and people to the floor; `BlockedCells` go to `FloorGrid.ObjectCells`
  for the path check), `Npc` (lines).

## Items and weapons

- **Items (`Assets/Scripts/Items/`)**: `ItemDefinition` (data), `ItemEffect` (base; subclass it and it appears in the
  "Add effect" menu; stateless, renaming needs `[MovedFrom]`), `ItemRule` (when / if / do, data) played by
  `ItemRuleRun`, `ItemCondition` (base, same way as effects), `EffectDuration`, `EffectRun` (lasting effects that end
  together), `ItemWords` (parts in plain words), `PlayerItems` (pocket, active items, timers; `RunManager` calls
  `EndFloor` / `Clear`), `ItemPickup`. `Upgrades/`: `UpgradePool` (data + the draw), `UpgradeOffer` (lays the choices
  out when `UpgradesPart` asks, `UpgradeChoice` prefab). `PlayerMonitor` (on the player) raises `PlayerEvent`s and
  counts `PlayerCount`s; add new ones there. UI: `ItemsView`. Editor (`Scripts/Editor/Items/`): `PartListGUI` (add
  menu + fields for effects and conditions), `ItemBuilderWindow`, `ItemDefinitionEditor`, `ItemPresets`, `ItemSetup`.
- **Pickups (`Assets/Scripts/Pickups/`)**: `Pickup` (base of `WeaponPickup`, `ItemPickup`), `PickupCollector` (E),
  `PickupPromptView`. Editor (`Scripts/Editor/Pickups/`): `PickupPrefabs` (a prefab variant per asset),
  `DefinitionWindow` (base of the Weapon, Item and Special Floors windows).
- **Weapons (`Assets/Scripts/Weapons/`)**: `WeaponDefinition` (data), `WeaponFirer` (plain C#: ammo, cooldown, burst;
  shared by the game and the editor preview), `WeaponView` (draws the held weapon), `ThrownWeapon`, `WeaponPickup` (on
  a `LooseItem`; base prefab + a variant per weapon). Placed by the object spawns. `PlayerShooter` = aim + trigger for
  the equipped weapon. Editor (`Scripts/Editor/Weapons/`): `WeaponBuilderWindow`, `WeaponDefinitionEditor`,
  `WeaponPreview`, `WeaponPickupPrefabs` (finds / makes the variant), `WeaponPresets`, `WeaponSetup`.

## Art and sound

- **Sound (`Assets/Scripts/Audio/`, prefab `Assets/Prefabs/Audio/Sound.prefab`)**: `GameSounds` (listens to the game's
  events, picks the sound), `SoundPlayer` (voices, side, distance), `SoundLoop` (heartbeat, horde, frozen air),
  `MusicPlayer` + `MusicDeck` (a track and its frozen twin in step, fades by how long the player and the mouse are
  still). Data: `SoundSettings` (`SoundCue`s, volumes), `MusicTrack` (`Assets/Settings/Music`). Recordings:
  `Assets/Audio`. Editor: `SoundSetup` (menu Set Up Sound, creates only what is missing). New sound: a `SoundCue` in
  `SoundSettings` + one line in `GameSounds`.

## Editor and dev tools

- **Tower editor (`Assets/Scripts/Editor/Tower/`)**: `TowerBuilderWindow` (Structure side panel, floor list, choice of
  special floor, play), `FloorLayoutPainter` (draws + paints a layout, brushes), `TowerAssetEditor` (Open button,
  double-click), `FloorSettingsEditor` (template fields + allowed patterns), `RoomStampEditor` (size + paint grid;
  painter `StampMode`). `FloorLayout.AddRoom/RemoveRoom` back the Room brush (a hand-placed AgainstWall room adds its
  wall spawns only when it touches the top/bottom wall). `PlacedRoom.TryWallSpawn` maps a stamp wall spawn to the
  floor. `PlacedRoom.ToFloor`: flips, then `quarterTurns` (counter-clockwise), then origin; a turned room never places
  wall spawns (its wall row must face the top/bottom wall), so AgainstWall stamps are never turned by `RoomPlacer`.
- **Tower rules UI**: `TowerRulesGUI` (fields + pattern table) and `TowerDensityGraph` (generates 10 seeds per floor,
  a little per repaint) are shared by `TowerAssetEditor` and `TowerBuilderWindow`. `GeneratedFloor.Rules` carries the
  rules to `HordeManager`.
- **Dev tools**: `DevHotkeys` (R regenerate, Tab `DebugView`, P `PathAutopilot`), `FloorPreview` (edit-mode Scene-view
  preview with seed/floor context menu), `FloorDebugGizmos`.

## Folders

- `Assets/ThirdParty/`: does not exist now; a new downloaded pack goes there as `<kind>/<Author> - <Pack>` with its
  license, listed in a `CREDITS.md`.
- `Assets/Audio/`: the team's own music and effects.
- `Assets/Art/`: pictures the game uses, by kind (`Characters`, `People`, `Furniture`, `Floor Textures`,
  `Floor Marks`, `Walls`, `Openings`, `Blood`, `Effects`, `UI`...). Animation frames are separate files `_01`, `_02`.
- `Assets/Scripts/`: `Audio/`, `Core/` (time, sprite helpers), `Tower/`, `Bullets/`, `Player/`, `Floor/`, `Horde/`,
  `Objects/`, `SpecialFloors/`, `Pickups/`, `Items/`, `Weapons/`, `Director/`, `Game/`, `UI/`, `Settings/`, `Debug/`,
  `Editor/`.
