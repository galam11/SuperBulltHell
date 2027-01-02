# Dead Descent: art handoff

For the team, and for any Claude working in the Unity project. Written 31 December 2026.

**Status:** the art is drawn and was checked in mock scenes outside Unity. **Nothing here has been tested in Unity.** The person and Claude who made it never had the Unity project open, so check every statement about the project against the project itself.

**The game's name is Dead Descent.** SuperBulltHell, SuperBulletHell and Zombie Tower Descent are old working names. They still appear in the two Word files, `Asset List.docx` and `Texture List.docx`. Codes such as E3 or C4 below refer to the Asset List.

## What is in this folder

| Path | What it is | Goes into Unity? |
|---|---|---|
| `Assets/Art/` | 716 finished PNG images | Yes |
| `HANDOFF.md` | This file | No |
| `art_manifest.csv` | Every image with its pixel size and its size in the game | No |
| `Previews/` | Mock rooms and animation pages (open the `.html` files in a browser) | No |

There are no scripts, prefabs, scenes, animation clips, `.meta` files, sounds or fonts here.

## Instructions for Claude

1. Read this whole file, then look at the Unity project before changing anything: its `Assets/Art` folder, prefabs, sprite import settings, cell size in world units, and how time is slowed.
2. Make sure the project is committed or backed up first. This import replaces existing images.
3. Do the small test below and show the result to your teammate before importing everything.
4. Keep the existing `.meta` files. Never delete or recreate a folder to import art, because prefabs lose their sprites.
5. Take in-game sizes from `art_manifest.csv`. Do not guess them from pixel sizes.
6. Do not decide the items under "Open decisions". Ask your teammate.
7. Do not redraw or resize the PNGs. They are generated from code kept by the teammate who sent this folder, so ask them for art changes.

## Import steps

1. Back up or commit the Unity project, then close Unity.
2. **Small test first.** Copy only these files into the same paths in the project: `Characters/Cop.png`, `Characters/Zombie.png`, `Floor Textures/Office_Tile_A.png`, `Floor Textures/Office_Tile_B.png`, `Walls/Office_Wall.png`. Set them up, press Play, and check size, sharpness and direction.
3. When that looks right, copy the rest of `Assets/Art` over the project's `Assets/Art`. Merge the folders and replace files with the same name.
4. Apply the import settings below.

### Import settings

- Texture Type **Sprite (2D and UI)**, Filter Mode **Point (no filter)**, Compression **None**.
- **Max Size 4096** for `Title_Background`, `GameOver_Background`, `Victory_Background`, `Upgrade_Background` and `Text_ChooseUpgrade`. Unity's default of 2048 would shrink them.
- **Pixels Per Unit, existing files:** the Texture List says to change it from 100 to 200 for the vehicles and for `Shotgun`, `Rifle` and `SniperRifle`, because those images are now twice as large.
- **Sizes, new files:** make each sprite the size in the manifest. If one cell is one world unit, the `pixels_per_cell` column is the Pixels Per Unit to use at scale 1. If the project uses another cell size, adjust for it.
- **Tint:** set the SpriteRenderer colour to white when a sprite replaces a coloured placeholder shape. The exceptions are listed under "Images the game colours".
- `Weight_B` changed shape from 71x256 to 256x256. It should be a disc 0.4 cells across.

## Conventions

- View is straight from above. One cell is one floor square.
- **Characters, people and weapons face right.** Vehicles, the helicopter and `Player_Shot` point up.
- Doors, elevators, windows and vents are symmetric, so they work on any wall.
- Frames are separate files numbered `_01`, `_02` and so on.
- Bright red is reserved for the tint on an active opening. Do not use it for anything else.
- Only zombies hurt the player. Fans, cables, lamps and wrecks are scenery.

### Project facts from the Word files (30 December 2026, check them)

- The game does not play animations or sounds yet. Someone has to build that.
- The cop does not turn towards the aim direction, and the zombie is set up as facing up. This art faces right.
- Server racks, garage pillars and the roof wall are shown with the wall image. Each needs its own sprite.
- `P90` is the SMG and `Rifle` is the Burst Rifle.

## Characters

