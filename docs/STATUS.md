# Status

**Last updated:** 2026-12-17 · **Version:** 0.9.0 (core loop in blockout) · **Commit:** see `git log -1`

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
- **Not verified by a person:** nobody has *played* the slice yet. The tests prove the rules
  and the controls work; they can't judge feel, camera, pacing, readability or fun.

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

A first route: pick up the sheet in Nana's laundry basket (the sparkle west of the bakery),
whisper the haunted manor to Juno at the tea stall and Wren at the shrine, pin it on the
noticeboard when nobody's looking, then let time fly to dawn.

## Honest critique (player appeal), to act on after the user plays
1. **Nothing spreads in the morning.** No two villagers share a place in block 0, so the
   first doodle hop is about 2.5 minutes in. The whisper itself reacts at once, but the
   "minutes" payoff starts late. Proposal: one morning meeting (e.g. Pell visits Juno's
   stall first thing). This changes the balance tests, so it's the user's call.
2. **The dawn sequence can't be skipped yet** (METRICS says skippable, at most 45 s).
3. **Villagers are tubes with stick arms.** Fine for blockout, but a hook-test clip
   needs at least better arms and silhouettes.
4. **The HUD is an IMGUI placeholder**, with a little text ("Day 1", key glyphs).
5. **Clues are thin:** "watch Crump at the well" is just standing near him. Eavesdropping
   needs a reason to hide (the open question about a minigame vs positioning).

## Roadmap (agreed order: game first, art later, marketing early)
1. **Measurements**: **approved** and applied.
2. **Gossip rules in C#**: **done** (v0.8). Tune with the `BalanceReport` test.
3. **Core loop in blockout**: **built** (v0.9). **Next: the user playtests it for fun**, then
   fix what they find, then post the transformation as a hook-test clip.
4. **Content formats as data:** conversations, clues, lies and their transformations,
   routines, people's rules (now in C#: `SliceVillage.cs`, `SliceBuilder.cs`). Then the
   slice's content: Crump's scheme page, more evidence spots, the doodle notebook.
5. **Slice art pass:** Blender Pip and Crump on the shared skeleton, transformations, real
   UI. Then the **Steam page and trailer**. The user learns Blender in parallel.
6. The rest of the game: 4–5 targets, Crump as the finale.

## Next step
1. **The user plays the slice** (above) and says what's fun, confusing or dull.
2. Act on that, plus the critique list above (morning meeting, dawn skip).
3. Then roadmap step 4.

## Open questions (for the user)
See DESIGN.md section 13: how much Nana knows; the targets before Crump; eavesdropping
minigame or positioning; what happens if the rumour about Pip comes true; co-op later;
whether the name is searchable enough.
