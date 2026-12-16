# Status

**Last updated:** 2026-12-16 · **Version:** 0.7.0 (look test) · **Commit:** see `git log -1`

Keep this file current: it's how a new session knows where to start.

## Where things stand
- **Done: the look test.** One corner of the village square, built from generated blockout
  shapes, with the lighting and colours that define the look:
  - Nana's bakery, two cottages, three houses behind;
  - the well, hedges along the lane, a fence and garden, trees, lamps, props, hills.

  Pip is playable (walk, run, sneak, jump, follow camera, bouncy procedural animation,
  five drawn faces). Crump stands by the well, turns to watch Pip and changes expression.
- **The user's verdict:** "looks a lot better than the Godot one". The style is approved.
  Characters are still crude cylinders and blobs; **leave them for now** and focus on the
  core game mechanics.
- **Not verified:** Play mode was never run by Claude (batch mode can't). Controls, the
  camera and Crump's reactions are untested until the user plays it.
- **No gameplay systems yet.** The gossip simulation exists only in the Godot repo.

## Roadmap (agreed order: game first, art later)
Content is the hardest thing to change later, then mechanics; most of the art is easy to
swap. So: prove the game is fun in blockout, then write content, then art.

1. **Lock the measurements** (next). A short `docs/METRICS.md`:
   - sizes: Pip vs villagers, door and window heights, hedges, carts;
   - camera distance and height;
   - sight and hearing ranges.

   Level layout, hiding and eavesdropping all depend on these; changing them later is
   costly.
2. **Port the gossip rules to C#** from `~/Documents/SoTheySay-history/scripts/sim/`
   (`BeliefRules`, `TwistRules`, `Reasons`, `Routine`, `VillageSim`, `Balance`, `Content`,
   model classes). Port the tests too (`tests/`, 92 GDScript tests including the strategy
   and balance tests), as Unity edit-mode tests. Pure C#, no scene code.
3. **Core loop in blockout with 3 villagers:**
   - talk, eavesdrop on two villagers, find a clue, unlock a lie;
   - whisper it, watch it spread through the ported rules;
   - dawn: it comes true and the world visibly changes.

   **Then playtest: is it fun?**
4. **Content formats as data:** dialogue, conversations, clues, rumours, routines. Design
   these before writing much content.
5. **The slice's content:** 5 villagers (Nana, Crump, Juno, Hollis, Wren) and the Crump
   objective, plus evidence, getting caught and the notebook.
6. **Art, in parallel and without pressure:**
   - the user learns Blender;
   - early on, take **one** Pip model all the way through (model → rig on the Universal
     Animation Library skeleton → animations → face) to prove the pipeline;
   - then the final characters and world.

The one reason to bring art forward is a Steam page (screenshots for wishlists), and that
can wait until the core loop works.

## Next step
Write `docs/METRICS.md` with the measurements above, using the current scene's numbers
as a starting point:
- Pip is about 1.2 m tall to the tip of the hood (1.08 m collider); Crump about 2.2 m with his hat;
- doors are about 2 m; hedges 0.85–0.95 m;
- the camera sits 4.2 m behind Pip, with its focus 0.85 m above him;
- Godot's sight cone was 130°, 7 m (4 m when sneaking); hearing was 2.4 m (0.9 m sneaking).

Agree the numbers with the user, then start the C# port.

## Open questions (for the user)
1. How long is a full game: one village with 3–4 targets, or several villages?
2. Does Nana know what Pip is up to?
3. Keyboard and mouse first, or controller support from the start?
4. Should eavesdropping have a small minigame, or just positioning?
