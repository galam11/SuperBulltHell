# SuperBulltHell project guide

Guidance for AI agents (Claude Code, Codex) and teammates working in this repository. It is also the team's
**handoff document**: read "Where we are" and "Next steps" to continue exactly where the last session stopped.

> **Rule: update this file at the end of every work session** (see "Working together").
> This is the only guide: `CLAUDE.md` just loads it, so never write anything there.

## The game

A cop descends a zombie-infested skyscraper floor by floor, from the roof to the basement lab where the
outbreak started. Each floor must be crossed to the stairwell on the opposite side.

- **Zombies are bullets.** They don't act as individual enemies: they stream out of doors, elevators, vents
  and windows in bullet-hell patterns (lines, fans, walls with a gap, spirals, bursts, crossfire).
- **SUPERHOT time.** Time moves when the player moves; standing still nearly freezes the world.
  Other things can push time too (a gunshot makes the world lurch forward).
- **The goal is to reach the stairwell, not to kill.** Limited ammo punches holes in streams.
- **PCG (the course focus).** A "director" uses a knapsack algorithm to pick which horde patterns each floor
  gets under a budget that grows with depth, rewarding variety and capping density per zone. A BFS check
  guarantees a safe path from entrance to exit; otherwise the floor is regenerated.
- **Roguelike loop.** Death sends the cop back to the roof (helicopter extraction). Every 5th floor is a
  safe survivors floor. The final floor holds the boss (the source of the infection).

## The story (draft)

Full text: `Docs/Story.md` (Word version for submission: `Docs/Story.docx`). Draft by Gal + Claude, not yet reviewed by
Ziv and Tomer. None of it is in the game yet beyond the existing roof / safe floor / death banners.

- **The lab**: a secret lab in the tower's basement worked on a serum that stretches a second, so a person can think
  and react while the world almost stops.
- **The zombies**: on most test subjects it did the opposite: the body kept running, the mind was left behind. They
  only know how to move forward, and they climb up from the basement.
- **The cop**: the only test that worked. He signed up for a "sleep study", was told it failed, and does not know what
  he was given. *Explains the time mechanic: when he stands still, the world stands still.*
- **The mission**: the tower is sealed and the lobby is lost, so a helicopter drops him on the roof with a pistol and a
  few bullets. *Explains limited ammo and reaching stairwells instead of killing.*
- **Subject Zero (the boss)**: the first person the serum broke. Waits in the basement and moves the whole horde like
  fingers of one hand. *Explains the patterns, and why deeper floors are denser.*
- **The survivors**: trapped employees on the safe floors. They heal him and reveal the truth in pieces: a locked floor
  on the elevator panel, white coats at night, a list of names that includes his.
- **Death**: the helicopter pulls him out and returns him to the roof; by then Subject Zero has moved its pieces.
  *Explains why floors regenerate.*
- **Why he goes back**: only he can stand still in front of the horde and live, and the answer to what he is waits below.
- **Music ideas**: follows time (still = drone and heartbeat, moving = drums and bass); heavier with depth; a warm
  melody only on survivor floors, and Subject Zero's theme is the same melody, broken.

## Where we are (status)

_Last updated: 2027-01-02 (Gal + Claude)._

Branch `main` has a playable demo of the core loop, the **Tower Builder** (designed tower, hand-made special
floors; a tower without sections = endless descent) and every floor object built from **prefabs** (all merged 2026-12-14).

Done:
- Player movement on real time; time system with effectors (see Architecture).
- Floor generation: 28x16 grid, 3 zones, entrance/stairwell, interior walls, glass, desks, spawn points
  (door / elevator / window in top+bottom walls, optional side walls per template, optional vent per zone).
- **Horde patterns are assets** (`feat/pattern-definitions`): `PatternDefinition` in `Assets/Settings/Patterns/` =
  layers (play together) of steps (Fan / Ring / Row, aim, spin, swing, curve, repeats, pauses). The Inspector plays the
  pattern live; drag in it to move the player. 18 patterns: Line, Fan, Wall with gap, Spiral, Burst, Crossfire +
  Sweeper, Curtain, Pinwheel, Double spiral, Bloom, Pincer + Charge, Arrowhead, Slalom, Ambush, Zigzag, Scissors. New one: Create > SuperBulltHell > Horde Pattern, then tick
  "In <tower>" for each tower that should use it. Cost, interest, density and placement are stored in the pattern asset and can be edited there or in
  the pattern table of a tower (same values).
  Rows (Wall with gap, Curtain) leave the spawn point together as one point and open into a straight line while
  walking (`HordeSettings.rowOpenDistance`).
  Zombies are pooled `Bullet`s, **same size as the player**, spaced so they never overlap (plus a separation pass).
- Knapsack director (budget + density, variety via decaying value of repeated copies) and BFS validator
  with danger cells in front of active spawns.
- Obstacles: walls kill zombies, zombies pass through glass, desks get shoved/damaged and break into debris.
- Run loop: 3 HP, death -> roof, safe floor every 5th (heals), budget grows per floor, emitters speed up
  the longer you linger, zombie speed scales with depth.
- **Weapons are assets** (`feat/weapons`; 6 so far in `Assets/Settings/Weapons`): `WeaponDefinition` = 2D picture, hand and muzzle
  points, ammo, single / automatic, burst, bullets per shot + spread, pierce, range, and how much each shot pushes time.
  Make them in **SuperBulltHell > Weapon Builder** (live shooting range, presets, picture from a 3D model). The last shot
  throws the weapon away; the player is unarmed until they pick one up (E). A weapon in the world is one more
  item of the object spawns: a pickup prefab per weapon (`Assets/Prefabs/Weapons`). Drop the weapon asset or its prefab into a
  group. Aim: mouse + click (gamepad right stick + trigger, west button picks up).
- HUD, banners, debug panel; Tab debug overlay; Scene-view gizmos; edit-mode floor preview.
- Code split into single-purpose components with settings as ScriptableObjects (see Architecture).
- **Prefabs for everything** (`feat/env-prefabs`): tiles, walls, glass, entrance, stairwell, outside band, desks,
  spawn markers, splats, debris, survivors, debug marks and horde emitters are prefabs listed in
  `EnvironmentPrefabs`; code only places them. Edit their look in `Assets/Prefabs/`.
- **Floor looks** (`feat/floor-themes`): each floor can have its own prefab set (`EnvironmentPrefabs`).
  Pick it on the template (`FloorSettings.environment`); a special floor may have its own. Empty slots fall back to the scene default set. New look: right-click a
  set > SuperBulltHell > New Theme From This Prefab Set (prefab variants in `Assets/Prefabs/Themes/<name>/`).
  Example: `Server Room` (dark teal). Not assigned to any section yet.
- **Naming pass**: unclear names renamed (settings fields, `GeneratedFloor`, `ArtSettings` -> `PrefabDefaults`,
  `LevelGenerator.fallbackFloorSettings`, ...); old serialized names kept via `FormerlySerializedAs`.
- **Cleanup**: removed the first prototype (SampleScene, `BulletEmitter`, `EnemySpawner`, `Prefabs/Enemies`,
  `Prefabs/Bullet.prefab`) and the unused URP scene template. Every remaining script and asset is in use.
- **Tower Builder** (`feat/tower-builder`): menu **SuperBulltHell > Tower Builder**. Structure side panel (toggle in the toolbar) = sections
  (template `FloorSettings` + any floor count); floor list + selected floor: "This floor is" = Random or any special floor of the project,
  a preview, Play from here. **Nothing is painted here**; "Make special floor from this" keeps the random floor you see as a new special
  floor and opens it in the Special Floors window, where all painting is. Last floor -> ESCAPED -> new run. `Assets/Settings/Game/Tower.asset`
  (Offices, Cafeteria, Gym, ServerRoom, Parking Garage, 5 floors each = 25; floor 1 is the special floor Roof) is wired into Game.unity.
