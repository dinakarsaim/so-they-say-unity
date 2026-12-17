# Decisions

Newest first. Each entry: what was decided, and why. Reopen one only with a new reason.

## 2026-12-17
**The cast, approved** (canvas board "The cast: who Pip draws"). One big shape per character,
taken from their part in the gossip, with one feature you can see from behind:
- **Pip:** a candle flame. A yellow raincoat whose hood comes to a soft point (it pokes up over
  any cover, so a hidden Pip is still easy to find), black wellies, satchel, spiral notebook,
  freckles, a plaster, a gap-toothed grin. Faces: grin, plotting, gasp, uh-oh.
- **Nana:** a cottage loaf with a knotted headscarf. **Juno:** a teapot (hand on hip, cup held
  out) with a beehive and a teaspoon. **Wren:** a question mark with a lantern on a hooked pole.
  **Hollis:** a pitchfork, all boots, worried eyebrows. **Crump:** a puffed chest on matchstick
  legs, top hat, monocle, handlebar moustache whose tips show from behind.
- Dropped from the Godot design: Pip's red notebook and teal boots (red is the grown-ups' pen,
  teal a lie's crayon).
*Why:* the user said the style-test Pip "does not look good" and asked for something creative;
distinct silhouettes are what a sneaking game needs. The drawings are code
(`Tools/CastArt/`), so every pose and view is drawn the same way.

**Characters are drawn cards, not 3D figures.** Each character is a flat drawing that turns to
face the camera, with a front, side (mirrored for the other side) and back view, three line-boil
frames each, and crayon belief filling from the feet. Chosen by the user after comparing both in
the style test from the game's own view, behind Pip (`13`–`16` stills).
*Why:* the cards keep the "Pip drew this" charm and match the chosen board; facing reads clearly
with three views plus the red-pen gaze. The 3D figures read as generic snowmen. *Cost:* every
pose (walk, crouch, sneak, surprised) is drawn three times; add three-quarter views if the 45°
angles look wrong.

**Art direction: "Coloured in".** Pip draws the village in plain ink on ruled notebook paper;
crayon colour is used only for talk, one colour per lie. A believer is coloured in from the
feet up (how high = how sure); Pip is always yellow; pencil hatching is shade and cover; a
grown-up's gaze is dashed red pen; night washes the page biro blue with a torchlight circle
around Pip; at dawn the lie's crayon colours the change into the world and it stays coloured.
Chosen from four art worlds (claude.ai Design canvas "So They Say: four art worlds") as "a mix
of 1 and 2". *Why:* the painted storybook look (v0.11/v0.12, Blender characters) was rejected
as generic Unity polish and reverted (kept in a git stash); the user wants a style of the
game's own, grown from its hook (belief made visible). Proved in 3D first by the style test
(`StyleTest/`), before any of it touches the slice.

**The slice map from docs/MAP-SLICE.md, approved and built (v0.10).** A hub-and-spoke village,
a private manor, a back-lane ring for Pip, timed meetings with sounds, three poster spots with
quiet times, hiding spots by every meeting.
*Why:* the user's playtest of v0.9: the board was always watched, sneaking and the world
weren't designed, and the icons were confusing.

**Tuning: `HearBase` 0.18 → 0.10, `EvidenceStrength` 0.4 → 0.3.** *Why:* the new routines add
meetings (morning and an evening gathering of four), and with the old numbers 44 single actions
(one poster, or one whisper) landed a lie by dawn. Now none do; all five two-step plans and all
three two-day routes still work. Guarded by `NoSingleActionLandsALie` and
`TheFirstMorningPlanLands`.

**Being seen in Crump's grounds is not "caught".** Crump shooes Pip out of the gate and guards
it; no rumour about Pip. Getting caught at mischief walks Pip home and the day carries on.
*Why:* failure must be cheap so players experiment (MAP-SLICE section 2).

**A few words on screen after all:** a lie's name under its card until used twice, and one
caption in Pip's voice per new thing. *Why:* the playtest found wordless icons confusing
(MAP-SLICE section 10).

**The well is solid only to 0.9 m.** People see over it and a crouched Pip hides behind it.
*Why:* its old 2 m capsule blocked everyone's view of the green's board.


**Measurements approved** (docs/METRICS.md) and applied.

**Core loop in blockout (v0.9), from building and testing it:**
- **Villagers walk a hand-placed waypoint graph** (`VillagePaths`), not NavMesh. *Why:* no
  extra package, deterministic, easy to read in tests; enough for one square. Revisit for the
  full village.
