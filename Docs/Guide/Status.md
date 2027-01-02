# Status

What works now, what is known to be wrong, and what nobody has checked yet. Why things are the way they are:
`Docs/Guide/Decisions.md`. How the code is built: `Docs/Guide/Architecture.md`.

_Last updated: 2027-01-02 (Gal + Claude)._

Branch `main` has a playable demo of the core loop, the **Tower Builder** (designed tower, hand-made special floors; a
tower without sections = endless descent) and every floor object built from **prefabs** (all merged 2026-12-14).

## What works

### Run, time, player and view

- Player movement on real time; time system with effectors (see `Docs/Guide/Architecture.md`).
- Run loop: death -> roof, budget grows per floor, emitters speed up the longer you linger, zombie speed scales with
  depth.
- HUD, banners, debug panel; Tab debug overlay; Scene-view gizmos; edit-mode floor preview.
- **Follow camera** (`feat/follow-camera`, 2026-12-26): seen in Play captures on floors 2, 13, 18, 25, not played by
  hand. The stairwell is usually off screen at the start and nothing points to it yet.
- **Lighter darkness outside the cone**: 0.159 (Gal, 2026-12-26). It is set on the Player in `Game.unity` and wins
  over the 0.75 on the Player prefab.
- **Two more things push time**, on trial, both on in the Player prefab: `MouseMoveEffector` (moving the mouse) and
  `ZombieProximityEffector` (a zombie closer than 2 cells). Turn each off there to compare.
- **Vision cone** (merged 2026-12-26): the player sees zombies only in a small circle around them and in a long cone
  where they aim. Walls block the cone (not the circle; glass and desks block nothing). The floor and furniture
  outside are dimmed and blurred, the stairwell too; walls and doors stay sharp. The `VisionCone` component on the
  Player prefab holds the numbers and is the switch.
  - A zombie that was seen and leaves the cone fades out over 2 game seconds (`Zombie Memory`), so longer while time
    is slow. Outside the cone zombies are dark and blurred like the floor (Gal: sharp ones looked odd).
  - On trial: is hiding them too hard? **V** in Play (or `Dim Zombies Outside` on the component) shows them dimly from
    the start; off by default.
  - **Items can change every number of the cone** (angle, length, circle, softness, darkness, blur, sight through
    walls, zombie memory): Stat effect in the Item Builder. Only the color is not a stat.
  - How well zombies outside are seen is a player stat that starts at 0 (`PlayerSettings`, Vision); the upgrade
    **Camera Feed** adds 35 out of 100, up to 3 times. It is in the `UpgradePool`.
- **Screen edge glow** (2026-12-26): the frame of the screen turns blue while time is slow and red when a zombie is
  within 2 cells; stronger = more. Colors, strength, thickness and fade are on
  `Assets/Prefabs/UI/Screen Edge Glow.prefab`; untick `ScreenEdgeGlow` to turn it off.

### Zombies, patterns and difficulty

- **Horde patterns are assets** (`feat/pattern-definitions`): `PatternDefinition` in `Assets/Settings/Patterns/` =
  layers (play together) of steps (Fan / Ring / Row, aim, spin, swing, curve, repeats, pauses). The Inspector plays
  the pattern live; drag in it to move the player. 18 patterns: Line, Fan, Wall with gap, Spiral, Burst, Crossfire +
  Sweeper, Curtain, Pinwheel, Double spiral, Bloom, Pincer + Charge, Arrowhead, Slalom, Ambush, Zigzag, Scissors. New
  one: Create > SuperBulltHell > Horde Pattern, then tick "In <tower>" for each tower that should use it. Cost,
  interest, density and placement are stored in the pattern asset and can be edited there or in the pattern table of a
  tower (same values).
  - Rows (Wall with gap, Curtain) leave the spawn point together as one point and open into a straight line while
    walking (`HordeSettings.rowOpenDistance`).
  - Zombies are pooled `Bullet`s, **same size as the player**, spaced so they never overlap (plus a separation pass).
- Knapsack director (budget + density, variety via decaying value of repeated copies) and BFS validator with danger
  cells in front of active spawns.