- **Room stamps** (`feat/room-stamps`): floors are built **only** from hand-painted pieces; the random
  interior walls / glass / desk clusters are gone (Gal: "only what I create"). `RoomStamp` asset = cells, desks,
  vents, size, anchor (Anywhere / AgainstWall), mirror, rotate (`canRotate`: Anywhere stamps may turn
  90/180/270 degrees, e.g. a 4x2 desk block becomes 2x4), `editorColor`. Paint it in its Inspector (same
  painter as the Tower Builder). A template lists stamps in `FloorSettings.roomStamps`, each with **its weight on that
  template** (`WeightedRoomStamp`: one stamp can be common on one floor type and rare on another), + `roomsMin/Max`;
  `RoomPlacer` places them. **Spawn points also come only from stamps**: vents inside a stamp, and doors /
  elevators / windows in `RoomStamp.wallSpawns` (AgainstWall stamps; painted in the grey wall row under the stamp
  in its Inspector). `FloorSettings.spawnRoomsMin` = the first N rooms are picked from stamps with spawns, so
  floors have zombies. The random wall/side/zone spawns and their template fields are gone. Empty list = an
  open floor with no zombies (warnings in the template Inspector and the Tower Builder).
  Every room shows as a colored box with its name in the Tower Builder and the Scene-view gizmos.
  **Room brush** (Special Floors window): pick a stamp + flips + rotation (R turns 90 degrees), click to place; under the map is a list of
  the floor's rooms with Remove. Examples: `Assets/Settings/Rooms/Offices` (spawn rooms: Elevator Lobby, Office Door,
  Window Bay), `Rooms/Server Room` (Freight Elevator, Service Door), used by `OfficeFloorSettings`,
  `ServerRoomFloorSettings` (Server Room look) and the tower's `FloorSettings` (4-9 spawns per floor over 100 seeds).
  `SafeFloorSettings` has no rooms (open floor). New stamp: Create > SuperBulltHell > Room Stamp.
- **Every tower has its own rules** (`TowerRules` inside `TowerAsset`): pattern list, budget curve, density cap per zone
  and its growth per floor, extra rooms with spawns per floor (`spawnRoomsPerFloor`, 1 in the main tower), variety, zombie speed, lingering. `DirectorSettings` is gone. Each section can add or remove
  density / budget for its floors (`extraDensity`, `extraBudget`). Edit in the Tower Builder side panel ("Structure" and
  "Difficulty & patterns" tabs) or in the tower Inspector; both show the **Density per floor** graph
  (bars = density really placed, line = the most that fits, colors = sections).
- Procedural templates now also have: allowed patterns, door/window/
  elevator weights, budget multiplier/bonus, side-wall spawn chance.
- **Object spawns** (`feat/object-spawns`): every floor prefab (tile, wall, desk, door...) has an `ObjectSpawn` with groups:
  how many (per copy or per floor) + a chance in percent per prefab. Edit it in the prefab's Inspector, drop prefabs in.
  First content: 11 office items (`Assets/Prefabs/Objects`), blood on floor / walls / desks (`Objects/Blood`), rare.
  Small items (`LooseItem`) fly off desks that are hit and get pushed by zombies, the player and shots; chairs, boxes and
  big plants block like desks. New item: any prefab; add `LooseItem` (moves) or `Desk` (blocks), or neither (stays put).
  Menu SuperBulltHell > Set Up Object Spawns creates missing items and groups.
- **Items are assets** (`feat/items`): `ItemDefinition` in `Assets/Settings/Items` = picture, one line of story, how
  it is used (at once / from the pocket with **Q**), a list of effects to mix (Stat, Heal, Armor) and how long it lasts (run / floor / seconds,
  max copies). Make them in **SuperBulltHell > Item Builder**, then drop the item into a group of an object's `ObjectSpawn`. Taken with E like
  weapons. **Rules** make an item react: when (12 events, or all the time) + if (conditions) + do (effects), with stacks, cooldown and a limit per floor, all
  chosen in the Item Builder without code. Six upgrades that last the whole run are made only of these blocks: Steady Hand, Zero Pulse,
  Adrenaline, No Looking Back, Thick Skin, Shockwave. They no longer lie on the floor: **the Safe Zone offers 3 different ones, the player takes one**
  (`UpgradePool.asset`: which, weights, how many). The groundwork works, but **no floor of the tower is safe yet**, so upgrades can't be found in a run. First six: Serum Syringe, Stable Serum, Security Vest, First Aid Kit, Running Shoes, Coffee; about one item every nine floors (14 in 120).
  All the player's numbers are in `PlayerSettings`.
- **Special floors are assets** (`feat/items`): `SpecialFloor` in `Assets/Settings/Special Floors` = opening words, a template (or a floor painted by hand),
  zombies on / off and a mix of **parts**: Heal, Survivors, Upgrades, Guide (lines of text that wait for a time or for something the player does), Place (any prefab,
  can come back), Hold Out, Boss (HP, phases of horde patterns). A part can keep the **stairwell closed** until it is done. Make them in
  **SuperBulltHell > Special Floors** ("Play this floor" plays it alone), then pick it for a floor in the Tower Builder: it replaces that floor, the tower keeps its length.
  All hand painting is here too: brushes, rooms (picked from pictures), zones, pattern of each door or vent, copy / paste of a map.
  **Texture brush**: another floor under a whole room (a click fills the stamp or the closed room) or cell by cell: tiles of any look, a picture, a color. Own pictures: drop sprites into `Assets/Art/Floor Textures`.
  **"Place people, items and objects in the Scene"**: opens the real floor in the Scene view with a palette (people, items, weapons, furniture, objects, blood); click to place, then move / turn / scale with Unity's own tools.
  Any prefab can be dragged in. **People** (`Npc`, 10 in `Assets/Prefabs/People`) say their lines when the player comes close; write the lines in the Inspector. Menu Set Up People creates missing ones.
  Examples, all first drafts: Roof (first lesson), Safe Zone, Subject Zero (boss). **Only the Roof is in the tower (floor 1)**; the areas Gal wanted first are ready now.
- **Furniture of any size** (`claude/tower-areas-7b1973`): `Furniture` on a prefab = one piece of N x M cells, painted with the Furniture brush
  (palette, R turns, Flip) in room stamps and on special floors. With a `Desk` it blocks (`fixedInPlace` = never moves or breaks);
  without one it lies flat (lines, mats). New piece: SuperBulltHell > Furniture Maker, or right-click a model / picture > Make Furniture.
  To change how a piece looks, replace the sprite on the `Art` child of its prefab in `Assets/Prefabs/Furniture`.
- **Cafeteria** (floors 6-10): `CafeteriaFloorSettings`, 8 stamps in `Rooms/Cafeteria`, look `Cafeteria`. Models from KayKit Restaurant and
  Furniture Bits. 40 seeds per floor: always a safe path and zombies. Seen in Play, not played by hand.
- **Gym** (floors 11-15) and **Parking Garage** (21-25): `GymFloorSettings`, `ParkingGarageFloorSettings`, 10 stamps each in `Rooms/Gym` and
  `Rooms/Parking Garage`, a look each. Cars take 2x4 cells, trucks 2x5; one Car prefab picks a random picture. Their first pictures came from the VNB-Leo gym set
  and Kenney Car Kit, since replaced. 30 seeds per floor over all 25 floors: always a safe path and zombies.
  Density climbs 5, 12 (floor 5), 15 (10), 16 (15), 22 (20), 22 (25). ServerRoom has `extraBudget` -16 to keep that climb smooth.
  Both seen in Play, not played by hand.
- **Fuller Parking Garage** (`feat/remove-tower-look`, 2026-12-26): long rows of parked cars side by side (`Long Car Row`, `Car Aisle`, `Long Wall Row`,
  `Burned Car Row`), five more rooms (Car Crash, Drain Lane, Fire Truck Bay, Burned Row, Tractor Corner), new vehicles (burned car, race car, fire truck, tractor, more pictures
  for Car and Truck) and 13 patterns instead of 7. Now 30x30 with 4 zones. The tower's `maxBudget` went from 60 to 80, so the budget keeps growing to floor 25.
  Density, 40 seeds per floor: about 40-41 on floors 21-25 (was 24), above the server room (32-34); always a safe path. Seen in Play captures, not played by hand.
