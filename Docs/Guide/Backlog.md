# Backlog

The plan and the next steps. Claim an item by writing your name and branch next to it before you start, so two people
don't take the same thing. Remove what is done; what works now is in `Docs/Guide/Status.md`.

## Five-week plan (2026-12-16 to 2027-01-19)

_Agreed with Gal 2026-12-16. The end date is an assumption (no confirmed submission date), and so is the team size._

| Week | Goal | Work | Done when |
|---|---|---|---|
| 1 (Dec 16-22) | Stable base | ~~Finish and merge `feat/pattern-definitions`~~ (done); per-zone knapsack fix; tests for director, BFS and rooms; safe floor back in the tower | Same seed gives the same floor, tests pass |
| 2 (Dec 23-29) | Difficulty and PCG | ~~Density cap that grows with depth~~ (done, per tower); patterns per floor type; tool that runs hundreds of seeds and charts difficulty, variety and failures | Difficulty rises to the last floor; charts ready for the presentation |
| 3 (Dec 30-Jan 5) | Content, replayability | ~~Server Room in the tower plus one more floor type~~ (done); choice of 3 upgrades on safe floors (built, needs a safe floor in the tower); saved best floor | Full run with 3 different areas and choices |
| 4 (Jan 6-12) | Ending and feel | One boss with 2-3 phases built from existing patterns (first draft: Subject Zero); ~~sound~~ (done); screen shake and hit effects; ~~start of real art~~ (done) | Boss can be beaten; every action is heard and seen |
| 5 (Jan 13-19) | Submission, no new features | Menu, pause, real HUD; dev keys off; balancing with 5 outside players; build and presentation | Stable build a stranger understands alone |

Why this order (found by reading the code before `feat/pattern-definitions` was merged, game not run):

- **Difficulty seems to plateau around floor 6-7.** The budget keeps growing, but the density cap (5 per zone, 3
  zones) blocks it: on floor 10 about 18 of 35 budget is placed. Estimate from a simplified simulation with the 6 old
  patterns and 4-9 random spawns. **Since addressed**: the cap and the rooms with spawns now grow with depth (see Next
  steps, item 0).
- **The knapsack picks patterns that cannot be placed**: it checks total density, but `Place` caps density per zone
  and drops what does not fit without picking a replacement. It does not know the free points either. Still open.
- **The tower has no safe floor**, so 3 HP must last the whole run (25 floors now).

If time runs short: cut the extra floor type, the third boss phase and story first. Keep the director fix, charts,
safe floor, basic sound and the build. After submission: permanent meta-progression and more floor types.

## Next steps

### Agreed / likely next

- **Dead Descent art, what is left** (needs code or new assets): the cop turns with the aim (he always faces right
  now); walking, hit and death frames; open doors while zombies come out; zombies of each area; menus, HUD and icons.
  Without code, as new looks or furniture: `Roof_Wall` for the Roof (it wears the Gym look, so purple walls),
  `SafeArea_*` and `Lab_*` for Safe Zone and Subject Zero (they wear Office), server racks and garage pillars (painted
  as walls now).
- **Decide about AI art** (Gal): the Dead Descent pictures were drawn by code that Claude wrote, and
  `Docs/Guide/Decisions.md` says no AI art. Check what the course allows and asks to declare.
- **Play floors 6-25 by hand.** Density is flat inside the garage (~40). The budget reaches its cap (80) at floor 25.
- VNB-Leo credit (CC BY 4.0, "Low Poly Gym Set", https://vnbp.itch.io/low-poly-gym-set): its models and pictures are
  gone from the project, but the new gym pictures may be drawn after them. Ask the teammate who drew them; if so, keep
  the credit.
0. **The whole tower is too easy, late floors too** (Gal played it 2026-12-26; the head start is the first answer,
   play again before adding more). Earlier (measured 2026-12-24): an autopilot that never dodges cleared floors 1-6 in
   both runs and died on 7. Gal agrees.
   - **Play the deep floors by hand.** Density now climbs all the way (5 on floor 1 to ~18 on floor 10, 60 seeds per
     floor), checked only on autopilot. If it is too hard, lower `spawnRoomsPerFloor` or `zoneDensityPerFloor` in the
     tower.
   - **Weaker, abstract weapons** (Gal, idea, shape not decided; ask before starting): things the player finds around
     the office (office supplies, a printer that spits pages) as weak weapons, maybe only pushing zombies without
     killing them. Real guns stay the rare, really strong finds. Needs: a push effect next to killing in
     `WeaponDefinition`, and new objects that hold them (`ObjectSpawn`).
   - **Safe zone with a choice of 1 of 3 strong upgrades** (Gal, the goal). Ready: pool, draw, laying out, taking, the
     Safe Zone floor. Still to do: put it in the tower between the areas (Gal wanted the areas first, they are done),
     a real look for the place, more upgrades in the pool (7 now; 5 safe floors would use 5), balancing.
1. **Vent rooms hide the showy patterns.** Vents sit between walls (`Utility Closet`), so Spiral, Pinwheel, Double
   spiral and Bloom mostly die on the closet walls. Make a room with an open vent.
2. **Off-grid objects** (Gal): place desks and similar objects freely, not only on grid cells; maybe choose per floor
   between random and fully hand-made. Gal is still thinking about the shape of this; ask before starting.
   - Also for Gal: a demo video and the story.
   - **Special floors, next** (Gal: "continue later"): the real roof (look, introduction to the world), the real boss,
     then all of them in the tower. Ideas for parts: things that move, a boss that walks, music and camera per floor,
     several rooms with doors that open.
3. Tower Builder follow-ups: resize a hand-made floor; preview a template from its own inspector.
4. The debug overlay colors are still hard-coded in `FloorDebugOverlay` (debug only).
5. **Assignment 8 - Storytelling** (whole team, was due Sunday 2026-12-20, 12:00): the date has passed; check with the
   team whether it was submitted. The story document is drafted. Open when last updated: pick the game's name (working
   title: Zombie Tower Descent), put story elements in the prototype, record a prototype video and add its link to the
   document, submit.

### Later (from the design doc)

- Room stamps follow-ups: rules between rooms (e.g. no two closets side by side), stamps that may hold a wall spawn (a
  door opening into a room), alignment of rooms into rows.
- Floor themes: offices (dense walls), cafeteria (fans, bursts), server room (fast streams, narrow aisles), gym
  (spirals, open), parking garage (crossfire). Looks and art are done; still to do: pattern weights per theme.
- Safe-floor survivors offering a choice of upgrades (e.g. slower time when still, more ammo, more HP).
- Permanent meta-progression from rescued survivors / intel between runs.
- Boss floor: the super zombie with shifting bullet-hell patterns.
- Story beats (helicopter drop, extraction), balancing, polish for the presentation.
