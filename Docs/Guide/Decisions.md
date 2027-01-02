# Design decisions (and why)

Read the part you are about to change, so nobody re-argues a decision. "(Gal)" = Gal decided it. Add new decisions
under their subject, with the reason.

## Time and player

- **Strongest time effector wins** (no stacking): time must have a defined maximum, never grow without bound.
- **No graze / focus meter**: the slow-when-still mechanic already covers it; upgrades can make time slower/stop more
  instead.
- **Health**: 3 HP per run; safe floors restore HP; death restarts from the roof.
- **The player's numbers are on the Player prefab** (Gal, 2027-01-02), not in a settings asset: there is one player,
  so an asset only added one more place to look.
- **Zombies outside the vision cone start fully hidden, and upgrades reveal them** (Gal): first dimly, in the end all
  of them. So seeing is something the player earns in a run. Walls block the cone, and what is outside is too blurred
  to make out furniture (Gal). The circle stays, so a zombie that touches the player was always visible first.
- **The vision cone is a trapezoid** (Gal, 2027-01-02), to see better close to the player. Its near end is narrower
  than the circle on purpose: as wide as the circle it made a strange W shape.
- **The camera always shows the same amount of world** (Gal): it follows the player and shows part of the floor, so
  big floors do not look tiny. `CameraRig` on the Main Camera: `Follow Size` 8 = 16 cells high; mode `FixedFit` still
  shows a whole floor. Bullets and zombies are removed outside the **floor**, not outside the camera (`BulletPool`),
  so the horde goes on where nobody looks.

## Zombies, patterns and difficulty

- **Only zombies are dangerous** (Gal): the world never hurts the player (no moving cars, no traps); walls and
  furniture may only be in the way.
- **A pattern is one asset** (Gal): movement and director numbers sit together in `PatternDefinition`; a tower's
  `rules.patterns` is only the list of patterns in that tower, with a table that edits the assets' numbers (so a
  pattern's cost is the same in every tower). Templates and hand-made floors point to the asset, so renaming is safe.
  No `[Header]` on the numbers: it would be drawn inside the table rows.
- **No code hook for special patterns**: layers + "Partner Spawn" cover Crossfire. A ring fired from a wall keeps only
  the half facing the room (Burst from a door is 4-5 zombies, was 6).
- **Rows never appear out of the wall** (Gal): all zombies of a row leave the spawn point together, spread into a
  straight line and keep walking (not single file, no stop). They overlap on purpose until the line is open, so
  `ZombieSeparation` skips them (`Bullet.IsEntering`). A door inside a small room: the row opens further in, where
  walls and desks stop the fewest zombies.
- **A spawn's Pattern list shows only what its floor type allows** (Gal): `FloorSettings.allowedPatterns` (empty =
  all) limits both random floors and the list in Special Floors. It is a plain list you drag pattern assets into, not
  ticks for every pattern (Gal). A pattern picked before it was disallowed keeps playing on the hand-made floor, with
  a warning.
- **Difficulty and patterns belong to the tower, not to the game** (Gal): one tower can be hard from floor 1 and
  another easy. `RunSettings` keeps only what every tower shares (path validation, transition times). Density is set
  per tower + per section, not per floor; a single different floor is a special floor.
- **Deeper floors get more rooms with doors** (Gal): on top of the template's `spawnRoomsMin`, set per tower. Without
  more places to come out of, a higher budget and density cap change nothing.
- **The director is plain C#**, not a scene object, so it can be tested and reused (`KnapsackDirector`).

## Floors and rooms