- **Zombies walk at 7.34 cells per second** instead of 2.4 (`HordeSettings.baseSpeed`, Gal, 2026-12-26), so older difficulty measurements no longer hold.
- **Lighter darkness outside the cone**: 0.159 (Gal, 2026-12-26). It is set on the Player in `Game.unity` and wins over the 0.75 on the Player prefab.
- **Follow camera** (`feat/follow-camera`, 2026-12-26): seen in Play captures on floors 2, 13, 18, 25, not played by hand. The stairwell is usually off screen at the start and nothing points to it yet.
- **Horde head start** (2026-12-26): on random floors the horde has already been walking when the player arrives (1.5 game seconds on floor 1,
  up to 4), set per tower in `TowerRules`. Before, floors started empty and the player (6 cells per second) was half way before zombies reached the middle.
  Measured by a script that walks the safe path without dodging, 100 floors: 1.4 hits per floor instead of 0.8. Not a real run.
- **Two more things push time**, on trial, both on in the Player prefab: `MouseMoveEffector` (moving the mouse) and `ZombieProximityEffector`
  (a zombie closer than 2 cells). Turn each component off there to compare.
- **Vision cone** (merged 2026-12-26): the player sees zombies only in a small circle around them and in a long cone where they aim. Walls block
  the cone (not the circle; glass and desks block nothing). The floor and furniture outside are dimmed and blurred, the stairwell too; walls and doors stay sharp. The `VisionCone` component on the Player prefab holds the numbers and is the switch.
  A zombie that was seen and leaves the cone fades out over 2 game seconds (`Zombie Memory`), so longer while time is slow. Outside the cone zombies are dark and blurred like the floor (Gal: sharp ones looked odd).
  On trial: is hiding them too hard? **V** in Play (or `Dim Zombies Outside` on the component) shows them dimly from the start; off by default.
  **Items can change every number of the cone** (angle, length, circle, softness, darkness, blur, sight through walls, zombie memory): Stat effect in the Item Builder. Only the color is not a stat.
  How well zombies outside are seen is a player stat that starts at 0 (`PlayerSettings`, Vision); the upgrade **Camera Feed** adds 35 out of 100, up to 3 times. It is in
  the `UpgradePool`, so it can only be found once a safe floor is in the tower.
- **Screen edge glow** (2026-12-26): the frame of the screen turns blue while time is slow and red when a zombie is within 2 cells; stronger = more.
  Colors, strength, thickness and fade are on `Assets/Prefabs/UI/Screen Edge Glow.prefab`; untick `ScreenEdgeGlow` to turn it off.
- **Sound** (`feat/sound`, 2027-01-01): Ziv's music and effects ("Frozen Bullets"), only for what already happens in the game. Every floor template and special floor has a `music` track;
  each track has a frozen twin that fades in after 3 seconds without walking or moving the mouse (`frozenAfterSeconds`) and leaves at once on either. Short pieces for run start, stairs, death and win. All effects, volumes and distances are in `SoundSettings.asset`. Played and approved by Ziv.
  Ready but not in the project, because nothing in the game uses them yet: reload, shell drop, alarm, barricade, survivor knock, clue found, menu and pause sounds, and the music for the menu and four more levels.
- **Dead Descent art** (`feat/dead-descent-art`, 2027-01-02): 716 pictures from a teammate, in `Assets/Art`, and **every old picture the game showed is replaced**, in the prefabs, without code: cop, zombies,
  boss, people, tiles, walls, glass, doors, elevators, windows, vents, desks, blood, papers, shots, crosshair, item glow, burnt cars, next to the furniture, objects, items and weapons. Each look has its area's pictures
  (the default look = Office). Zombies, office desks, zombie stains, debris and blood pick one of several pictures with `RandomLook`. Pictures are at scale 1 (Pixels Per Unit holds the size) and white; only debris, shots, crosshair, glow and highlight keep a tint.
  Still plain shapes on purpose: `Outside` (dark band), `Vision Darkness`, the debug marks. `Zombie*_Facing_Up.png` are turned copies, because `Bullet` expects a picture that points up; they can go once it can take one that faces right.
  Weapons are seen from above, so their hand and muzzle points moved to the middle line, and the held weapon is drawn under the cop.
  `Docs/Art Handoff/HANDOFF.md` explains every picture (frames, speeds, what goes where) and its open decisions; `art_manifest.csv` has the sizes.
- **Old art deleted** (Gal, 2027-01-02): the whole `Assets/ThirdParty` (Kenney, KayKit, Quaternius, VNB-Leo, Skywolf packs: models, sprites, impact sounds) and the old pictures nothing used. They stay in the git history
  (last commit with them: `1a2c4bf`). The four plain shapes in `Assets/Art/Sprites` stay: `Square` and `Circle` are used in the game, all four by `PrefabDefaults`.
  The menus Set Up People, Set Up Object Spawns, blood and weapon setup built their pictures from those packs: they still find what exists, but can't draw a deleted prefab again. The Texture brush now offers only `Assets/Art/Floor Textures`.

Known problem: item pictures in the HUD (`ItemsView`, OnGUI) look paler than in the world. Goes away with a real UI.

Not verified yet:
- Dead Descent art: sizes and colors checked by script in every prefab; floors 1, 3, 8, 13, 18 and 23, Subject Zero and Safe Zone started in Play and looked at in captures, one shot fired by script. Not played by hand.
- Sample world of the vision cone: drawn and run on all 25 floors by script; aiming and moving by mouse were not tried.
- Walls blocking the cone and the blur: seen in captures from Play (floors 8 and 17) and in the sample world, not played by hand; small bright papers leave a faint grain in the blur.
- Zombies fading out after they were seen: measured by script in Play (2.0 game seconds), not played by hand.
- Items that change the cone: every stat was changed and restored by script in Play, and the V key pressed by script; no such item exists as an asset yet.
- Vision cone: seen in captures from Play (two directions, visibility 0 / 35 / 105, switched off), then tried by Gal, who chose the angle, length, circle,
  darkness, blur and memory now on the prefab. The upgrade was not picked up in Play; its stat was added by script. Bosses and shots are not hidden.
- Screen edge glow: seen in Play screenshots taken by script (full speed, slow, zombie close), not played by hand. The screenshots did not include
  the texts of the HUD, so check they are readable over the color. Strengths are first guesses.
- The head start and the two new time effectors were not played by hand; the mouse one was never moved by a real mouse. Their numbers are first guesses.
- Items, special floors and the new areas together (merged 2026-12-24): 500 generated floors and one scripted walk through all 25 floors in Play, no errors.
  Nobody played them by hand. Painting furniture on a special floor was not tried.
- Floor editing: textures, rooms and placing in the Scene were tested with simulated clicks, Undo included, and one such floor in Play by script. Not used by hand yet; dragging a prefab from the Project window was not tried.
- Special floors: every part and a whole tower of special and normal floors were run in Play by script, not by hand. The boss was never fought for real: its HP,
  phases and the pistols that come back are guesses. Painting a special floor by mouse and the "Add part" menu were not clicked.
- Rules: every condition, every effect except Create Object, and 8 of the 12 events (plus "All the time") were run in Play by script (some raised by hand), not played. How strong the upgrades are, alone and together, is a guess.
- The choice on safe floors was run by script on a tower that existed only in memory: not with the E key and not in the real tower.
- Items: every effect, timers, the end of a floor, a new run, picking up and swapping were checked in Play by script, not with the real Q / E keys.
  Numbers and chances are first guesses. In the Item Builder, drawing and adding effects were checked, not clicking by hand.
- Weapons: swap, shot, time push, last-shot throw and picking up unarmed were checked in Play by script, not with a real mouse
  click or the E key. Burst Rifle, SMG, Revolver and Sniper Rifle numbers are first guesses, not played. In the Weapon
  Builder the drawing was checked; the "In the world" part and dropping a weapon asset into a spawn group were not; dragging the hand / muzzle points and shooting in the range by mouse were not.
- Difficulty of the 12 newer patterns (all but the first 6): drawn, simulated and run on autopilot, not played by hand. Numbers are first guesses.
- Special Floors painting by hand (mouse): the drawing of both windows, picking a floor, its Undo, Play from here and the
  ESCAPED win were tested by script/autopilot, not by clicking. Try every brush once and Undo.
- The shot time-pulse (`TimePulseEffector`) compiles and is wired but was not play-tested with a real click.
  Test: Play, stand still, click -> HUD shows `TIME xN (Shot)` and time jumps then fades.
- Stamp wall row: conversion tested by script (round trip), but the Inspector capture came out blank in that
  session, so the wall row was never seen drawn. Check it once by eye.