- Obstacles: walls kill zombies, zombies pass through glass, desks get shoved/damaged and break into debris.
- **Zombies walk at 7.34 cells per second** instead of 2.4 (`HordeSettings.baseSpeed`, Gal, 2026-12-26), so older
  difficulty measurements no longer hold.
- **Horde head start** (2026-12-26): on random floors the horde has already been walking when the player arrives (1.5
  game seconds on floor 1, up to 4), set per tower in `TowerRules`. Before, floors started empty and the player (6
  cells per second) was half way before zombies reached the middle. Measured by a script that walks the safe path
  without dodging, 100 floors: 1.4 hits per floor instead of 0.8. Not a real run.
- **Every tower has its own rules** (`TowerRules` inside `TowerAsset`): pattern list, budget curve, density cap per
  zone and its growth per floor, extra rooms with spawns per floor (`spawnRoomsPerFloor`, 1 in the main tower),
  variety, zombie speed, lingering. Each section can add or remove density / budget for its floors (`extraDensity`,
  `extraBudget`). Edit in the Tower Builder side panel ("Structure" and "Difficulty & patterns" tabs) or in the tower
  Inspector; both show the **Density per floor** graph (bars = density really placed, line = the most that fits,
  colors = sections).

### Floors, rooms and objects

- Floor generation: each template sets its own size and number of zones, from 28x16 with 3 zones (offices) to 45x12
  (server room) and 30x30 (garage) with 4. Entrance left, stairwell right, everything else comes from room stamps.
- **Room stamps** (`feat/room-stamps`): floors are built **only** from hand-painted pieces; the random interior walls
  / glass / desk clusters are gone (Gal: "only what I create").
  - `RoomStamp` asset = cells, desks, vents, size, anchor (Anywhere / AgainstWall), mirror, rotate (`canRotate`:
    Anywhere stamps may turn 90/180/270 degrees, e.g. a 4x2 desk block becomes 2x4), `editorColor`. Paint it in its
    Inspector (same painter as the Special Floors window).
  - A template lists stamps in `FloorSettings.roomStamps`, each with **its weight on that template**
    (`WeightedRoomStamp`: one stamp can be common on one floor type and rare on another), + `roomsMin/Max`;
    `RoomPlacer` places them.
  - **Spawn points also come only from stamps**: vents inside a stamp, and doors / elevators / windows in
    `RoomStamp.wallSpawns` (AgainstWall stamps; painted in the grey wall row under the stamp in its Inspector).
    `FloorSettings.spawnRoomsMin` = the first N rooms are picked from stamps with spawns, so floors have zombies.
  - Empty list = an open floor with no zombies (warnings in the template Inspector and the Tower Builder).
  - Every room shows as a colored box with its name in the Tower Builder and the Scene-view gizmos.
  - **Room brush** (Special Floors window): pick a stamp + flips + rotation (R turns 90 degrees), click to place;
    under the map is a list of the floor's rooms with Remove.
  - Examples: `Assets/Settings/Rooms/Offices` (spawn rooms: Elevator Lobby, Office Door, Window Bay),
    `Rooms/Server Room` (Freight Elevator, Service Door), used by `OfficeFloorSettings`, `ServerRoomFloorSettings`
    (Server Room look) and the tower's `FloorSettings` (4-9 spawns per floor over 100 seeds). `SafeFloorSettings` has
    no rooms (open floor).
  - New stamp: Create > SuperBulltHell > Room Stamp.
- Templates also have: allowed patterns, budget multiplier and bonus.
- **Floor looks** (`feat/floor-themes`): each floor can have its own prefab set (`EnvironmentPrefabs`). Pick it on the
  template (`FloorSettings.environment`); a special floor may have its own. New look: right-click a set >
  SuperBulltHell > New Theme From This Prefab Set (prefab variants in `Assets/Prefabs/Themes/<name>/`). Every area of
  the tower has its look; Offices wear the default set.