- **Room stamps, not Wave Function Collapse**: WFC at cell level gives "similar-looking" noise, cannot promise
  rectangular desk blocks or a free path, and can hit contradictions. Hand-painted stamps give the same "pieces that
  fit" idea at room level with full control. A stamp reuses `FloorLayout` (its entrance, exit, zone and wall-spawn
  fields are ignored). No random obstacles at all: the designer controls every piece. Placed rooms are recorded
  (`PlacedRoom`: stamp, origin, flips) on `FloorGrid.Rooms` and `FloorLayout.rooms` only for labels and Remove; the
  cells are written into the grid/layout as usual. Rooms keep a 1-cell corridor between each other; their solid cells
  never touch the entrance/exit columns or the space in front of spawns; the BFS retry loop still applies.
- **Room weight belongs to the floor template, not the stamp** (Gal): the stamp is what a room looks like, the
  template decides how often it appears. Migrated from `RoomStamp.weight` / `FloorSettings.rooms` by script.
- **Extra spawn rooms come after the template's own rooms**, at most `TowerRules.maxExtraSpawnRooms`, so a deep floor
  still looks like its area.
- **Desks**: shoved a little by each zombie hit, break after `deskHp` hits, debris is visual only. Glass blocks the
  player but not zombies. Walls block both and destroy zombies.
- **What appears on an object is set on that object's prefab** (Gal), tile by tile kind, never in a central list.
  Looks inherit it through prefab variants. `Tile Alt` has the kind "Tile", so both tiles share the groups set on
  `Tile` and count together.
- **"Beside it" belongs to the object** (Gal): the desk says "a chair may stand beside me", the tile does not say
  "near a desk". A spawn group has a place: On It or Beside It (`BesideRule`: distance, facing). A scatter percent on
  the first and on the last floor, blended in between, sends things anywhere instead: tidy at the top, as if the horde
  already passed at the bottom. An earlier version had the rule on the tile; removed so there is one way to do it.
- **Blocking items never stand on the safe path** (nor next to doors, zombie entrances or desks), so the path check
  done before they are placed stays true. Small items never block anything.
- **The garage is about parked cars** (Gal): long rows side by side, no road pieces. A special floor texture may come
  later.
- **Tower**: special floors belong to the **floor number**, not the section (changing counts keeps them in place;
  those past the end are kept and shown as "past the end"). Random floors re-roll every run. A hand-made floor is
  fixed entirely (layout + patterns, no director); a missing safe path is only a warning (boss arenas). Safe floors
  are special floors too, put into the tower in the Tower Builder.
- **No endless tower and no fallback template** (Gal, 2027-01-02): a game always needs a tower, because it holds the
  floors and the patterns. A missing tower or floor template stops with one clear error instead of quietly building
  another floor.

## Special floors

- **A special floor is its own asset, mixed from parts** (Gal wants many kinds: safe zone, boss, first floor). A new
  kind of moment is a new `FloorPart` that every floor can use, never code for one floor. "Safe floor" is no longer a
  flag on a template: it is a special floor without zombies and with Heal, Survivors, Upgrades.
- **The map is data, the things on it are a prefab** (Gal asked to weigh "every floor is a scene"): the safe-path
  check, zombies and desks need the grid, and a scene per floor would copy all managers and merge badly. So the map is
  painted in the Special Floors window, and what stands freely is one prefab per floor (`SpecialFloor.objects`),
  edited in the Scene view on top of the real floor.
- **People are safe**: zombies ignore them and they block nothing. They speak on real time, so the player can stand
  still and read.

## Items and weapons

- **Items, not abstract power-ups** (Gal): real things found on the floor, with a reason in the story. Slowing time
  comes from the lab's serum the cop injects, never from a magic pickup.
- **Everything about an item is built from blocks in the Editor** (Gal: "I can really create everything"). A new idea
  should be a new event, count, condition or effect that every item can use, never code for one item.
- **Lasting or temporary is set per item**, not one rule for the game (Gal). Real seconds, so slowing time does not
  make an item last longer.
- **What items cause waits for the next frame**, so items that trigger each other can't loop forever inside one frame.
- **Few items on the floor, strong upgrades on safe floors** (Gal): what lies around is a rare small help; what builds
  a run is the choice of 1 of 3. Any item can be in the pool; one the player can't take again is not offered.