- If no layout has a safe path after `maxGenerateAttempts`, the fallback floor has no rooms, so no zombies.
- Room stamp Inspector painting and the Tower Builder Room brush by mouse (drawn and checked in captures;
  stamps and hand-placed rooms were made by script: add/remove/clone round trip tested).
  All example stamps use anchor Anywhere (Gal: rooms anywhere on the floor, not only by a wall). AgainstWall
  stays available; wide AgainstWall stamps fit rarely (solid cells must avoid the space in front of wall spawns).
- Floor, desks, debris, splats, spawn markers and the debug overlay were play-tested.

## Five-week plan (2026-12-16 to 2027-01-19)

_Agreed with Gal 2026-12-16. The end date is an assumption (no confirmed submission date), and so is the team size._

| Week | Goal | Work | Done when |
|---|---|---|---|
| 1 (Dec 16-22) | Stable base | ~~Finish and merge `feat/pattern-definitions`~~ (done); per-zone knapsack fix; tests for director, BFS and rooms; safe floor back in the tower | Same seed gives the same floor, tests pass |
| 2 (Dec 23-29) | Difficulty and PCG | ~~Density cap that grows with depth~~ (done, per tower); patterns per floor type; tool that runs hundreds of seeds and charts difficulty, variety and failures | Difficulty rises to the last floor; charts ready for the presentation |
| 3 (Dec 30-Jan 5) | Content, replayability | Server Room in the tower plus one more floor type; choice of 3 upgrades on safe floors; saved best floor | Full run with 3 different areas and choices |
| 4 (Jan 6-12) | Ending and feel | One boss with 2-3 phases built from existing patterns; sound; screen shake and hit effects; start of real art | Boss can be beaten; every action is heard and seen |
| 5 (Jan 13-19) | Submission, no new features | Menu, pause, real HUD; dev keys off; balancing with 5 outside players; build and presentation | Stable build a stranger understands alone |

Why this order (found by reading the code before `feat/pattern-definitions` was merged, game not run):
- **Difficulty seems to plateau around floor 6-7.** The budget keeps growing, but the density cap (5 per zone, 3 zones)
  blocks it: on floor 10 about 18 of 35 budget is placed. Estimate from a simplified simulation with the 6 old
  patterns and 4-9 random spawns. **Since addressed**: the cap and the rooms with spawns now grow with depth (see Next steps 0).
- **The knapsack picks patterns that cannot be placed**: it checks total density, but `Place` caps density per zone and
  drops what does not fit without picking a replacement. Still open.
- **The tower has no safe floor**, so 3 HP must last the whole run (25 floors now).

If time runs short: cut the extra floor type, the third boss phase and story first. Keep the director fix, charts,
safe floor, basic sound and the build. After submission: permanent meta-progression and more floor types.

## Next steps (backlog)

Claim an item by writing your name next to it (and your branch) before you start, so two people don't take
the same thing.

Agreed / likely next:
- **Dead Descent art, what is left** (needs code or new assets): the cop turns with the aim (he always faces right now); walking, hit and death frames; open doors while zombies come out; zombies of each area; menus, HUD and icons.
  Without code, as new looks or furniture: `Roof_Wall` for the Roof (it wears the Gym look, so purple walls), `SafeArea_*` and `Lab_*` for Safe Zone and Subject Zero (they wear Office), server racks and garage pillars (painted as walls now).
- **Decide about AI art** (Gal): the Dead Descent pictures were drawn by code that Claude wrote, and the design decision below says no AI art. Check what the course allows and asks to declare.
- **Play floors 6-25 by hand.** Density is flat inside the garage (~40). The budget reaches its cap (80) at floor 25, and
  there is no safe floor in the tower, so 3 HP must last 25 floors.