- **Object spawns** (`feat/object-spawns`): every floor prefab (tile, wall, desk, door...) has an `ObjectSpawn` with
  groups: how many (per copy or per floor) + a chance in percent per prefab. Edit it in the prefab's Inspector, drop
  prefabs in. First content: 11 office items (`Assets/Prefabs/Objects`), blood on floor / walls / desks
  (`Objects/Blood`), rare. Small items (`LooseItem`) fly off desks that are hit and get pushed by zombies, the player
  and shots; chairs, boxes and big plants block like desks. New item: any prefab; add `LooseItem` (moves) or `Desk`
  (blocks), or neither (stays put). Menu SuperBulltHell > Set Up Object Spawns creates missing items and groups.
- **Furniture of any size** (`claude/tower-areas-7b1973`): `Furniture` on a prefab = one piece of N x M cells, painted
  with the Furniture brush (palette, R turns, Flip) in room stamps and on special floors. With a `Desk` it blocks
  (`fixedInPlace` = never moves or breaks); without one it lies flat (lines, mats). New piece: SuperBulltHell >
  Furniture Maker, or right-click a model / picture > Make Furniture. To change how a piece looks, replace the sprite
  on the `Art` child of its prefab in `Assets/Prefabs/Furniture`.

### The tower and its areas

- **Tower Builder** (`feat/tower-builder`): menu **SuperBulltHell > Tower Builder**. Structure side panel (toggle in
  the toolbar) = sections (template `FloorSettings` + any floor count); floor list + selected floor: "This floor is" =
  Random or any special floor of the project, a preview, Play from here. "Make special floor from this" keeps the
  random floor you see as a new special floor and opens it in the Special Floors window. Last floor -> ESCAPED -> new
  run. `Assets/Settings/Game/Tower.asset` (Offices, Cafeteria, Gym, ServerRoom, Parking Garage, 5 floors each = 25;
  floor 1 is the special floor Roof) is wired into Game.unity.
- **Cafeteria** (floors 6-10): `CafeteriaFloorSettings`, 8 stamps in `Rooms/Cafeteria`, look `Cafeteria`. 40 seeds per
  floor: always a safe path and zombies. Seen in Play, not played by hand.
- **Gym** (floors 11-15) and **Parking Garage** (21-25): `GymFloorSettings`, `ParkingGarageFloorSettings`, 10 stamps
  in `Rooms/Gym`, 19 in `Rooms/Parking Garage`, a look each. Cars take 2x4 cells, trucks 2x5; one Car prefab picks a
  random picture. Their first pictures came from the VNB-Leo gym set and Kenney Car Kit, since replaced. 30 seeds per
  floor over all 25 floors: always a safe path and zombies. Both seen in Play, not played by hand.
- **Fuller Parking Garage** (`feat/remove-tower-look`, 2026-12-26): long rows of parked cars side by side
  (`Long Car Row`, `Car Aisle`, `Long Wall Row`, `Burned Car Row`), five more rooms (Car Crash, Drain Lane, Fire Truck
  Bay, Burned Row, Tractor Corner), new vehicles (burned car, race car, fire truck, tractor, more pictures for Car and
  Truck) and 13 patterns. The tower's `maxBudget` went from 60 to 80, so the budget keeps growing to floor 25.
  Density, 40 seeds per floor: about 40-41 on floors 21-25, above the server room (32-34); always a safe path. Seen in
  Play captures, not played by hand.

### Special floors

- **Special floors are assets** (`feat/items`): `SpecialFloor` in `Assets/Settings/Special Floors` = opening words, a
  template (or a floor painted by hand), zombies on / off and a mix of **parts**: Heal, Survivors, Upgrades, Guide
  (lines of text that wait for a time or for something the player does), Place (any prefab, can come back), Hold Out,
  Boss (HP, phases of horde patterns). A part can keep the **stairwell closed** until it is done. Make them in
  **SuperBulltHell > Special Floors** ("Play this floor" plays it alone), then pick it for a floor in the Tower
  Builder: it replaces that floor, the tower keeps its length.
  - All hand painting is here too: brushes, rooms (picked from pictures), zones, pattern of each door or vent, copy /
    paste of a map.
  - **Texture brush**: another floor under a whole room (a click fills the stamp or the closed room) or cell by cell:
    tiles of any look, a picture, a color. Own pictures: drop sprites into `Assets/Art/Floor Textures`.
  - **"Place people, items and objects in the Scene"**: opens the real floor in the Scene view with a palette (people,
    items, weapons, furniture, objects, blood); click to place, then move / turn / scale with Unity's own tools. Any
    prefab can be dragged in.
  - **People** (`Npc`, 10 in `Assets/Prefabs/People`) say their lines when the player comes close; write the lines in
    the Inspector. Menu Set Up People creates missing ones.
  - Examples, all first drafts: Roof (first lesson), Safe Zone, Subject Zero (boss). **Only the Roof is placed in the
    tower (floor 1)**: today no floor is safe and the last one has no boss. The areas Gal wanted first are ready now.