- **One pocket item**, swapped like a weapon. An item that would change nothing (healing at full HP) stays on the
  floor.
- **Picking up is a key press (E)** (Gal), never automatic. With a weapon in hand they swap: the old one stays in that
  place with its ammo.
- **Ammo belongs to the weapon** (Gal): no refill between floors; what is left goes down with you. Empty = thrown
  away. The thrown weapon is only an effect, it hits nobody. A new run starts with the starting weapon of
  `PlayerShooter`.
- **A weapon is one more thing an object can spawn** (Gal), set on the object (`ObjectSpawn`, group "Weapons"), not on
  the weapon. Now: 1-2 per floor on desks, 1 on the open floor. It rides and flies off a desk like other small items,
  but is heavier. `ObjectPlacer` rolls groups with weapons last, so they lie where the player can get to; 3 cells or
  more from the entrance, the stairwell and each other. Loose things need floor or a desk under them: for a door, wall
  or glass use Beside It.
- **What a bullet does belongs to the weapon** (Gal): no item gives pierce, damage or spread. Want pierce? Make a
  weapon that has it.
- **Bullets fly on real time, the cost is the time push**: strongest effector still wins, so shooting while running is
  free.

## Art and sound

- **Art**: the Dead Descent pictures (`Assets/Art`). The look of everything lives in prefabs (`Assets/Prefabs/`): swap
  sprites / add textures there.
- **Only the plain shapes the game uses stay** (Gal, 2027-01-02): `Square` and `Circle`. Capsule and Triangle served
  only the rebuild menus.
- **Everything in the game is a prefab**: no object is assembled from code at runtime (no `new GameObject` +
  `AddComponent` + sprite setup). Code only `Instantiate`s prefabs and positions/scales/tints them. Empty grouping
  parents (`Layout`, `Decals`, ...) are the only code-made objects; `BulletPool` keeps a last-resort fallback.
- **Art is found, never made by AI** (Gal): use free packs from itch.io, Kenney and the like, after Gal approves the
  download. `ModelPictureMaker` may turn an existing 3D model into a top-down picture.
- **Blood is dark**, because bright red marks an active spawn point.
- **The look belongs to the floor template, not to the tower** (Gal): the tower only holds what is about the tower.
  The old "Look" row per section is gone.
- **Look order for a floor**: template `environment` > the view's `defaultPrefabs`, slot by slot (a look may leave
  slots empty). Special floors: their own look first, then the same order, then the template of the section they are
  in. Layout rules (`FloorSettings`) and look (`EnvironmentPrefabs`) stay separate, so one template can wear many
  looks.
- **Music belongs to the floor template too**, for the same reason; a special floor may have its own. Floors that
  share a track keep it playing across the stairs.
- **The frozen music does not follow the player's speed** (Gal, 2027-01-02): following it directly, and slowing the
  music to half speed, were tried and dropped. The tries are on the branch `claude/music-player-speed-98937b`.
- **All sounds are 2D**: `SoundPlayer` works out side and distance from the player, so the listener sits on the Sound
  prefab and the camera needs none.

## Editor tools

- **The Tower Builder only chooses, Special Floors edits** (Gal): a floor is random or one of the special floors;
  locked floors are gone, a hand-made special floor does the same and can be used on several floors and towers.
- **Play from here** restarts on that floor after death/win for the whole Play session (testing a boss room).
- **Looks, sound and feel are tuned by a person in the Inspector** (Gal, 2027-01-02; the rule is in `AGENTS.md`): a
  person sees and hears things an agent can't check yet.
- **No setup or rebuild menus** (Gal, 2027-01-02): they built the first scene, prefabs and assets. Those exist now and
  are edited directly; a lost one is restored from Git.

## The guide

- **The guide is split** (Gal, 2027-01-02): `AGENTS.md` is loaded in every session, so it holds only what every
  session needs; the rest is read when needed.