- VNB-Leo credit (CC BY 4.0, "Low Poly Gym Set", https://vnbp.itch.io/low-poly-gym-set): its models and pictures are gone from the project, but the new gym pictures may be drawn after them. Ask the teammate who drew them; if so, keep the credit.
0. **The whole tower is too easy, late floors too** (Gal played it 2026-12-26; the head start is the first answer, play again before adding more). Earlier (measured 2026-12-24): an autopilot that never dodges cleared floors 1-6 in both runs and died on 7. Gal agrees.
   **Play the deep floors by hand.** Density now climbs all the way (5 on floor 1 to ~18 on floor 10, 60 seeds per floor),
   checked only on autopilot. If it is too hard, lower `spawnRoomsPerFloor` or `zoneDensityPerFloor` in the tower. The
   knapsack still does not know the per-zone cap or the free points, so it picks a few patterns it cannot place.
   **Weaker, abstract weapons** (Gal, idea, shape not decided; ask before starting): things the player finds around the office
   (office supplies, a printer that spits pages) as weak weapons, maybe only pushing zombies without killing them. Real guns stay
   the rare, really strong finds. Needs: a push effect next to killing in `WeaponDefinition`, and new objects that hold them (`ObjectSpawn`).
   **Safe zone with a choice of 1 of 3 strong upgrades** (Gal, the goal). Ready: pool, draw, laying out, taking, the Safe Zone floor. Still to do: put it in the
   tower between the areas (Gal wanted the areas first, they are done), a real look for the place, more upgrades in the pool (6 now; 5 safe floors would use 5), balancing.
1. **Vent rooms hide the showy patterns.** Vents sit between walls (`Utility Closet`), so Spiral, Pinwheel,
   Double spiral and Bloom mostly die on the closet walls. Make a room with an open vent.
2. **Off-grid objects** (Gal): place desks and similar objects freely, not only on grid cells; maybe choose per floor
   between random and fully hand-made. Gal is still thinking about the shape of this; ask before starting.
   Also for Gal: a demo video and the story.
   **Special floors, next** (Gal: "continue later"): the real roof (look, introduction to the world), the real boss, then all of them in the tower.
   Ideas for parts: things that move, a boss that walks, music and camera per floor, several rooms with doors that open.
3. Tower Builder follow-ups: resize a hand-made floor; preview a template from its own inspector.
4. The debug overlay colors are still hard-coded in `FloorDebugOverlay` (debug only).
5. **Assignment 8 - Storytelling** (whole team, due Sunday 2026-12-20, 12:00): the story document is drafted. Still to do:
   pick the game's name (working title: Zombie Tower Descent), put story elements in the prototype, record a
   prototype video and add its link to the document, submit.

Later (from the design doc):
- Room stamps follow-ups: rules between rooms (e.g. no two closets side by side), stamps that may hold a wall
  spawn (a door opening into a room), alignment of rooms into rows.
- Floor themes: offices (dense walls), cafeteria (fans, bursts), server room (fast streams, narrow aisles),
  gym (spirals, open), parking garage (crossfire). Looks are done (see Floor looks); still to do: pattern
  weights per theme and real art for each look.
- Safe-floor survivors offering a choice of upgrades (e.g. slower time when still, more ammo, more HP).
- Permanent meta-progression from rescued survivors / intel between runs.
- Boss floor: the super zombie with shifting bullet-hell patterns.
- Story beats (helicopter drop, extraction), balancing, polish for the presentation.

## Design decisions (and why)

- **Strongest time effector wins** (no stacking): time must have a defined maximum, never grow without bound.
- **No graze / focus meter**: the slow-when-still mechanic already covers it; upgrades can make time
  slower/stop more instead.
- **Desks**: shoved a little by each zombie hit, break after `deskHp` hits, debris is visual only.
  Glass blocks the player but not zombies. Walls block both and destroy zombies.
- **Zombies outside the vision cone start fully hidden, and upgrades reveal them** (Gal): first dimly, in the end all of them. So seeing is something the player earns in a run.
  Walls block the cone, and what is outside is too blurred to make out furniture (Gal). The circle stays, so a zombie that touches the player was always visible first.
- **Health**: 3 HP per run; safe floors restore HP; death restarts from the roof.
- **Ammo belongs to the weapon** (Gal): no refill between floors; what is left goes down with you. Empty = thrown away.
  The thrown weapon is only an effect, it hits nobody. A new run starts with `PlayerSettings.startingWeapon`.
- **Picking up is a key press (E)** (Gal), never automatic. With a weapon in hand they swap: the old one stays in that place
  with its ammo.
- **A weapon is one more thing an object can spawn** (Gal), set on the object (`ObjectSpawn`, group "Weapons"), not on the weapon.
  Now: 1-2 per floor on desks, 1 on the open floor. It rides and flies off a desk like other small items, but is heavier.
  `ObjectPlacer` rolls groups with weapons last, so they lie where the player can get to; 3 cells or more from the entrance, the
  stairwell and each other. Loose things need floor or a desk under them: for a door, wall or glass use Beside It.
- **Bullets fly on real time, the cost is the time push**: strongest effector still wins, so shooting while running is free.
- **The camera always shows the same amount of world** (Gal): it follows the player and shows part of the floor, so big floors do not look tiny.
  `CameraRig` on the Main Camera: `Follow Size` 8 = 16 cells high; mode `FixedFit` still shows a whole floor. Bullets and zombies are removed outside the
  **floor**, not outside the camera (`BulletPool`), so the horde goes on where nobody looks.
- **Art**: the Dead Descent pictures (`Assets/Art`). The look of everything lives in prefabs
  (`Assets/Prefabs/`): swap sprites / add textures there. `PrefabDefaults` only seeds prefabs the editor creates.
- **Music belongs to the floor template too**, for the same reason; a special floor may have its own. Floors that share a track keep it playing across the stairs.
- **All sounds are 2D**: `SoundPlayer` works out side and distance from the player, so the listener sits on the Sound prefab and the camera needs none.
- **The look belongs to the floor template, not to the tower** (Gal): the tower only holds what is about the tower. The old "Look" row per section is gone.
- **Look order for a floor**: template `environment` > the view's
  `defaultPrefabs`, slot by slot (a look may leave slots empty). Special floors: their own look first, then the same order, then the template of the section they are in.
  Layout rules (`FloorSettings`) and look (`EnvironmentPrefabs`) stay separate, so one template can wear many looks.
- **Everything in the game is a prefab**: no object is assembled from code at runtime (no `new GameObject` +
  `AddComponent` + sprite setup). Code only `Instantiate`s prefabs and positions/scales/tints them. Empty grouping
  parents (`Layout`, `Decals`, ...) are the only code-made objects; `BulletPool` keeps a last-resort fallback.
- **Art is found, never made by AI** (Gal): use free packs from itch.io, Kenney and the like, after Gal
  approves the download. `ModelPictureMaker` may turn an existing 3D model into a top-down picture.
- **Extra spawn rooms come after the template's own rooms**, at most `TowerRules.maxExtraSpawnRooms`, so a deep floor still looks like its area.
- **Room stamps, not Wave Function Collapse**: WFC at cell level gives "similar-looking" noise, cannot
  promise rectangular desk blocks or a free path, and can hit contradictions. Hand-painted stamps give the
  same "pieces that fit" idea at room level with full control. A stamp reuses `FloorLayout` (its entrance,
  exit, zone and wall-spawn fields are ignored). No random obstacles at all: the designer controls every piece.
  Placed rooms are recorded (`PlacedRoom`: stamp, origin, flips) on `FloorGrid.Rooms` and `FloorLayout.rooms`
  only for labels and Remove; the cells are written into the grid/layout as usual. Rooms keep a 1-cell corridor between each other; their solid
  cells never touch the entrance/exit columns or the space in front of spawns; the BFS retry loop still applies.
- **Room weight belongs to the floor template, not the stamp** (Gal): the stamp is what a room looks like,
  the template decides how often it appears. Migrated from `RoomStamp.weight` / `FloorSettings.rooms` by script.
- **A pattern is one asset** (Gal): movement and director numbers sit together in `PatternDefinition`;
  a tower's `rules.patterns` is only the list of patterns in that tower, with a table that edits the assets' numbers
  (so a pattern's cost is the same in every tower).
  Templates and hand-made floors point to the asset, so renaming is safe (`SpawnSpec.oldPatternName` still reads floors
  saved by name). No `[Header]` on the numbers: it would be drawn inside the table rows.
- **No code hook for special patterns**: layers + "Partner Spawn" cover Crossfire. A ring fired from a wall keeps only
  the half facing the room (Burst from a door is 4-5 zombies, was 6).
- **Rows never appear out of the wall** (Gal): all zombies of a row leave the spawn point together, spread into a
  straight line and keep walking (not single file, no stop). They overlap on purpose until the line is open, so
  `ZombieSeparation` skips them (`Bullet.IsEntering`). A door inside a small room: the row opens further in, where
  walls and desks stop the fewest zombies.
- **A spawn's Pattern list shows only what its floor type allows** (Gal): `FloorSettings.allowedPatterns` (empty =
  all) limits both random floors and the list in Special Floors. It is a plain list you drag pattern assets into, not
  ticks for every pattern (Gal). A pattern picked before it was disallowed keeps playing on the hand-made floor, with a warning.
- **Difficulty and patterns belong to the tower, not to the game** (Gal): one tower can be hard from floor 1 and another
  easy. `RunSettings` keeps only what every tower shares (path validation, transition times, safe floors of a tower without
  sections). Density is set per tower + per section, not per floor; a single different floor is a special floor.
- **Deeper floors get more rooms with doors** (Gal): on top of the template's `spawnRoomsMin`, set per tower. Without more
  places to come out of, a higher budget and density cap change nothing.
- **What appears on an object is set on that object's prefab** (Gal), tile by tile kind, never in a central list. Looks
  inherit it through prefab variants. `Tile Alt` has the kind "Tile", so
  both tiles share the groups set on `Tile` and count together.
- **Items, not abstract power-ups** (Gal): real things found on the floor, with a reason in the story. Slowing time comes from the
  lab's serum the cop injects, never from a magic pickup.
- **What a bullet does belongs to the weapon** (Gal): no item gives pierce, damage or spread. Want pierce? Make a weapon that has it.
- **Lasting or temporary is set per item**, not one rule for the game (Gal). Real seconds, so slowing time does not make an item last longer.
- **Everything about an item is built from blocks in the Editor** (Gal: "I can really create everything"). A new idea should be a new event,
  count, condition or effect that every item can use, never code for one item.
- **What items cause waits for the next frame**, so items that trigger each other can't loop forever inside one frame.
- **A special floor is its own asset, mixed from parts** (Gal wants many kinds: safe zone, boss, first floor). A new kind of moment is a new `FloorPart` that every
  floor can use, never code for one floor. "Safe floor" is no longer a flag on a template: it is a special floor without zombies and with Heal, Survivors, Upgrades.
- **The map is data, the things on it are a prefab** (Gal asked to weigh "every floor is a scene"): the safe-path check, zombies and desks need the grid, and a scene per floor would copy
  all managers and merge badly. So the map is painted in the Special Floors window, and what stands freely is one prefab per floor (`SpecialFloor.objects`), edited in the Scene view on top of the real floor.
- **People are safe**: zombies ignore them and they block nothing. They speak on real time, so the player can stand still and read.
- **The Tower Builder only chooses, Special Floors edits** (Gal): a floor is random or one of the special floors; locked floors are gone, a hand-made
  special floor does the same and can be used on several floors and towers.
- **Only zombies are dangerous** (Gal): the world never hurts the player (no moving cars, no traps); walls and furniture may only be in the way.
- **The garage is about parked cars** (Gal): long rows side by side, no road pieces. A special floor texture may come later.
- **Few items on the floor, strong upgrades on safe floors** (Gal): what lies around is a rare small help; what builds a run is the choice of 1 of 3.
  Any item can be in the pool; one the player can't take again is not offered.
- **One pocket item**, swapped like a weapon. An item that would change nothing (healing at full HP) stays on the floor.
- **"Beside it" belongs to the object** (Gal): the desk says "a chair may stand beside me", the tile does not say "near a
  desk". A spawn group has a place: On It or Beside It (`BesideRule`: distance, facing). A scatter percent on the first and on
  the last floor, blended in between, sends things anywhere instead: tidy at the top, as if the horde already passed at the
  bottom. An earlier version had the rule on the tile; removed so there is one way to do it.
- **Blocking items never stand on the safe path** (nor next to doors, zombie entrances or desks), so the path check done
  before they are placed stays true. Small items never block anything.
- **Blood is dark**, because bright red marks an active spawn point.
- **The director is plain C#**, not a scene object, so it can be tested and reused (`KnapsackDirector`).
- **Tower**: special floors belong to the **floor number**, not the section (changing counts keeps them in place;
  those past the end are kept and shown as "past the end"). Random floors re-roll every run. A hand-made floor
  is fixed entirely (layout + patterns, no director); a missing safe path is only a warning (boss arenas).
  With a tower, safe floors are special floors in it; `RunSettings.safeFloorEvery` + `safeFloor` are only for a
  tower without sections (the endless demo). The game always needs a tower: it holds the patterns.
- **`LevelGenerator.fallbackFloorSettings` is kept** (renamed from `floorSettings`, under a "Fallback" header) as a
  safety net: a tower without sections, and sections with an empty template. With a full tower it is unused.
- **Play from here** restarts on that floor after death/win for the whole Play session (testing a boss room).

## Working together (parallel work)

**At the end of every work session, update this file** (humans and AI agents alike), in the same commit or PR
as the work:
1. **Where we are**: add what now works, remove what changed, update the date and names.
2. **Next steps**: tick off / remove finished items, add new ones you discovered, keep claims current.
3. **Design decisions**: record any decision and the reason, so nobody re-argues it.
4. **Architecture**: add new systems / changed responsibilities in one line each.
Keep it short and factual; it is read at the start of every session.

To work in parallel without stepping on each other:
- **Pull `main` before starting**; branch from it as `feat/<short-name>` (one feature per branch).
- **Claim** the backlog item (name + branch) in this file first, in a tiny commit to `main` or in your PR.
- **Small, focused merges** back to `main` with `--no-ff`; merge `main` into your branch often.
- **Avoid editing the same scene/prefab in parallel**: Unity YAML merges badly. Prefer changing code and
  `Settings/` assets; if the scene must change, change it through `GameSceneBuilder` or tell the team.
- **Never commit a broken build**: compile (`unity recompile`) and press Play in `Game.unity` before merging.
- **Each new system comes with its line in Architecture** and, if it has tunables, a settings asset.

## Code standards

Keep the code as organized as it is now. Before adding something, find where it belongs; if nothing fits,
create a new small component rather than growing an existing one.

Structure:
- **One job per component.** If a class does two things ("generates AND draws"), split it.
  Orchestrators (e.g. `RunManager`) only coordinate; they don't do the work themselves.
- **Abstractions at extension points.** When a second variant of something appears, introduce a base
  class / interface and subclass (e.g. `TimeEffector` -> `PlayerSpeedEffector`, `TimePulseEffector`).
  Systems depend on the abstraction, not on concrete classes.
- **Measure vs. act are separate.** Sensors report values (e.g. `ISpeedSource`, effectors); a manager
  decides what to do with them (e.g. `TimeManager`).
- **Events over reaching into others.** Publish `event Action<...>` (e.g. `LevelGenerator.Generated`,
  `RunManager.FloorStarted`); listeners subscribe in `OnEnable` and unsubscribe in `OnDisable`.
- **Algorithms are plain C#** with no scene side effects (generator, director, validator), so they can be
  previewed in the Editor and tested.
- **Data in ScriptableObjects, not in code.** No magic numbers in gameplay code: tunables go in a
  `Settings` asset (or a `[SerializeField]` with `[Tooltip]` for component-local tuning).
- **Visuals are prefabs**, never built in code (see Design decisions). A new kind of object = a new prefab
  + a slot in a settings asset (e.g. `EnvironmentPrefabs`).
- **References are wired in the scene/prefab** (`[SerializeField] private` fields), not found at runtime
  (`Find`, `FindObjectOfType` only as a last-resort fallback). Keep statics to the documented few.

Style:
- Code comments in English only. Every public class gets a `/// <summary>` saying its one job.
- **Names say what the thing is, in the game's words**, even if longer: `fallbackFloorSettings`, `ammoPerFloor`,
  `shotPierce`, `safeFloorEvery`, `FloorNumber`, `SafePath`. No vague `count`, `radius`, `gap`, `cfg`, `Big` when it
  could mean several things. Renaming a serialized field: add `[FormerlySerializedAs("oldName")]` so scenes,
  prefabs and assets keep their values (also update `FindProperty("...")` strings in editor code).
- `PascalCase` types/methods/properties, `camelCase` fields and locals; private fields with
  `[SerializeField]` instead of public fields; expose read-only properties.
- One class per file, file name = class name, in the feature folder (see Folders).
- Scaled vs unscaled time is a deliberate choice: world things use `Time.deltaTime`, player/UI/time logic
  uses `Time.unscaledDeltaTime`.
- No per-frame allocations in `Update` (no LINQ, no `new List` per frame); pool anything spawned often.
- Reset statics with `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` (domain reload may be off).
- Commit messages: a short title line, then what changed and why.

## How to run

1. Open `Assets/Scenes/Game.unity` (or menu **SuperBulltHell > Open Game Scene**) and press Play.
2. Controls: **WASD** move, **mouse** aim, **click** shoot.
   **E** pick up a weapon or item, **Q** use the pocket item. Dev keys: **G** next weapon, **R** regenerate the floor, **Tab** debug view, **V** zombies outside the vision cone seen dimly / hidden, **P** autopilot (walks the BFS path, does not dodge).
3. Edit-mode preview: select `Level > Floor Preview (edit mode)`; its component menu has next/previous seed
   and next/previous floor. The Scene view shows the generated floor, picks and path without playing.
4. To rebuild: **SuperBulltHell > Build Game Scene** (scene) and **SuperBulltHell > Rebuild Prefabs**
   (Player, Zombie, PlayerShot from the settings; **do not run Rebuild Prefabs now**: `PrefabDefaults` still holds the old shapes, so it would undo their new art). Settings assets are created only if missing.
   **SuperBulltHell > Create Missing Environment Prefabs** recreates only deleted environment prefabs.
5. Design the tower: **SuperBulltHell > Tower Builder** (or double-click `Tower.asset`). "Use in scene" assigns
   it to the open scene's LevelGenerator; "Play from here" starts Play on the selected floor.

## Workflow notes

- Git: one branch per feature (`feat/<name>`), merged with `--no-ff`. History so far:
  `feat/floor-grid`, `horde-patterns`, `knapsack-director`, `path-validator`, `obstacles`, `shooting`,
  `run-loop`, `hud-debug` -> `demo`; then `feat/modular-architecture`, `feat/time-effectors` -> `main`;
  `feat/tower-builder` (+ `feat/remove-prototype`), `feat/env-prefabs`, `feat/naming-pass`,
  `feat/floor-themes`, `feat/room-stamps`, `feat/room-weights-per-floor`, `feat/pattern-definitions`, `feat/weapons` + `feat/object-spawns` -> `main`;
  `feat/items` + `claude/tower-areas-7b1973`, merged into `feat/items`; then `feat/special-floor-picker`, `feat/floor-editing` -> `main` (2026-12-24). `feat/dead-descent-art` -> `main` (2027-01-02).
  (`demo/...` branch names clash with the `demo` branch, hence `feat/`.)
- The Unity Editor pauses Play mode when it is not the focused app, and simulated mouse clicks do not reach
  the Input System; use the autopilot (P) for unattended play tests.
- The Game scene's `Systems > TimeManager` has Slow Time Scale 0.2 (code default 0.1).

## Project

- Unity Editor: `6000.3.10f1` (Unity 6.3)
- Render pipeline: URP 2D (`Assets/Settings/UniversalRP.asset`, `Assets/Settings/Renderer2D.asset`)
- Input: new Input System only (`activeInputHandler: 1`); actions live in `Assets/InputSystem_Actions.inputactions`. Do not use legacy `UnityEngine.Input`.
- Main scene: `Assets/Scenes/Game.unity` (built by menu SuperBulltHell > Build Game Scene).
- Key packages: 2D Animation, Aseprite importer, PSD importer, Tilemap (+extras), Timeline, uGUI, Test Framework.

## Architecture

### Core
- **Time (core mechanic):** `TimeManager` owns `Time.timeScale`. Each frame it reads every enabled `TimeEffector` (influence 0..1) and runs time at the **strongest** one, blending between slow (no push) and full (push = 1); effects never stack. It also scales `Time.fixedDeltaTime`. Effectors only measure: `PlayerSpeedEffector` (reads the player's `ISpeedSource`), `TimePulseEffector` (fading burst, pulsed by `PlayerShooter` on each shot), `ZombieProximityEffector` and `MouseMoveEffector` (optional, turn on or off in the Player prefab). Add a new time source by subclassing `TimeEffector`.
- **Scaled vs unscaled time:** the player (`PlayerMovement`, `PlayerHitbox` invulnerability) runs on unscaled time. Everything that should slow down (bullets, emitters, enemies) must use `Time.deltaTime`. Systems treat `timeScale == 0` as paused.
- **Speed source:** `PlayerMovement` implements `ISpeedSource` (`Speed`, `NormalizedSpeed`, `IsMoving`, `SpeedChanged` event). Access via `PlayerMovement.Instance`.
- **Bullets:** always spawn through `BulletPool.Spawn(prefab, pos, velocity, angularVelocity, acceleration)`. Never `Instantiate`/`Destroy` bullets; call `bullet.Despawn()`. Hits are circle distance checks against `PlayerHitbox.Instance`, not colliders. `BulletPool.Instance.ClearAll()` clears the screen.

### Game systems (one job per component; systems talk through events)
- **Settings (ScriptableObjects, `Assets/Settings/Game/`)**: `FloorSettings`, `RunSettings`, `HordeSettings` (zombie/player body size), `PlayerSettings`, `PrefabDefaults` (was `ArtSettings`: sprites + character colors used only when creating prefabs), `EnvironmentPrefabs` (a **look**: every floor prefab; one asset per look, e.g. `Server Room.asset`). Tune here, not in code.
- **Prefabs (`Assets/Prefabs/Game/`)**: `Player` (movement, hitbox, health, collider, shooter, time effectors), `Zombie` (pooled Bullet + Zombie), `PlayerShot`, `HordeEmitter`. Menu SuperBulltHell > Rebuild Prefabs regenerates Player/Zombie/PlayerShot from settings.
- **Environment prefabs** (`Assets/Prefabs/Environment/`: Tile, Tile Alt, Wall, Glass, Entrance, Stairwell, Outside, Desk;
  `SpawnPoints/`: Door, Elevator, Window, Vent (`SpawnMarker`: drawn in the top wall, `cells` wide, rotated/stretched in code,
  pulses when active); `Decals/`: Splat, Debris, Survivor; `Debug/`: Debug Cell, Debug Dot). Listed in `EnvironmentPrefabs`.
  Menu SuperBulltHell > Create Missing Environment Prefabs (`EnvironmentPrefabBuilder`) only creates missing ones,
  never overwrites an edited prefab. `Desk` has its own collision `size`, separate from its art.
- **Floor looks**: `GeneratedFloor.Environment` (set in `FloorPipeline` from the template, replaced in
  `TowerPipeline` when a special floor has its own). `FloorView`, `SpawnMarkers`, `DecalLayer` read slots through
  `EnvironmentPrefabs.Pick(look, defaultPrefabs, slot)`. `EnvironmentThemeCreator` (editor) clones a set as variants.
- **PCG pipeline (plain C#, no scene side effects)**: `FloorGenerator` (walls, entrance/exit, zones, spawns; `RoomPlacer` stamps the template's `RoomStamp`s) -> `KnapsackDirector` (patterns under budget + per-zone density cap) -> `PathValidator` (BFS safe path), orchestrated by `FloorPipeline.Generate`.
- **Furniture**: `PlacedFurniture` (prefab, cell, turns, flip) on `FloorLayout.furniture` and `FloorGrid.Furniture`; blocked cells also go into
  `DeskCells`. Editor: `FurniturePalette`, `FurniturePicture`, `FurnitureMaker` + window.
- **LevelGenerator**: runs the pipeline (`tower`, or `fallbackFloorSettings` when the tower has no sections / a section has no template), sets `CurrentFloor`, raises `Generated`. Floor visuals subscribe to it and place prefabs from `EnvironmentPrefabs`: `FloorView`, `SpawnMarkers`, `DecalLayer`, `FloorDebugOverlay`.
- **Patterns (`Assets/Scripts/Horde/Patterns/`)**: `PatternDefinition` > `PatternLayer` > `PatternStep` (data),
  `PatternStage` (spawn, partner, zone, grid, tuning), `PatternPlayer` (plain C#: when and where each zombie comes out;
  hands out a `ZombieLaunch`, optionally with an `EntryPath` the `Bullet` walks before its normal flight).
  `HordeEmitter` feeds it game time and spawns from the pool; the Inspector preview (`PatternPreview`) uses the same player.
  Editor (`Scripts/Editor/Horde/`): `PatternDefinitionEditor`, `PatternStepDrawer` (shows only fields the shape uses),
  `HordePatternBuilder` (menu SuperBulltHell > Create Missing Horde Patterns, never overwrites).
- **Object spawns (`Assets/Scripts/Objects/`)**: `ObjectSpawn` (on prefabs: `SpawnGroup`s of `SpawnChance`s, `BesideRule`), `ObjectPlacer` (plain
  C#: rolls what, where, seeded), `ObjectSpawner` (creates them a frame after `FloorStarted`; items on items up to 3 deep),
  `LooseItem` (rides a desk, flies, slides), `LooseItemPusher` (zombies, player, `PlayerShot.Moved`), `RandomLook` (random picture /
  size per copy). `Desk.Hit` tells riders about hits; `Desk` can have its own hit points, shove and debris color.
  Editor (`Scripts/Editor/Objects/`): `ObjectSpawnEditor`, `SpawnChanceDrawer`, `ObjectSpawnSetup`, `BloodSetup`,
  `ModelPictureMaker` (3D model -> sprite, side or top view).
- **Weapons (`Assets/Scripts/Weapons/`)**: `WeaponDefinition` (data), `WeaponFirer` (plain C#: ammo, cooldown, burst; shared by the
  game and the editor preview), `WeaponView` (draws the held weapon), `ThrownWeapon`, `WeaponPickup` (on a `LooseItem`; base prefab + a
  variant per weapon). Placed by the object spawns.
  `PlayerShooter` = aim + trigger for the equipped weapon. Editor (`Scripts/Editor/Weapons/`): `WeaponBuilderWindow`,
  `WeaponDefinitionEditor`, `WeaponPreview`, `WeaponPickupPrefabs` (finds / makes the variant), `WeaponPresets`, `WeaponSetup`.
- **Player numbers**: `PlayerSettings` (values without items) -> `PlayerStats` (plus active `StatEffect`s; flat first, then percents) -> read by
  `PlayerMovement`, `PlayerHitbox`, `PlayerHealth`, `PickupCollector`; it also sets `TimeManager.StillFactor / MovingFactor`. New number:
  add to `PlayerStat` (never renumber) and `PlayerStats.BaseValue`. The cone's numbers without items stay on `VisionCone` (`VisionCone.BaseValue`), so they are tuned next to the sample world.
- **Sorting layers**: `Default` (floor, furniture, items, people, zombies) is what the vision darkness dims and blurs; `Above Darkness` (player, shots, walls, doors) stays sharp.
  The blur reads the picture of `Default` from the Camera Sorting Layer Texture (`Renderer2D.asset`). A new sprite in front needs `SortingOrders.LayerOf`; a new Light2D must list both layers.
- **Vision**: `VisionCone` (on the player) feeds `VisionCone.shader` (darkness and blur, child `Vision Darkness`) and sets `Zombie.SetVisibility`
  (`SightReach` = how far a wall lets the eye see in 720 directions, for both)
  with the same shape in C#: change both together. Editor: `VisionConeSetup`, `VisionConeEditor` + `VisionWorld` (a sample world in the Inspector, without Play:
  a generated floor of the tower with its horde walking; aim, move the player, pick a floor). `PreviewHorde` walks the zombies there and in `PatternPreview`.
- **Items (`Assets/Scripts/Items/`)**: `ItemDefinition` (data), `ItemEffect` (base; subclass it and it appears in the "Add effect" menu;
  stateless, renaming needs `[MovedFrom]`), `ItemRule` (when / if / do, data) played by `ItemRuleRun`, `ItemCondition` (base, same way as
  effects), `EffectDuration`, `EffectRun` (lasting effects that end together), `ItemWords` (parts in plain words), `PlayerItems` (pocket, active items, timers; `RunManager` calls `EndFloor` / `Clear`), `ItemPickup`.
  `Upgrades/`: `UpgradePool` (data + the draw), `UpgradeOffer` (lays the choices out when `UpgradesPart` asks, `UpgradeChoice` prefab).
  `PlayerMonitor` (on the player) raises `PlayerEvent`s and counts `PlayerCount`s; add new ones there.
  UI: `ItemsView`. Editor (`Scripts/Editor/Items/`): `PartListGUI` (add menu + fields for effects and conditions), `ItemBuilderWindow`, `ItemDefinitionEditor`, `ItemPresets`, `ItemSetup`.
- **Special floors (`Assets/Scripts/SpecialFloors/`)**: `SpecialFloor` (data), `FloorPart` (base; subclass it and it appears in the "Add part" menu; no run state in it) ->
  `FloorPartRun` (its state on the floor: `Tick`, `On(PlayerEvent)`, `IsDone`, `Goal`, `End`), `SpecialFloorRunner` (scene: plays the parts, `ExitIsOpen` read by `RunManager`,
  `Say`), `FloorSpot` (a place on a floor of any size), `ShotTarget` (stops bullets; base of `Boss`). `TowerAsset.SpecialAt / SetSpecial` / `GeneratedFloor.Special`; `FloorGrid.KeepClear` =
  cells where nothing random goes; `HordeManager.Play / Stop` = patterns outside the director. UI: `SpecialFloorView`. Editor (`Scripts/Editor/SpecialFloors/`):
  `FloorObjectsStage` (opens a floor's things in Prefab Mode, draws the floor under them, never saved), `FloorObjectsOverlay` (its palette), `RoomPalette`, `SurfacePalette`, `PrefabPicture`, `PeopleSetup`,
  `SpecialFloorsWindow`, `SpecialFloorEditor`, `FloorLayoutTools` (brushes, rooms, zones, spawn patterns around the painted grid), `SpecialFloorPresets`, `SpecialFloorSetup`.
  `FloorObjects` (root of the things placed by hand: connects desks, loose items and people to the floor; `BlockedCells` go to `FloorGrid.ObjectCells` for the path check), `Npc` (lines).
- **Floor drawing**: `FloorBuilder` places a floor's prefabs, for the game (`FloorView`, `SpawnMarkers`) and for the editor. `FloorSurface` = texture of some cells, stored in `FloorLayout.surfaces` + `surfaceOfCell`, read through `FloorGrid.SurfaceAt`.
- **Pickups (`Assets/Scripts/Pickups/`)**: `Pickup` (base of `WeaponPickup`, `ItemPickup`), `PickupCollector` (E), `PickupPromptView`. Editor
  (`Scripts/Editor/Pickups/`): `PickupPrefabs` (a prefab variant per asset), `DefinitionWindow` (base of the Weapon, Item and Special Floors windows).
- **HordeManager**: instantiates/clears `HordeEmitter` prefabs for a generated floor; depth speed + linger fire-rate multipliers; the head start (`GiveHeadStart`: steps emitters and zombies before the player arrives, keeps the entrance free; not on special floors).
- **PlayerSpawner**: teleports the player to the entrance, frames the camera. **PlayerHealth**: HP over `PlayerHitbox`, raises `Died`.
- **RunManager**: only the loop (floor number, seeds, descend/death transitions). Calls LevelGenerator -> HordeManager -> PlayerSpawner; raises `FloorStarted`, `Descending`, `Downed`. UI (`HudView`, `BannerView`, `DebugPanelView`) and `SpecialFloorRunner` listen.
- **Tower (`Assets/Scripts/Tower/`)**: `TowerAsset` (sections + `SpecialFloorSlot` by number), `FloorLayout` (a whole
  floor as data; `FromGenerated` bakes a pipeline result, `ToGrid` rebuilds it), `TowerPipeline.Generate`
  (hand-made special floor -> `FloorPipeline.FromLayout`; section template -> `FloorPipeline.Generate`; tower without sections -> fallback).
  `LevelGenerator.tower` selects it. `RunManager.Won` after the last floor; `DevStartFloor` carries the
  window's start floor into Play. `SpawnPoint.Create` derives mouth/inward from a `WallSide` (top/bottom/left/right/inside).
- **Tower rules UI**: `TowerRulesGUI` (fields + pattern table) and `TowerDensityGraph` (generates 10 seeds per floor, a little per
  repaint) are shared by `TowerAssetEditor` and `TowerBuilderWindow`. `GeneratedFloor.Rules` carries the rules to `HordeManager`.
- **Tower editor (`Assets/Scripts/Editor/Tower/`)**: `TowerBuilderWindow` (Structure side panel, floor list, choice of special floor, play),
  `FloorLayoutPainter` (draws + paints a layout, brushes), `TowerAssetEditor` (Open button, double-click),
  `FloorSettingsEditor` (template fields + allowed patterns), `RoomStampEditor` (size + paint grid; painter `StampMode`).
  `FloorLayout.AddRoom/RemoveRoom` back the Room brush (a hand-placed AgainstWall room adds its wall
  spawns only when it touches the top/bottom wall). `PlacedRoom.TryWallSpawn` maps a stamp wall spawn to the floor.
  `PlacedRoom.ToFloor`: flips, then `quarterTurns` (counter-clockwise), then origin; a turned room never places
  wall spawns (its wall row must face the top/bottom wall), so AgainstWall stamps are never turned by `RoomPlacer`.
- **Screen edge glow**: `ScreenEdgeGlow` (`Scripts/UI/`, on a uGUI overlay prefab under `UI` in the scene) only displays: reads `Time.timeScale` and
  `ZombieProximityEffector.Influence` (red works also while that component is off). Editor: `ScreenEdgeGlowSetup` (menu Set Up Screen Edge Glow).
- **Sound (`Assets/Scripts/Audio/`, prefab `Assets/Prefabs/Audio/Sound.prefab`)**: `GameSounds` (listens to the game's events, picks the sound), `SoundPlayer` (voices, side, distance), `SoundLoop` (heartbeat, horde, frozen air),
  `MusicPlayer` + `MusicDeck` (a track and its frozen twin in step, fades by how long the player and the mouse are still). Data: `SoundSettings` (`SoundCue`s, volumes), `MusicTrack` (`Assets/Settings/Music`). Recordings: `Assets/Audio`.
  Editor: `SoundSetup` (menu Set Up Sound, creates only what is missing). New sound: a `SoundCue` in `SoundSettings` + one line in `GameSounds`.
- **Dev tools**: `DevHotkeys` (R regenerate, Tab `DebugView`, P `PathAutopilot`), `FloorPreview` (edit-mode Scene-view preview with seed/floor context menu), `FloorDebugGizmos`.
- **Statics**: `HordeEmitter.Opened`, `Boss.Appeared/WasShot/Died` (events), `CurrentFloor.Grid` (grid for zombies, collision, shots), `DebugView.Visible`, `HordeEmitter.FireRateMultiplier/ZombieSpeedMultiplier`, `DecalLayer.Instance`, `TimeEffector.Active`.

### Folders
`Assets/ThirdParty/`: does not exist now; a new downloaded pack goes there as `<kind>/<Author> - <Pack>` with its license, listed in a `CREDITS.md`.
`Assets/Audio/`: the team's own music and effects.
`Assets/Art/`: pictures the game uses, by kind (`Characters`, `People`, `Furniture`, `Floor Textures`, `Floor Marks`, `Walls`, `Openings`, `Blood`, `Effects`, `UI`...). Animation frames are separate files `_01`, `_02`.
`Assets/Scripts/`: `Audio/`, `Core/` (time, sprite helpers), `Tower/`, `Bullets/`, `Player/`, `Floor/`, `Horde/`, `Objects/`, `SpecialFloors/`, `Pickups/`, `Items/`, `Weapons/`, `Director/`, `Game/`, `UI/`, `Settings/`, `Debug/`, `Editor/`.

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

## Unity asset rules

- Never hand-delete or hand-write `.meta` files for existing assets; moving/renaming an asset must move its `.meta` too, or GUID references break. New files get `.meta` files generated by Unity on import.
- Avoid hand-editing `.unity` / `.prefab` / `.asset` YAML unless necessary; prefer making changes through Editor commands or scripts (see `GameSceneBuilder`).
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`, and generated `*.csproj` / `*.slnx` are build output — don't edit them.
