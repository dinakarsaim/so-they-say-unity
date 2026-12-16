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

## Roadmap (agreed order: game first, art later, marketing early)
The design was reviewed for player appeal and updated to v1.4 (docs/DESIGN.md;
reasoning in docs/REVIEW-2026-12-16.md). Key points: lies come true literally at dawn;
payoffs every few seconds, minutes and dawn; predictable villagers; Pip's doodles as the
interface and the magic; our own game, not a copy.

1. **Lock the measurements** (next). A short `docs/METRICS.md`:
   - sizes: Pip vs villagers, door and window heights, hedges, carts;
   - camera distance and height;
   - sight and hearing ranges.

   Level layout, hiding and eavesdropping all depend on these.
2. **Gossip rules in C#, reworked** from `~/Documents/SoTheySay-history/scripts/sim/`
   to DESIGN.md section 6:
   - predictable (no dice deciding outcomes; twists always happen, in a known way);
   - a lie can land within one day if Pip does the work;
   - dawn makes 60%+ beliefs literally true and keeps them;
   - the rumour about Pip when caught.

   Port the strategy and balance tests as Unity edit-mode tests and add new ones (a lie can
   come true on day one; one lazy whisper can't). Pure C#, no scene code.
3. **Core loop in blockout with 3 villagers:** eavesdrop, find a clue, unlock a lie,
   whisper, see its doodle spread, dawn, one full transformation. **Playtest for fun**, and
   post the transformation as a hook-test clip.
4. **Content formats as data:** conversations, clues, lies and their transformations,
   routines, people's rules. Then the slice's content: 5 villagers, Crump's scheme, evidence,
   getting caught, the doodle notebook.
5. **Slice art pass:** Blender Pip and Crump on the shared skeleton, transformations.
   Then the **Steam page and trailer**. The user learns Blender in parallel before this.
6. The rest of the game: 4–5 targets, Crump as the finale.

## Next step
Write `docs/METRICS.md` with the measurements above, using the current scene's numbers
as a starting point:
- Pip is about 1.2 m tall to the tip of the hood (1.08 m collider); Crump about 2.2 m with his hat;
- doors are about 2 m; hedges 0.85–0.95 m;
- the camera sits 4.2 m behind Pip, with its focus 0.85 m above Pip;
- Godot's sight cone was 130°, 7 m (4 m when sneaking); hearing was 2.4 m (0.9 m sneaking).

Agree the numbers with the user, then rework and port the gossip rules (step 2).

## Open questions (for the user)
See DESIGN.md section 13: how much Nana knows; the targets before Crump; eavesdropping
minigame or positioning; what happens if the rumour about Pip comes true; co-op later;
whether the name is searchable enough.
