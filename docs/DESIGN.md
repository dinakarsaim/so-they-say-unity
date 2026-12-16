# So They Say: Design Document

**Version:** 1.3 (Unity)
**Last updated:** 2026-12-16
**Engine:** Unity 6.7 LTS, URP (C#) · **Target:** PC (Steam), Mac and Windows
**Previous design (overhead village sim) and the Godot prototype:** in the Godot repo,
`~/Documents/SoTheySay-history` (`docs/archive/design-v0.3-sim-prototype.md`)

> **Pitch:** You're the village brat. Sneak around, eavesdrop, and whisper lies.
> **Whatever the village believes comes true.**

---

## 1. Why the change

The overhead prototype proved the gossip rules work, but it played like a simulation:
you watched name tags from far away and felt nothing for anyone. This version puts the
player **inside** the village as one small character who meets everyone face to face.
The gossip system stays, hidden underneath, to decide what spreads, what twists and what
becomes true.

Closest reference for structure: *Untitled Goose Game* (a troublemaker, a small
handcrafted village, a to-do list, villagers whose routines you exploit).
Our difference: **the mischief is lies, and lies come true.**

## 2. The story

**Pip** (10) lives with **Nana Pell**, who runs the village bakery. The landlord,
**Crump**, has doubled the rent and wants the bakery for himself. Grown-ups have tried
asking nicely. Pip has a better idea: if the village *says* Crump should go, he will.

Pip is cheeky, not cruel: a kid with a notebook, a slingshot grin and too much
imagination. Tone for now: **cosy and cheeky**. Villagers are funny and warm, and when
lies come true the results are comic (a "haunted" manor with rattling shutters, not
real misery). Darker consequences are an option for later, not now.

## 3. Pillars

1. **Know them, then fool them.** Everything you can do comes from getting to know
   villagers in person: their habits, who they trust, what they fear, why they stay.
2. **Lies come true.** When enough people believe something, the world visibly changes,
   for better or (often) for funnier.
3. **The village has a mind of its own.** Stories spread, get twisted and backfire
   without you. You set things in motion; you never fully control them.
4. **Cosy, cheeky, readable.** Small, bright and charming. The player always understands
   why something happened.

## 4. What the player does

| Verb | What it means |
|---|---|
| **Explore** | Walk, run, climb fences and sneak through a small, dense village. Third-person camera close behind Pip. |
| **Talk** | Chat with villagers. They have personalities, opinions and moods, and they let things slip. |
| **Eavesdrop** | Hide near two people talking (behind a cart, under a window) to overhear secrets. This is where most hints come from. |
| **Whisper** | Tell a villager a rumour in person. Who you pick matters: a Gossip spreads it far, a Sceptic shrugs, a rival believes the worst. |
| **Plant evidence** | Make a rumour stick: a sheet in the manor window for "haunted", a silver spoon slipped into Crump's coat for "thief". Evidence makes people who see it believe faster. |
| **Don't get caught** | If someone sees you planting evidence, or catches you contradicting yourself, they stop trusting you, and your whispers to them stop working. Light stealth, never game over. |

### Clues unlock lies

You can't whisper just anything. A rumour has to be **plausible**, and it becomes
available once Pip has found a reason to say it:

- Overhear Crump admit he's scared of the dark → *"The Manor is haunted"* unlocked.
- See Crump counting coins by candlelight → *"Crump is secretly rich"* unlocked.
- Find Crump's chest of "borrowed" tools → *"Crump is a thief"* unlocked.

Exploring and listening are how you gain options. This also stops the player from
spamming random rumours.

### The notebook

Pip's notebook is the whole interface, drawn in a kid's handwriting:
- **People:** a page per villager you've met, with a doodled portrait, their quirks
  (Voice and Ear traits, in plain words), who they like and dislike, and their
  **reasons to stay** once you've discovered them.
- **Clues:** everything overheard or found, and which lies each one unlocks.
- **Tricks:** the to-do list (objectives) with hand-written hints.
- **Rumours:** what's going around and roughly how many people believe each.

## 5. Core loop

```
 Explore & eavesdrop ──► Find clues (unlock lies, learn reasons)
          ▲                              │
          │                              ▼
   Dawn: what the village      Whisper to the right people
   believes comes true   ◄──   + plant evidence, avoid getting caught
```

- **A day** lasts about 10–12 real minutes. Villagers follow routines, so where and when
  you find someone matters.
- **At night** Pip goes home to bed. **At dawn** the rumours that most of the village
  believes come true, staged as a short morning sequence that walks Pip past the changes.
- **Objectives** come from the to-do list. The main one is driving Crump out; side tricks
  teach the systems and are funny on their own.

## 6. Systems (kept from the prototype)

These rules are already built and tested; they now run under a character game.

- **Belief:** each villager believes each rumour 0–100%. A whisper is only *overheard*:
  nobody believes it until someone else confirms it. Doubters persuade less.
- **Voice and Ear traits:** Gossip, Secretive, Faithful, Exaggerator, Pessimist,
  Romantic, Jealous; Gullible, Sceptic, Pious, Level-headed.
- **One twist, maximum:** a twisting Voice may change a story once, and the change is
  credited to them. Twisted versions never twist again.
- **Reasons to stay:** villagers leave when most of their reasons break. Crump stays for
  his rent, his standing and his manor; love gives anyone one more reason (a backfire).
- **Dawn truth:** 60% belief makes it real; below 30%, it fades.

New systems for this version:
- **Evidence:** world props that raise belief in a rumour for anyone who sees them.
- **Trust in Pip:** each villager's trust in Pip; getting caught lowers it.
- **Clues:** found information that unlocks rumours and fills in the notebook.
- **Conversations and barks:** villagers chat with each other (eavesdroppable) and
  react to Pip, to rumours and to what's become true.

## 7. The cast

Keep the cast small and give each villager a strong, readable personality. The full
village is 10–12 people; the first slice uses five.

| Villager | Who they are | Voice / Ear | In the slice |
|---|---|---|---|
| **Pip** | The player. Nana's grandkid. | | ✔ |
| **Nana Pell** | Baker, warm and sharp-tongued. Pip's ally and hint-giver. | Exaggerator / Level-headed | ✔ |
| **Crump** | Landlord. Vain, stingy, secretly afraid of the dark. The target. | Jealous / Sceptic | ✔ |
| **Juno** | Runs the tea stall. Knows everything about everyone. | Gossip / Level-headed | ✔ |
| **Hollis** | Farmer who owes Crump money; believes the worst of him. | Exaggerator / Gullible | ✔ |
| **Wren** | Shrine keeper; sees omens everywhere. | Faithful / Pious | ✔ |
| Odessa, Marlo, Fennick, Tamsin, Ivo, Saffi, Bram | The rest of the village, added after the slice. | (as before) | |

## 8. Look and feel

### Camera and controls
- **Close third person behind Pip.** Mouse or right stick to orbit, WASD or left stick to
  move, Shift to run, Ctrl to crouch-sneak, E to interact, Tab for the notebook.
- The camera pulls in for conversations, framing Pip and the villager.

**Art direction (v1.3):** a blend of *Untitled Goose Game*, *Little Kitty, Big City* and
*Peak*. Simple shapes in flat colours, soft warm light with cool shade and haze, chunky
characters with big 2D faces, comic physical animation, and a dense village. The look test
in Unity sets the palette and lighting (see docs/DECISIONS.md). **Art budget: $0.**

### Characters
- Inspired by *Peak* in **principle**, not look: simple chunky bodies and **very
  expressive faces**, but each villager with a strong silhouette, outfit and props of
  their own design.
- Modelled by the user in Blender (simple, chunky forms), on one shared humanoid skeleton
  so the CC0 Universal Animation Library can drive them all. Blockouts made in code stand
  in until then.
- Faces are the priority: big eyes that blink and follow you, eyebrows, and mouths with
  expressions (happy, suspicious, shocked, scared, smug). Expressions change with
  dialogue and with what's true.
- Bodies have arms, legs, hands and posture: bouncy walks and idle habits (Crump polishes
  his monocle, Juno pours tea, Wren rings a bell).
- Pip is small, quick and fidgety, so the player always feels like the troublemaker.

### World
- One small, dense village built to be walked through at eye level: alleys, fences to
  climb, carts to hide behind, windows to listen under, a manor with a garden wall.
- Warm and storybook: simple rounded shapes in flat colours, almost no textures, soft
  sunlight, lilac-blue shade and light haze. Detail comes from shapes and props (awnings,
  bread tables, washing lines, flower pots), not from surface texture.
- For now the whole village is generated by editor scripts (no third-party assets). The
  Godot v0.6 kit-built look (Quaternius kits, charforge characters) was rejected.

### Audio
- Light, plucky village music that shifts with time of day.
- Gibberish voices per villager (each with their own pitch and rhythm).
- A signature sting when a lie comes true.

## 9. What we keep, change and drop

| Keep | Change | Drop |
|---|---|---|
| Belief, spread, twist, reasons and dawn rules | Villagers become walking 3D characters on a navigation mesh, driven by the same routines | The overhead camera |
| Balance and strategy tests | Rumours unlocked by clues instead of a menu of everything | Most HUD panels (replaced by the notebook) |
| Logging, architecture and conventions | Objectives found and hinted in the world | The map-wide arcs and name tags (replaced by being there) |

## 10. Vertical slice (the next milestone)

**Goal:** prove that *being* Pip, finding things out and tricking people in person is
fun, and that it looks good enough to make a clip people want to share.

**Contents:**
- Pip: movement, run, sneak, camera, interact.
- One corner of the village: the plaza, the bakery, the tea stall and Crump's manor and
  garden.
- The five slice characters with expressive faces, routines, dialogue and eavesdroppable
  conversations.
- Clues → unlocked lies → whisper → spread → dawn → it comes true.
- Two pieces of plantable evidence and being caught.
- The notebook.
- One full objective: drive Crump out (two of his three reasons, at least two routes).

**Milestones in Unity (game first, art later; see docs/STATUS.md for progress):**
0. **Look test.** *(Done, v0.7: the square, lighting, colours, blockout Pip and Crump,
   movement and camera.)*
1. **Measurements.** Sizes, camera framing, sight and hearing ranges.
2. **Gossip rules in C#.** Port the Godot rules and their strategy and balance tests.
3. **Core loop in blockout with 3 villagers:** talk, eavesdrop, clue, lie, whisper,
   spread, dawn. Playtest for fun.
4. **Content formats, then the slice's content:** dialogue, clues and rumours as data;
   five villagers, evidence, getting caught, the notebook, the Crump objective.
5. **Make it pretty.** Blender characters, animation, audio, polish; then a playtest and a
   clip test.

**Success:** a first-time player finishes the Crump objective in 30–45 minutes, talks
about specific villagers by name, and at least one moment surprises them (a twist or a
backfire).

## 11. Risks

| Risk | Mitigation |
|---|---|
| Scope: characters, dialogue and a walkable world are a lot of content | One village, small cast, a vertical slice first; reuse the tested gossip rules |
| It turns into a linear adventure (rumours as keys) | The systemic gossip stays: multiple routes, twists and backfires, enforced by strategy tests |
| Characters look generic or copied | Original designs; faces and personality first |
| Characters don't hold up close | Simple Blender models on one skeleton, CC0 animation library, expressive 2D faces; prove the pipeline early with one Pip |
| Writing load | Short, punchy lines; barks over long dialogue; personality through animation |
| Performance on an M1 with 8 GB | Small world, baked lighting where possible, a profile budget from day one |

## 12. Open questions

1. ~~Pip's look~~ **Decided (v1.1):** the yellow hooded raincoat (readable from behind and
   at night), teal boots, the satchel of "evidence", freckles, a plaster and a gap-toothed
   grin. (Design board in the Godot repo.)
2. How long a full game is: one village with 3–4 targets, or several villages?
3. Does Nana know what Pip is up to?
4. Keyboard and mouse first, controller support from the start?
5. Should eavesdropping have a small minigame, or just positioning?

---

*Change log*
- **v1.3 (2026-12-16):** moved to Unity 6.7 LTS (URP). New art direction (Goose, Little
  Kitty, Peak), look test built and approved. Milestones reordered: game first, art later.
- **v1.2 (2026-12-16):** art direction: Quaternius CC0 kits for the village and
  animation, original sculpted characters built by tools/charforge (CHANGELOG 0.6).
- **v1.1 (2026-12-16):** Pip's look decided; milestone 1 built (see CHANGELOG 0.5).
- **v1.0 (2026-12-16):** new direction: play as Pip, a mischievous kid with a motive, in a
  third-person explorable village. The gossip rules are kept underneath. The vertical
  slice is defined.
- **v0.1–v0.3:** overhead village sim prototype (archived).