### Items and weapons

- **Weapons are assets** (`feat/weapons`; 6 so far in `Assets/Settings/Weapons`): `WeaponDefinition` = 2D picture,
  hand and muzzle points, ammo, single / automatic, burst, bullets per shot + spread, pierce, range, and how much each
  shot pushes time. Make them in **SuperBulltHell > Weapon Builder** (live shooting range, presets, picture from a 3D
  model). The last shot throws the weapon away; the player is unarmed until they pick one up (E). A weapon in the
  world is one more item of the object spawns: a pickup prefab per weapon (`Assets/Prefabs/Weapons`). Drop the weapon
  asset or its prefab into a group.
  - Aim: mouse + click (gamepad right stick + trigger, west button picks up).
- **Items are assets** (`feat/items`): `ItemDefinition` in `Assets/Settings/Items` = picture, one line of story, how
  it is used (at once / from the pocket with **Q**), a list of effects to mix (Stat, Heal, Armor) and how long it
  lasts (run / floor / seconds, max copies). Make them in **SuperBulltHell > Item Builder**, then drop the item into a
  group of an object's `ObjectSpawn`. Taken with E like weapons.
  - **Rules** make an item react: when (12 events, or all the time) + if (conditions) + do (effects), with stacks,
    cooldown and a limit per floor, all chosen in the Item Builder without code.
  - Six upgrades that last the whole run are made only of these blocks: Steady Hand, Zero Pulse, Adrenaline, No
    Looking Back, Thick Skin, Shockwave. They no longer lie on the floor: **the Safe Zone offers 3 different ones, the
    player takes one** (`UpgradePool.asset`: which, weights, how many). Until a safe floor is in the tower, upgrades
    can't be found in a run.
  - First six: Serum Syringe, Stable Serum, Security Vest, First Aid Kit, Running Shoes, Coffee; about one item every
    nine floors (14 in 120).

### Art and sound

- **Prefabs for everything** (`feat/env-prefabs`): every floor object and the horde emitters are prefabs listed in
  `EnvironmentPrefabs`; code only places them.
- **Dead Descent art** (`feat/dead-descent-art`, 2027-01-02): 716 pictures from a teammate, in `Assets/Art`, and
  **every old picture the game showed is replaced**, in the prefabs, without code: cop, zombies, boss, people, tiles,
  walls, glass, doors, elevators, windows, vents, desks, blood, papers, shots, crosshair, item glow, burnt cars, next
  to the furniture, objects, items and weapons. Each look has its area's pictures (the default look = Office).
  Zombies, office desks, zombie stains, debris and blood pick one of several pictures with `RandomLook`. Pictures are
  at scale 1 (Pixels Per Unit holds the size) and white; only debris, shots, crosshair, glow and highlight keep a
  tint. Still plain shapes on purpose: `Outside` (dark band), `Vision Darkness`, the debug marks.
  `Zombie*_Facing_Up.png` are turned copies, because `Bullet` expects a picture that points up; they can go once it
  can take one that faces right. Weapons are seen from above, so their hand and muzzle points moved to the middle
  line, and the held weapon is drawn under the cop. `Docs/Art Handoff/HANDOFF.md` explains every picture (frames,
  speeds, what goes where) and its open decisions; `art_manifest.csv` has the sizes.