- **One interact button does whatever's in reach** (villager → whisper, noticeboard → plant,
  found thing → pick up). Planting is press, then **hold**, so it can't happen by accident
  and leaves a moment to be seen.
- **Ways to get caught:** being seen while pinning a poster; whispering about someone while
  they can see Pip; telling one villager opposite lies. Being seen walking about is fine.
- **Clues have three kinds:** find a thing (pick up), watch someone at a place (no need to
  hide), eavesdrop (they clam up if they see Pip). You can only whisper lies you've found
  grounds for. The slice has six.
- **Villagers wear their beliefs**: a stack of doodle cards over their heads, big when they
  believe it, small when they half do. Spreading is visible without words.
- **Each scene builder owns its generated folder** (`Generated/` for the look test,
  `GeneratedSlice/` for the slice), so rebuilding one never deletes the other's assets.
- **The HUD is a placeholder** (IMGUI). The real UI comes with the art pass.

**Gossip core rules (v0.8), from building and testing it:**
- **The day has 4 blocks** (morning, midday, afternoon, evening). Routines say where each
  villager is per block; in the 3D game they walk between them. Same rules headless and live.
- **Sceptics believe their eyes:** evidence moves them fully while talk moves them at 60%.
  It's a learnable rule, and it gives evidence a job.
- **Whispers alone don't land a lie overnight**, even to everyone; the right first ear plus
  evidence where a crowd gathers does. *Why:* evidence is the fast route and the risky one
  (planting is how Pip gets caught), which makes for a real choice.
- **Contradicting yourself is caught automatically:** telling the same villager two opposite
  lies makes them start the rumour about Pip.
- **Each of Crump's reasons has its own lies**, so one story plus its twist can't break two
  reasons at once.
- **The rumour about Pip never comes true** for now (open question: what if it did?).