| Who | Files | Animations |
|---|---|---|
| Cop, empty hands | `Cop` | Idle 4, Walk 8, Hit 2 |
| Cop with Pistol or Revolver | `Cop_Pistol_...` | Idle 4, Walk 8, Hit 2 |
| Cop with SMG, Shotgun, Burst Rifle or Sniper Rifle | `Cop_LongGun_...` | Idle 4, Walk 8, Hit 2 |
| Cop falling, any pose | `Cop_Fall` | 6 |
| Normal zombies | `Zombie`, `Zombie_2`, `Zombie_3`, `Zombie_4` | Walk 8, Death 6 |
| Zone zombies | `Zombie_<Zone>_1` and `_2`, for Office, Cafeteria, Gym, ServerRoom, Garage | Walk 8, Death 6 |
| Zombie researchers | `Zombie_Researcher_1`, `_2` | Walk 8, Death 6 |
| Boss, Subject Zero | `Boss_Stage1`, `Boss_Stage2`, `Boss_Stage3` | Idle 6, Control 6, Hit 2 per stage; one Death 10 |
| Living researchers | `People/Researcher_1`, `_2` | Walk 8 |
| 10 other people | `People/` | None, still images only |

**Speeds (frames per second):** walk 12, cop idle 4, hit, fall and death 12, boss idle and control 8. Walk, idle and control loop. Everything else plays once.

- **Zombies:** all have the same image size, body size and frame counts. Reuse the existing zombie prefab and collider and swap only the sprites, so the difficulty does not change. Start each walk on a random frame. About half zone zombies and half normal ones per floor is a suggestion.
- **Zombie death:** turn off collision on frame 1. After frame 6, leave the matching stain in the same place and at the same angle. The last frame matches its stain exactly:

| Stain | Left by |
|---|---|
| `Zombie_Splat` | `Zombie`, `Zombie_Cafeteria_1`, `Zombie_ServerRoom_1` |
| `Zombie_Splat_2` | `Zombie_2`, `Zombie_Cafeteria_2`, `Zombie_ServerRoom_2`, `Zombie_Researcher_1` |
| `Zombie_Splat_3` | `Zombie_3`, `Zombie_Office_1`, `Zombie_Gym_1`, `Zombie_Garage_1`, `Zombie_Researcher_2` |
| `Zombie_Splat_4` | `Zombie_4`, `Zombie_Office_2`, `Zombie_Gym_2`, `Zombie_Garage_2` |

- **Guns in hand:** draw the gun just below the cop so the hands cover the grip. Measured from the cop's centre while facing right, the grip is 0.17 cells forward for the pistol pose, and 0.11 forward and 0.11 to the cop's right for the long-gun pose. The weapons are now drawn from above, so mark the grip and barrel tip again in Weapon Builder.
- **Cop fall:** the image is wider (512x256). Keep the same Pixels Per Unit, scale and centre pivot. Do not squeeze it. Hide the held gun, and hold the last frame until the game over screen.
- **Boss stages:** 1 from 100% health, 2 from 60%, 3 from 25%. `Boss_Death_10` is the body, so leave it visible.

### Slow time

The world almost freezes when the player stands still. Run these on **Unscaled Time** so they do not hang on screen: cop fall, item pickup and healing. If the project does not slow time with `Time.timeScale`, use its own method.

## Floors and walls

- Office, Cafeteria, Gym, ServerRoom, Garage, SafeArea and Lab have `_Tile_A` and `_Tile_B`. Alternate them like a chessboard and do not rotate them. The roof has one tile, `Roof_Tile`.
- Every zone, the roof, the safe area and the lab has a `_Wall`.
- **Whole-room floors, one image in every cell:** `Office_Parquet`, `Office_Meeting_Carpet`, `Cafeteria_Kitchen_Tile`, `Gym_Parquet`, `Gym_Grass`, `ServerRoom_Grate`.
- **Scatter tiles:** `Cafeteria_Broken`, `ServerRoom_Cables` and `Garage_Cracked`. Replace an A tile with an A and a B with a B, about one cell in seven.
- `Asphalt_Worn_A` and `_B` replace asphalt tiles of the same letter, about one cell in five.

`Floor Marks/` holds flat, see-through drawings: oil, cracks, drains, ramp, parking spaces, arrows, lane lines, crosswalk and the landing pad. Draw them above the floor and below everything else, with no collision and only one mark per cell.

## Openings

Each door, elevator, window and vent has a closed image and an `_Open` image of the same size. Swap only the sprite. Suggestion: show the open image together with the red tint when zombies start coming out.

## Furniture

- **Server racks:** three versions, each with 4 blink frames in `Furniture/Blink`. Loop at about 3 frames per second and start each rack on a random frame.
- **Office desks:** three versions, all the same size, with empty tops for the computer and papers.
- **No collision (flat):** `Server_Floor_Cables`, `Safe_Mattress`, `Sp_Mat_1`, `Sp_Mat_2`.
- **Smaller colliders than the image:** burnt cars about 1.8 x 3.25 cells, `Office_Partition` 1 x 0.38 cells.
- `Safe_Door_Blocked` is centred on the line between wall and floor. It is not a zombie opening, so never tint it red.
- `Garage_Exit_Sign` has text. Do not rotate or flip it.
- `Safe_Lamp` has no glow. Put `Item_Glow` under it at 4 x 4 cells, coloured `#FFB861`, at about 30% opacity.
- **Helicopter:** make `Helicopter_Rotor` a child, 1 cell from the body's centre towards the nose, with a centre pivot, drawn on top. Both go above the characters. To spin it:

