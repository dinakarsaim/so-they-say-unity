# So They Say: Design Document

**Version:** 1.4 (design review decisions)
**Last updated:** 2026-12-16
**Engine:** Unity 6.7 LTS, URP (C#) · **Target:** PC (Steam), Mac and Windows; controller
from day one, Nintendo Switch later
**History:** the overhead village sim and the Godot prototype are in the Godot repo,
`~/Documents/SoTheySay-history` (`docs/archive/design-v0.3-sim-prototype.md`). Why v1.4
changed so much: [docs/REVIEW-2026-12-16.md](REVIEW-2026-12-16.md).

> **Pitch:** You're the village brat. Sneak around, eavesdrop, and whisper lies.
> **Whatever the village believes comes true.**

---

## 1. What this game is

A cosy, cheeky mischief game where **gossip is magic**. Pip, a 10-year-old, learns how the
village talks, then feeds it lies. When enough people believe a lie, **dawn makes it real**:
the ghost moves in, the coins turn to leaves, the hat grows a raincloud. Every lie that comes
true stays, so by the end the village is a monument to everything Pip made people believe.

This is a commercial game, built to pull players in. Every feature is judged by what the
player sees, feels and shares, and how fast. (See CLAUDE.md: "The bar".)

### Our own game, not a copy
Other games are references for lessons (pace, readability, how a comedy sandbox stays
fair), never templates. We don't take their features; we solve the same problems with
**our own mechanic: belief that becomes reality.** Every system should come back to that:
- the interface is Pip's own doodles, and the doodles are what come true;
- getting caught starts a rumour *about Pip* that runs on the same gossip rules;
- the game's structure is the village slowly being rewritten by what it believes.

If a feature would work just as well in another mischief game, it isn't ours yet. Find
the version that only makes sense in So They Say.

## 2. The story

**Pip** (10) lives with **Nana Pell**, who runs the village bakery. The landlord,
**Crump**, has doubled the rent and wants the bakery for himself. Grown-ups have tried
asking nicely. Pip has a better idea: if the village *says* Crump should go, he will.

Pip is cheeky, not cruel: a kid with a notebook, a slingshot grin and too much
imagination. Lies are absurd and harmless, never slander: ghosts, curses, fairy gold,
lucky hats; never "thief" or "gravely ill". When lies come true the results are comic
and magical.

**Nana** is the comic foil: she keeps *almost* catching Pip, scolds the mischief she
suspects, and is secretly proud. (Exactly how much she knows: open question.)

## 3. Pillars

1. **Know them, then fool them.** Everything you can do comes from learning villagers in
   person: their habits, who they trust, what they fear, why they stay.
2. **Lies come true, literally.** Dawn rewrites the world to match what most of the village
   believes. You always *see* it.
3. **Clever, not lucky.** Villagers follow rules the player can learn. Surprises come from
   how rules combine, never from hidden dice. When a plan backfires, the player could have
   known why.
4. **Something every minute.** Reactions in seconds, spread in minutes, transformation every
   dawn. The player never waits around.
5. **Cosy, cheeky, readable without reading.** Small, bright and charming. The core loop is
   understood from pictures, faces and sounds.

## 4. What the player does

| Verb | What it means |
|---|---|
| **Explore** | Walk, run, climb fences and sneak through a small, dense village. Third-person camera close behind Pip. |
| **Talk** | Chat with villagers (gibberish voices, faces, doodle speech bubbles). They let things slip. |
| **Eavesdrop** | Hide near two people talking (behind a cart, under a window) to overhear secrets. Conversations are signposted and scheduled, so you go to them, not wait for them. |
| **Whisper** | Tell a villager a rumour in person. Who you pick matters, and it's predictable: Juno tells the whole tea stall, Hollis makes bad news about Crump bigger, Wren believes anything about ghosts. |
| **Plant evidence** | Make a rumour stick: a sheet flapping in the manor window for "haunted", a trail of leaves from Crump's coin purse for "fairy gold". Anyone who sees it believes faster. |
| **Don't get caught** | If someone sees you planting evidence or contradicting yourself, they start a rumour about *you* (see 6.5). Never game over. |

### Clues unlock lies
You can't whisper just anything. A rumour has to be **plausible**, and it becomes
available once Pip has found a reason to say it:
- Overhear Crump admit he's scared of the dark → *"The manor is haunted"*.
- See Crump's coins glint oddly by candlelight → *"Crump's rent money is fairy gold"*.
- Spot Crump refusing to take his hat off, even indoors → *"Crump's hat is cursed"*.

Exploring and listening are how you gain options, and they stop rumour spam.

### The notebook: Pip's doodles
Pip's notebook is the whole interface, and it's **mostly drawings**:
- **People:** a page per villager you've met, with a doodled portrait and the rules you've
  learned about them, as pictures (a megaphone for a gossip, a raised eyebrow for a
  sceptic, a ghost for "believes in spirits"), who they like, and their **reasons to stay**.
- **Clues:** everything overheard or found, and which lies each unlocks.
- **Schemes:** the goals for the current target, drawn as a plan of doodles with hints.
- **Rumours:** each lie is a doodle (a ghost over a house, a leaf for fairy gold), with
  how many people believe it.
- **Routines:** where and when you've seen people ("Juno and Hollis, the well, noon").

**The doodles are the magic.** The same doodle Pip drew is the icon that hops between
villagers as the rumour spreads, and the thing that appears in the world when it comes true,
drawn in Pip's style. That ties the interface, the spread and the payoff into one visual
language that's ours.

## 5. Core loop and pace

```
 Explore & eavesdrop ──► Find clues (unlock lies, learn people's rules)
          ▲                              │
          │                              ▼
   Dawn: what the village      Whisper to the right people, plant evidence,
   believes becomes real  ◄──  stage scenes, avoid getting caught
```

**Payoffs at three speeds:**

| Speed | What the player gets |
|---|---|
| **Seconds** | Every action gets a reaction: a face changes, a gasp, a bark, a villager hurries off to tell someone. |
| **Minutes** | You *watch* the lie spread: its doodle pops up over each villager who's heard it, hops from person to person as they chat, and you overhear it come back twisted. |
| **Each dawn** | The transformation. A short morning sequence walks Pip past what changed. |

- **A day lasts about 10 real minutes.** Villagers follow routines, so where and when you
  find someone matters.
- **The first lie comes true at the end of day one**, about 12–15 minutes into the game.
  Making a lie land in one day takes work from Pip (the right first ear, a second person to
  confirm it, evidence where a crowd will see it); a single lazy whisper still fails.
- **No waiting:** the player should never wait more than about 30 seconds. Signposted
  conversations, routines in the notebook, and a "sit and wait" action (bench, wall,
  doorstep) that skips to the next thing worth seeing.
- **At night** Pip goes home to bed (where Nana nearly catches Pip sneaking in); **at dawn**
  the village believes, so it becomes.

## 6. Systems

The Godot prototype's gossip rules are the starting point, reworked to these principles:
**predictable, fast, visible**. Port what survives; don't port them unchanged.

### 6.1 Belief and spread
- Each villager believes each rumour 0–100%. A whisper from Pip plants it but doesn't fully
  convince; hearing it from a second source, or seeing evidence, does. Doubters persuade less.
- **Spread is rule-driven, not random:** who talks to whom, when and where follows routines
  and personalities the player can learn. Small timing variation is fine; whether a plan
  works must never come down to a dice roll.

### 6.2 Personalities (Voice and Ear)
- **Voice** (how they pass stories on): Gossip (tells everyone, word for word), Secretive
  (tells no one), Faithful (repeats exactly, trusted), Exaggerator (makes it bigger),
  Pessimist (makes it darker), Romantic (makes it a love story), Jealous (pins it on a rival).
- **Ear** (how they believe): Gullible, Sceptic, Pious (anything supernatural), Level-headed.
- Sceptics doubt talk but **believe their eyes**: evidence moves them fully.
- These are **rules shown in the notebook** once learned, so the player can use them.

### 6.3 Twists are tools
- A twisting Voice **always** twists a story they pass on, in their known way, at most once
  per story; twisted versions never twist again. The twist is credited to them.
- So the player can twist on purpose (tell Hollis to make it bigger) or avoid it (go
  through Juno to keep it word for word). Backfires come from rules the player could have
  read: a known crush, a known rival.
- Comic twists: "the manor is haunted" → (Exaggerator) "haunted by a *hundred* ghosts";
  → (Romantic) "the ghost is in love with Crump".

### 6.4 Dawn rewrites the world
- At dawn, a rumour that most of the village believes (**60%+ belief**) **becomes literally
  true**. Below 30% it fades and is forgotten.
- Every lie has a hand-made transformation: a visible change to a person, place or thing,
  plus new behaviour (villagers avoid the haunted manor; Crump flinches at birds).
- **What comes true stays.** Lies accumulate, so the village gets stranger chapter by
  chapter, and earlier lies can help or hinder later schemes. Collateral comedy is a
  feature: the ghost wanders into the bakery.
- Every transformation is a **collectible** ("lies come true: 14/40").

### 6.5 Getting caught: the village gossips about Pip
- Telling the same villager two opposite lies is a contradiction: they catch Pip on the spot.
- A villager who catches Pip planting evidence or caught in a contradiction **starts a
  rumour about Pip** ("Pip's up to something", drawn as a doodle of Pip with crossed
  fingers). It spreads through the very same rules as Pip's lies.
- Anyone who believes it watches Pip warily and won't take Pip's whispers. It's temporary
  and fixable with Pip's own tools: let it fade, do a good turn in front of a gossip, or
  get Nana to vouch.
- In the moment: the catcher shouts, heads turn, Pip scrambles out of sight. Funny and
  tense, never game over.
- The player now faces their own weapon, which is unique to this game.

### 6.6 Reasons to stay
- Targets leave when most of their reasons to stay break. Crump stays for his **rent**,
  his **standing** and his **manor**; break two and he leaves.
- Several lies can break each reason, so every target has several routes.
- **Love backfires:** a love story gives anyone one more reason to stay.

### 6.7 Trust and evidence
- **Trust in Pip:** per villager; the rumour about Pip (6.5) lowers it.
- **Evidence:** props Pip plants that raise belief for anyone who sees them.

## 7. The lie library

Lies must be **absurd, physical and harmless**, and each needs a transformation worth
seeing. Examples for the slice (Crump):

| Lie | Breaks | Comes true as |
|---|---|---|
| The manor is haunted | manor | A real, nosy little ghost moves in and rattles chains at dinner |
| The manor is sinking | manor | It tilts a bit more every dawn; marbles roll out the door |
| Crump's rent money is fairy gold | rent | His coins turn to leaves at dawn; nobody will take his money |
| Crump's hat is cursed | standing | A personal raincloud follows the hat; it won't come off |
| Crump's moustache is a wig | standing | It blows away at the worst moment, every day |
| Crump is in love (backfire) | adds a reason to stay | He serenades the bakery each morning |

Not allowed: crime, illness, injury, anything cruel to bystanders.

## 8. The cast

Keep the cast small and give each villager a strong, readable personality. The full
village is 10–12 people; the slice uses five.

| Villager | Who they are | Voice / Ear | In the slice |
|---|---|---|---|
| **Pip** | The player. Nana's grandkid. | | ✔ |
| **Nana Pell** | Baker, warm and sharp-tongued. The comic foil who almost catches Pip. | Exaggerator / Level-headed | ✔ |
| **Crump** | Landlord. Vain, stingy, secretly afraid of the dark. The finale target. | Jealous / Sceptic | ✔ |
| **Juno** | Runs the tea stall. Knows everything about everyone. | Gossip / Level-headed | ✔ |
| **Hollis** | Farmer who owes Crump money; believes the worst of him. | Exaggerator / Gullible | ✔ |
| **Wren** | Shrine keeper; sees omens everywhere. | Faithful / Pious | ✔ |
| Odessa, Marlo, Fennick, Tamsin, Ivo, Saffi, Bram | The rest of the village, added after the slice. | (as in the Godot content) | |

## 9. Structure of the full game

- **One village, 4–5 targets**, a chapter each. Each target has a **Scheme** page: one big
  goal (drive them out, or make something happen) plus 6–10 small tricks that are funny on
  their own and teach the systems.
- **Crump is the finale.** Earlier targets are smaller fry, and the lies that came true in
  them are still around when you face him.
- **Length:** about 3–5 hours for the main game.
- **After the credits:** every lie's transformation to collect, alternative routes per target,
  and extra schemes.
- The slice (below) is Crump's chapter in miniature: it proves the loop, not the structure.

## 10. Look and feel

### Camera and controls
- **Close third person behind Pip.** Left stick or WASD to move, right stick or mouse to
  orbit, run, sneak, interact, notebook. **Designed for a controller first**; keyboard and
  mouse fully supported.
- The camera pulls in for conversations, framing Pip and the villager.

### Art direction
Simple shapes in flat colours, soft warm light with cool shade and haze, chunky characters
with big 2D faces, comic physical animation, and a dense village. Reference games
(*Untitled Goose Game*, *Little Kitty, Big City*, *Peak*) show the quality bar, not a look
to copy. Our signature on top: **Pip's doodles**, in the notebook, over villagers' heads,
and in the world when lies come true. The look test in Unity sets the palette and lighting.
**Art budget: $0.**

### Characters
- Simple chunky bodies and **very expressive faces**; each villager with a strong
  silhouette, outfit and props of their own design.
- Modelled by the user in Blender, on one shared humanoid skeleton so the CC0 Universal
  Animation Library can drive them all. Blockouts made in code stand in until then.
- Faces are the priority: big eyes that blink and follow you, eyebrows, and mouths with
  expressions (happy, suspicious, shocked, scared, smug). Faces show belief: you can read
  who's convinced.
- Bouncy walks and idle habits (Crump polishes his monocle, Juno pours tea, Wren rings a
  bell). Pip is small, quick and fidgety.

### World
- One small, dense village built to be walked through at eye level: alleys, fences to
  climb, carts to hide behind, windows to listen under, a manor with a garden wall.
- Detail from shapes and props, not textures. For now everything is generated by editor
  scripts (no third-party assets).

### Audio
- Light, plucky village music that shifts with time of day.
- **Gibberish voices** per villager (pitch and rhythm of their own), so no voice acting and
  little translation.
- A signature sting when a lie comes true.

### Words
The core loop works **without reading**: rumours, people's rules and schemes are doodles;
speech is gibberish plus doodle bubbles. A little written charm in the notebook is fine,
but nothing essential depends on text. This cuts the writing load and opens every market.

## 11. Vertical slice (the next milestone)

**Goal:** prove that *being* Pip, finding things out and making lies come true is fun,
and that the transformation moment is something strangers want to watch.

**Contents:**
- Pip: movement, run, sneak, camera, interact; controller and keyboard.
- One corner of the village: the square, the bakery, the tea stall, Crump's manor and garden.
- The five slice characters with faces, routines, signposted conversations and gibberish
  voices.
- Clues → unlocked lies → whisper → visible spread → dawn → it comes true.
- At least three lies with full transformations; two pieces of evidence; getting caught
  (the rumour about Pip).
- The notebook (doodles).
- Crump's scheme: drive him out by breaking two of three reasons, by at least two routes.

**Milestones in Unity (see docs/STATUS.md for progress):**
0. **Look test.** *(Done, v0.7.)*
1. **Measurements.** Sizes, camera framing, sight and hearing ranges.
2. **Gossip rules in C#,** reworked to be predictable and fast, with strategy tests.
3. **Core loop in blockout with 3 villagers** and one lie that comes true. Playtest for fun;
   post the first transformation clip as a hook test.
4. **Content formats, then the slice's content.**
5. **Slice art pass** (Blender Pip and Crump, transformations) → **Steam page and trailer.**
6. The rest of the game.

**Success measures:**
| Measure | Target |
|---|---|
| A first-time player finishes Crump's scheme | in 30–45 minutes |
| Time to first reaction or laugh | under 1 minute |
| Time to first lie coming true | under 15 minutes |
| Longest wait with nothing to do | under 30 seconds |
| Playtesters retell a moment unprompted, naming villagers | most of them |
| "Want to play another day?" at the end | most say yes |
| Strangers watching a 15-second transformation clip want more | yes |

## 12. Risks

| Risk | Mitigation |
|---|---|
| Scope: characters, transformations and a walkable world are a lot of content | One village, small cast, slice first; wordless loop cuts writing; reuse the tested rules |
| It feels like a copy of a known mischief game | Every system routes through belief-becomes-reality; doodles as signature; the "own, not a copy" check in section 1 |
| Rules become too predictable and solvable | Surprise from combinations, twists as tools, accumulated lies changing later chapters |
| It turns into a linear adventure (rumours as keys) | Several routes per target, enforced by strategy tests |
| Transformations are expensive to make | Small, punchy changes (a prop, a material, a behaviour), reused patterns; a few big set pieces |
| Characters don't hold up close | Simple Blender models on one skeleton, CC0 animation library, 2D faces; prove the pipeline early with one Pip |
| Too few wishlists at launch | Hook-test clips from the first transformation; Steam page right after the slice art pass |
| Performance on an M1 with 8 GB | Small world, baked lighting where possible, a profile budget from day one |

## 13. Open questions

1. Does Nana know what Pip is up to, and how much?
2. Who are the 3–4 targets before Crump, and what are their reasons to stay?
3. Should eavesdropping have a small minigame, or just positioning? (Lean: positioning plus
   tension, such as staying hidden while they glance round.)
4. What happens if the rumour about Pip ever comes true at dawn?
5. Co-op ("two kids whispering"): don't build it now; decide after the slice.
6. Is the name searchable enough? Check Steam and Google before the Steam page.

---

*Change log*
- **v1.4 (2026-12-16):** design review decisions: lies come true literally; payoffs at
  three speeds with the first lie true at the end of day one; predictable villagers, twists
  as tools; comic lie library; wordless loop built on Pip's doodles; getting caught starts a
  rumour about Pip; full game of 4–5 targets with Crump as the finale; controller first.
  New rule: our own game, not a copy.
- **v1.3 (2026-12-16):** moved to Unity 6.7 LTS (URP). New art direction, look test built
  and approved. Milestones reordered: game first, art later.
- **v1.2 (2026-12-16):** (Godot) Quaternius CC0 kits and charforge characters.
- **v1.1 (2026-12-16):** Pip's look decided; milestone 1 built.
- **v1.0 (2026-12-16):** new direction: play as Pip in a third-person explorable village.
- **v0.1–v0.3:** overhead village sim prototype (archived).