- **Old art deleted** (Gal, 2027-01-02): the whole `Assets/ThirdParty` (Kenney, KayKit, Quaternius, VNB-Leo, Skywolf
  packs: models, sprites, impact sounds) and the old pictures nothing used. They stay in the git history (last commit
  with them: `1a2c4bf`). The four plain shapes in `Assets/Art/Sprites` stay: `Square` and `Circle` are used in the
  game, all four by `PrefabDefaults`. The Texture brush now offers only `Assets/Art/Floor Textures`.
- **Sound** (`feat/sound`, 2027-01-01): Ziv's music and effects ("Frozen Bullets"), only for what already happens in
  the game. Every floor template and special floor has a `music` track; each track has a frozen twin that fades in
  after 3 seconds without walking or moving the mouse (`frozenAfterSeconds`) and leaves at once on either. Short
  pieces for run start, stairs, death and win. All effects, volumes and distances are in `SoundSettings.asset`. Played
  and approved by Ziv. Ready but not in the project, because nothing in the game uses them yet: reload, shell drop,
  alarm, barricade, survivor knock, clue found, menu and pause sounds, and the music for the menu and four more
  levels.

### Cleanups and history

- **Naming pass**: unclear names renamed (settings fields, `GeneratedFloor`, `ArtSettings` -> `PrefabDefaults`,
  `LevelGenerator.fallbackFloorSettings`, ...); a few old serialized names are still read via `FormerlySerializedAs`.
- **Cleanup**: removed the first prototype (SampleScene, `BulletEmitter`, `EnemySpawner`, `Prefabs/Enemies`,
  `Prefabs/Bullet.prefab`) and the unused URP scene template. Every remaining script and asset is in use.
- Branches merged so far: `feat/floor-grid`, `horde-patterns`, `knapsack-director`, `path-validator`, `obstacles`,
  `shooting`, `run-loop`, `hud-debug` -> `demo`; then `feat/modular-architecture`, `feat/time-effectors` -> `main`;
  `feat/tower-builder` (+ `feat/remove-prototype`), `feat/env-prefabs`, `feat/naming-pass`, `feat/floor-themes`,
  `feat/room-stamps`, `feat/room-weights-per-floor`, `feat/pattern-definitions`, `feat/weapons` + `feat/object-spawns`
  -> `main`; `feat/items` + `claude/tower-areas-7b1973`, merged into `feat/items`; then `feat/special-floor-picker`,
  `feat/floor-editing` -> `main` (2026-12-24). `feat/dead-descent-art` -> `main` (2027-01-02).
- **Code cleanup** (2027-01-02, `feat/code-cleanup`): dead code, duplicates and old names removed. Checked after the
  merge: 500 tower floors (25 floors x 20 seeds) and 15 special floor runs are identical to before; Play on floors 1,
  5, 8, 13, 23, Safe Zone and Subject Zero without console errors or warnings; shooting, being hit and breaking a desk
  work. Not played by hand.

## Known problems

- Item pictures in the HUD (`ItemsView`, OnGUI) look paler than in the world. Goes away with a real UI.
- The menus **Set Up People**, **Set Up Object Spawns** (also makes the blood) and **Set Up Weapons** take their
  pictures from packs in `Assets/ThirdParty` that were deleted. They keep what exists, but can't make a missing
  person, object, blood stain or weapon picture again.
- If no layout has a safe path after `maxGenerateAttempts`, the fallback floor has no rooms, so no zombies.
- Problems of the difficulty and the director are in `Docs/Guide/Backlog.md`.

## Not verified yet

### Time, player and view

- Sample world of the vision cone: drawn and run on all 25 floors by script; aiming and moving by mouse were not
  tried.
- Walls blocking the cone and the blur: seen in captures from Play (floors 8 and 17) and in the sample world, not
  played by hand; small bright papers leave a faint grain in the blur.
- Zombies fading out after they were seen: measured by script in Play (2.0 game seconds), not played by hand.
- Items that change the cone: every stat was changed and restored by script in Play, and the V key pressed by script;
  no item that changes the shape of the cone exists yet.
- Vision cone: seen in captures from Play (two directions, visibility 0 / 35 / 105, switched off), then tried by Gal,
  who chose the angle, length, circle, darkness, blur and memory now on the prefab. The upgrade was not picked up in
  Play; its stat was added by script. Bosses and shots are not hidden.