```csharp
transform.Rotate(0, 0, -540f * Time.unscaledDeltaTime);
```

## Effects

| Effect | Frames | Size in cells | Frames per second | Notes |
|---|---|---|---|---|
| `Muzzle_Flash` | 4 | 0.6 x 0.6 | 24 | Pivot Left, at the barrel tip, turns with the gun |
| `Bullet_Impact` | 4 | 0.6 x 0.6 | 24 | Pivot Right, at the hit point; walls and furniture only |
| `Explosion` | 8 | 3 x 3 | 15 | Above characters. The documents do not ask for explosions |
| `Shockwave_Ring` | 6 | 12 x 12 | 15 | Below characters, centred on the cop. The ring already grows, so do not scale it |
| `Item_Pickup` | 6 | 1.2 x 1.2 | 12 | Stays where the item was |
| `Heal` | 8 | 1.2 x 1.2 | 12 | Follows the cop's position but not rotation |

All of them play once. The shockwave's outer edge is about 1.1, 2.6, 3.9, 4.9, 5.6 and 6 cells from the cop on frames 1 to 6.

### Images the game colours

`Debris`, `Debris_2` to `_4`, `Player_Shot`, `Reticle`, `Pickup_Highlight` and `Item_Glow` are drawn in white and grey for the game to tint. Office desk debris colours: `#A8753F` for `Office_Desk`, `#8F6242` for `Office_Desk_2`, `#C29A68` for `Office_Desk_3`. Openings are also tinted red while active.

## Screens and menus

| Piece | Setup |
|---|---|
| Logo | `Logo_DeadDescent`, 2048x904 |
| Buttons (320x96) | Sliced, border 24 on every side. Sprite Swap with `_Highlighted` and `_Pressed` |
| `Window_Panel` | Sliced, border 32 |
| `Slider_Track`, `Slider_Fill` | Sliced, borders 12 and 4. Track 32 high, fill 16 high and inset 8 |
| Checkbox | Toggle: the box as Background, `Checkbox_Checkmark` as Checkmark |
| Upgrade cards | 400x560 at 1080p, not sliced. Icon centred at 200, 152; name at 40, 281 (320x56); description at 44, 372 (312x144), measured from the top left |
| HUD icons | About 40 pixels at 1080p |
| Key and mouse pictures | About 40 pixels; `Key_WASD` about 64 |
| `App_Icon` | Project Settings > Player > Default Icon |

- Use the highlighted image for **Selected** too, so keyboard and controller players can see where they are.
- Backgrounds are 16:9. Scale them to fill. Anchor the title background to the right and the others to the centre.
- Set **Project Settings > Player > Product Name** to `Dead Descent`.

## Open decisions (ask the team, do not assume)

- **Font (U1), must have.** None chosen. It needs a licence that allows use in a game.
- **Sound and music (S1 to S5, M1), must have.** Nothing exists yet.
- **AI rule.** This art was made with AI (Claude wrote the code that draws it). The teammate who sent this approved that, but both Word files still say "no AI-made work". Update them, and check what the course allows and asks you to declare.
- **Roads and parking (F7 to F14).** The Asset List calls these ideas for later and says to coordinate with Gal before starting. Today's garage has no roads by Gal's decision. Do not place the asphalt, lane lines, crosswalk, parking spaces, arrows, oil, cracks, drains or ramp without Gal's OK.
- **Special floors (F6), the look of the roof and the look of the boss floor** are not decided. The art is a proposal.
- **Researchers (C7)** have no place in the game yet.
- **The name:** nobody has checked whether another game is already called Dead Descent.
- **Credits.** The Low Poly Gym Set (CC BY 4.0) must be credited as long as any of its images or models are still used.

## Not drawn yet

- Standing animation for the 10 people (C5)
- Story drawings (U8), marked for later
- Improvised office weapon (W5), marked "do not start" until it is approved

## First tasks

1. Do the small test and agree on size and import settings.
2. Import the rest and fix sizes using the manifest.
3. Build sprite animation for the cop and zombies: walk, hit, death and stain.
4. Connect opening swaps, server racks, garage pillar and roof wall.
5. Build the title, pause, upgrade, game over and victory screens.
6. Choose the font, and give someone the sound and music.