**Measurements proposed** (docs/METRICS.md, awaiting the user's OK). Key idea: Pip is
kid-sized, and that's a power; being seen is fine, being seen *doing something* isn't.

## 2026-12-16

**Design review accepted (all eight recommendations), on one condition: our own game,
not a copy.** Full reasoning in [REVIEW-2026-12-16.md](REVIEW-2026-12-16.md); the design
is updated to v1.4. Reference games teach lessons; we never lift their features. Each
problem is solved through our own mechanic, belief that becomes reality. Where the review
borrowed a solution, it was reworked:
1. **Lies come true literally.** Dawn rewrites the world (magical realism, played for
   comedy). What comes true stays, so the village accumulates Pip's lies.
   *Why:* the hook only sells if the player sees it; the transformation is the trailer shot.
2. **Payoffs at three speeds** (seconds, minutes, dawn); the first lie comes true at the end
   of day one, about 12–15 minutes in; never more than ~30 s of waiting.
   *Why:* a 20–50-minute wait for the first payoff loses players and streamers.
3. **Predictable villagers, no dice.** Personalities are learnable rules; twists always
   happen in a known way and become tools; backfires come from knowable facts.
   *Why:* planning for 20 minutes then losing to a coin flip feels unfair.
4. **Comic lie library.** Absurd, physical, harmless lies (ghosts, fairy gold, cursed hats);
   no crime, illness or cruelty. "Thief" and "gravely ill" are dropped.
   *Why:* tone ("cosy and cheeky") and better transformations.
5. **Wordless core loop built on Pip's doodles.** The same doodle is the notebook entry, the
   icon that hops between villagers as the rumour spreads, and what appears in the world
   when it comes true. Gibberish voices.
   *Why:* less writing, cheap translation, a visual signature that's ours.
6. **Full game: one village, 4–5 targets,** each with a **Scheme** page (our version of a
   goal list), Crump as the finale, 3–5 hours, collectible transformations after the credits.
7. **Getting caught starts a rumour about Pip** that spreads by the same gossip rules;
   believers won't take Pip's whispers until it's countered or fades. Never game over.
   *Why:* the review suggested a comic chase, which is another game's signature; turning
   the player's own weapon against them is unique to ours.
8. **Controller first**, keyboard and mouse fully supported; Nintendo Switch a later target.

**Marketing starts early.** Post a clip of the first transformation as a hook test; put up
the Steam page right after the slice art pass, to collect wishlists for months.

**The bar: a commercial game players want.** Every feature is judged by player appeal;
critique openly and propose alternatives (recorded in CLAUDE.md).

**Game first, art later.** Build and playtest the core loop in blockout before content,
and content before final art.
*Why:* content is the hardest to change later, because it's written against the rules;
mechanics are cheap to change while the art is cheap. Most of the art (palette, lighting,
models) can be swapped without touching code. Two art passes in Godot didn't produce a
game loop. The exceptions are art decisions gameplay depends on, which get locked early:
sizes and proportions, one humanoid skeleton, the face system, and the visual language for
being noticed and for spreading rumours.

**Characters stay as blockouts for now.** Pip and Crump look like cylinders and blobs;
that's accepted until the mechanics work.

**No third-party assets so far.** Every mesh, material and face in the look test is
generated by editor scripts. Nothing from the Asset Store or the CC0 kits used in Godot.
If CC0 assets are added later, list them in a CREDITS.md.

**Separate repo for Unity.** `so-they-say-unity` is a new repo, not a branch of the Godot
repo, which stays as the reference.

**Look test before porting code.** Settle the art style on one corner of the village
first, so everything after is built in the agreed style.

**Look: a blend of *Untitled Goose Game*, *Little Kitty, Big City* and *Peak*.** All three
are made in Unity. The rules:
1. Simple shapes, flat solid colours, almost no textures. Detail comes from shapes and
   props.
2. Soft, warm light: a warm sun, cool lilac-blue shade (from trilight ambient), gentle haze
   and a light colour grade.
3. Chunky characters with big, simple, expressive 2D faces that swap per expression.
4. Comic, physical animation: bounce, squash and stretch, wobble.
5. A dense, hand-built village, not a big empty square.

*Why:* the user rejected the Godot v0.6 look entirely (textured kit houses, code-sculpted
blobby characters, sticker faces) and wants a polished game; this style is achievable on a
$0 budget and light enough for an 8 GB M1.

**Characters will be made by the user in Blender.** Claude can script starting shapes for
the user to refine by eye. Animations come from the CC0 Universal Animation Library
(already in the Godot repo); faces are drawn 2D textures.
*Why:* $0 budget; simple Peak/Goose-style forms are learnable; code-generated characters
looked lifeless.

**$0 art budget.** Free and CC0 assets plus the user's own work; no paid assets.

**Unity 6.7 LTS with URP, not HDRP and not the Unity 7 preview.**
*Why:* 6.7 LTS is the newest long-term-support release (two years of support); URP suits
a stylized look and the 8 GB M1; HDRP is aimed at photorealism and is heavy; previews are
unstable. Windows build support isn't installed yet (Unity Hub installed WebGL instead);
add it before Steam builds.

**Switch from Godot to Unity.** The Godot prototype (v0.6) is the design reference and the
source of the gossip rules, nothing more.
*Why:* the user wanted a much more polished look and better tools for it: the Asset Store,
Shader Graph, post-processing, Cinemachine, Timeline, humanoid animation retargeting, and
far more learning material.

**Git through the terminal only; never connect Claude to GitHub.** The user's explicit
instruction.

## Inherited from the Godot prototype (still valid)
These come from the Godot design doc (v1.0–v1.2) and CHANGELOG (v0.1–v0.6) in
`~/Documents/SoTheySay-history`.

- **Play as Pip in third person in a small, explorable village**, not the overhead
  simulation of v0.1–v0.4: the overhead version "played like a simulation".
- **Lies are unlocked by clues**, so no menu of every rumour.
- **A whisper is only overheard:** nobody believes it until someone else confirms it.
  Only word of mouth convinces. *Why:* whispering alone was a dominant strategy.
- **A story twists at most once.** *Why:* stories twisted too much to follow.
- **Leaving is an outcome, not a rumour.** Villagers leave when most of their *reasons to
  stay* break. Crump stays for his rent, his standing and his manor; love adds a reason.
  *Why:* whispering "Crump is leaving" was the dominant move.
- **Strategy tests guard the balance:** no dominant strategy, several routes, backfires
  backfire. Port these with the rules.
- **Pip's look:** yellow hooded raincoat, teal boots, satchel of "evidence", red notebook,
  freckles, a plaster, gap-toothed grin.
- **Tone:** cosy and cheeky; lies coming true are comic, not cruel.
- *Superseded by the review:* the prototype's random twists (15% chance) and its "story
  needs 2–4 days" pace. The "thief" and "gravely ill" claims are dropped.