- Screen edge glow: seen in Play screenshots taken by script (full speed, slow, zombie close), not played by hand. The
  screenshots did not include the texts of the HUD, so check they are readable over the color. Strengths are first
  guesses.
- The head start and the two new time effectors were not played by hand; the mouse one was never moved by a real
  mouse. Their numbers are first guesses.
- The shot time-pulse (`TimePulseEffector`) compiles and is wired but was not play-tested with a real click. Test:
  Play, stand still, click -> HUD shows `TIME xN (Shot)` and time jumps then fades.

### Zombies, floors and the whole tower

- Difficulty of the 12 newer patterns (all but the first 6): drawn, simulated and run on autopilot, not played by
  hand. Numbers are first guesses.
- Items, special floors and the new areas together (merged 2026-12-24): 500 generated floors and one scripted walk
  through all 25 floors in Play, no errors. Nobody played them by hand. Painting furniture on a special floor was not
  tried.
- Floor, desks, debris, splats, spawn markers and the debug overlay were play-tested.

### Editing floors, rooms and special floors

- Floor editing: textures, rooms and placing in the Scene were tested with simulated clicks, Undo included, and one
  such floor in Play by script. Not used by hand yet; dragging a prefab from the Project window was not tried.
- Special floors: every part and a whole tower of special and normal floors were run in Play by script, not by hand.
  The boss was never fought for real: its HP, phases and the pistols that come back are guesses. Painting a special
  floor by mouse and the "Add part" menu were not clicked.
- Special Floors painting by hand (mouse): the drawing of both windows, picking a floor, its Undo, Play from here and
  the ESCAPED win were tested by script/autopilot, not by clicking. Try every brush once and Undo.
- Stamp wall row: conversion tested by script (round trip), but the Inspector capture came out blank in that session,
  so the wall row was never seen drawn. Check it once by eye.
- Room stamp Inspector painting and the Room brush of the Special Floors window by mouse (drawn and checked in
  captures; stamps and hand-placed rooms were made by script: add/remove/clone round trip tested). All example stamps
  use anchor Anywhere (Gal: rooms anywhere on the floor, not only by a wall). AgainstWall stays available; wide
  AgainstWall stamps fit rarely (solid cells must avoid the space in front of wall spawns).

### Items and weapons

- Rules: every condition, every effect except Create Object, and 8 of the 12 events (plus "All the time") were run in
  Play by script (some raised by hand), not played. How strong the upgrades are, alone and together, is a guess.
- The choice on safe floors was run by script on a tower that existed only in memory: not with the E key and not in
  the real tower.
- Items: every effect, timers, the end of a floor, a new run, picking up and swapping were checked in Play by script,
  not with the real Q / E keys. Numbers and chances are first guesses. In the Item Builder, drawing and adding effects
  were checked, not clicking by hand.
- Weapons: swap, shot, time push, last-shot throw and picking up unarmed were checked in Play by script, not with a
  real mouse click or the E key. Burst Rifle, SMG, Revolver and Sniper Rifle numbers are first guesses, not played. In
  the Weapon Builder the drawing was checked; the "In the world" part and dropping a weapon asset into a spawn group
  were not; dragging the hand / muzzle points and shooting in the range by mouse were not.

### Art

- Dead Descent art: sizes and colors checked by script in every prefab; floors 1, 3, 8, 13, 18 and 23, Subject Zero
  and Safe Zone started in Play and looked at in captures, one shot fired by script. Not played by hand.

## Story

Full text: `Docs/Story.md` (Word version for submission: `Docs/Story.docx`). Draft by Gal + Claude, not yet reviewed
by Ziv and Tomer. None of it is in the game yet beyond the existing roof / safe floor / death banners.

What each part of the story explains in the game (this is not in `Docs/Story.md`):

- The cop is the only test that worked: the time mechanic. When he stands still, the world stands still.
- A helicopter drops him with a pistol and a few bullets: limited ammo, and reaching stairwells instead of killing.
- Subject Zero moves the whole horde: the patterns, and why deeper floors are denser.
- By the time he is back on the roof, Subject Zero has moved its pieces: why floors regenerate.
