# Status

**Last updated:** 2026-12-17 · **Version:** 0.10.0 (the slice map, designed) · **Commit:** see `git log -1`

Keep this file current: it's how a new session knows where to start.

## Where things stand
- **Done: the look test** (`Scenes/LookTest.unity`). The style is approved ("looks a lot
  better than the Godot one"). Characters are still crude cylinders and blobs; **leave them
  for now**, mechanics first.
- **Done: the gossip core in C#** (`Scripts/Gossip/`, v0.8): deterministic rules, dawn makes
  60%+ beliefs literally true, getting caught starts a rumour about Pip. 31 edit-mode tests.
- **Approved: [docs/METRICS.md](METRICS.md)**, applied to Pip: deep crouch (0.70 m collider,
  under hedge height), sneak 1.4 m/s, Space climbs or vaults 0.5–1.1 m ledges.
- **Done: the core loop in blockout** (`Scenes/Slice.unity`, built by `SliceBuilder`, v0.9):
  - the square plus Crump's manor, Juno's tea stall, Wren's shrine, Hollis's fields and a
    noticeboard; all five villagers walk their 4-block routines and chat when they meet;
  - a 10-minute day (hold T / Y to make time fly), clues → unlocked lies → whisper menu →
    doodles hopping head to head → posters → getting caught → dawn → transformations;
  - transformations: the haunted manor gets a ghost; Hollis's exaggeration ("cursed") puts
    a raincloud over it; other lies get a halo, hearts or Pip's doodle stamped on them.
  - **4 play-mode tests pass** (35 tests in all). In a day played at speed, whispering to
    Juno and Wren plus one poster gets every villager believing the haunted manor (share
    1.00), and it comes true at the first dawn.
- **Done: the slice map** from [MAP-SLICE.md](MAP-SLICE.md) (v0.10), approved by the user and
  built. It covers a 68 × 56 m hub-and-spoke village, Crump's private grounds, the back-lane ring
  with kid-sized gaps, timed meetings with sounds, three poster spots with quiet times, hiding
  spots, timed hints, the goal shown on the HUD, icon families, first-time captions and word
  labels. **41 tests pass** (33 edit-mode, 8 play-mode), including map checks against the design.
  Stills: `Captures/Slice/01_overview.png`, `11_plan.png` (top-down) and `09_from_home.png`.
- **Built, waiting for the user's verdict: the "Coloured in" style test**
  (`Assets/SoTheySay/StyleTest/StyleTest.unity`, kept apart from the game; not in Build
  Settings). One corner (bakery, hedge, manor, Pip, Juno, Crump) on a 64 s loop: a whisper,
  Juno coloured in, evening, night with the torch, dawn when the manor is coloured in and
  the ghost inks in. Rebuild with *So They Say → Style test → Build and open*; stills with
  *Render stills* into `Captures/StyleTest/` (`12_loop_preview.gif` is the whole loop).
  Keys in Play: Space pause, 1–4 jump to day / evening / night / dawn, ←/→ turn, R restart,
  **C** drawn cards / 3D figures, **V** camera behind Pip (the game's own view).
- **Decided: characters are drawn cards** (DECISIONS 2026-12-17), with front, side and back
  drawings picked by facing. The 3D figures stay in the style test (key C) only for comparison.
- **Approved: the cast** (DECISIONS 2026-12-17; canvas board "The cast: who Pip draws"). Pip
  redrawn around a pointed raincoat hood; one shape per villager. The style test now uses the
  real Pip, Juno and Crump. The drawings are Python in `Tools/CastArt/`: `make_cards.py <dir>`
  exports the cards and crayon masks, `page_art.py <dir>` the other flat art, `cast_board.py`
  the canvas board (needs Chrome and Pillow). Nana, Wren and Hollis are drawn (front only).
  Known issue for the art pass: the ruled ground lines fan out like a sunburst when the camera
  looks along them.
  Known rough edges: the hedge hides most of Pip at the day spot; the tick cards are flat
  from far side angles; the moon sits between the clouds by luck, not design.
- **Played by the user:** v0.10 "seems better" than v0.9 (the redesigned map). No detailed
  notes yet on feel, pacing or readability.

## How to play the slice
Open the project in Unity, open `Assets/SoTheySay/Scenes/Slice.unity`, press Play. Click
the game to steer the camera with the mouse (Esc lets go).

| Action | Keyboard | Controller |
|---|---|---|
| Move / run / sneak | WASD / Shift / C or Ctrl | left stick / click stick / right shoulder |
| Jump, climb, vault | Space | A |
| Interact (pick up, whisper, plant: hold) | E | X |
| Menu: choose / confirm / cancel | A, D / E / Q | d-pad / A / B |
| Make time fly | hold T | hold Y |

A first route (MAP-SLICE section 8): Pip starts in Nana's back yard. Pick up the sheet in the
laundry basket. Go round the side of the bakery and hide by the flour sacks to hear Nana and
Juno: Crump's reasons to stay appear. Whisper the haunted manor to Juno, then pin it on the
green's board while the green is empty (morning). At midday take the west back lane to the
chestnut in the tea garden to overhear Crump's wig. Let time fly to dawn.

## Honest critique (player appeal), to act on after the user plays
1. **The map reads as a grid from above.** The ring lane and the hedged boxes are rectangles,
   which is clear but artificial. In the art pass, curve the lanes, vary the hedge heights and
   add landmarks along the ring so it feels like a real village's back ways.
2. **The green's board is read by only Hollis in the evening** (the others face the well), not
   the "four readers" the design promised. The gathering's talk spreads it on, but the jackpot
   feels smaller. Possible fix: the evening crowd faces the board, or a lantern draws their eyes.
3. **Watching a clue is still just standing near Crump** with a progress ring; hiding spots now
   make it a positioning puzzle, not a minigame.
4. **The meeting sounds are synthesised placeholders**, and the captions are plain IMGUI text.
5. **The dawn sequence can't be skipped yet** (METRICS says skippable, at most 45 s).
6. **Villagers are tubes with stick arms.** Fine for blockout, but a hook-test clip
   needs at least better arms and silhouettes.
7. Two of the design's two-step plans (a hat poster at the tea gate plus Wren, or on the green
   in the evening plus Hollis) don't land in one day with the new tuning. They need a second day.

## Roadmap (agreed order: game first, art later, marketing early)
1. **Measurements**: **approved** and applied.
2. **Gossip rules in C#**: **done** (v0.8). Tune with the `BalanceReport` test.
3. **Core loop in blockout**: **built** (v0.9); **map redesigned** (v0.10). **Next: the user
   playtests v0.10 for fun**, then fix what they find, then post the transformation as a
   hook-test clip.
4. **Content formats as data:** conversations, clues, lies and their transformations,
   routines, people's rules (now in C#: `SliceVillage.cs`, `SliceBuilder.cs`). Then the
   slice's content: Crump's scheme page, more evidence spots, the doodle notebook.
5. **Slice art pass** in "Coloured in" (DECISIONS 2026-12-17): notebook shaders on the
   slice, the approved cast as drawn cards (front / side / back for every pose; about 100
   drawings), crayon belief,
   transformations coloured in at dawn, real UI. Then the **Steam page and trailer**. The user learns Blender in parallel.
6. The rest of the game: 4–5 targets, Crump as the finale.

## Next step
1. **Done (2026-12-17):** the user played v0.9 and found the board always watched, sneaking and
   the world undesigned, and the icons confusing. MAP-SLICE.md answered that; the user approved
   it ("Approve, build it"), and it's built (v0.10).
2. **Done:** the user played v0.10 ("seems better"), liked the style test enough to pick
   drawn cards, and approved the cast.
3. **Now: the slice art pass** (roadmap step 5): the remaining poses and views for the cast,
   then the notebook look on the real slice. A short hook clip of a lie coming true at dawn
   follows, for the Steam page.
4. Then the dawn skip, then roadmap step 4.

## Open questions (for the user)
See DESIGN.md section 13: how much Nana knows; the targets before Crump; eavesdropping
minigame or positioning; what happens if the rumour about Pip comes true; co-op later;
whether the name is searchable enough.
