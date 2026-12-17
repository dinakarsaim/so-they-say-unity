# Changelog

Versions continue from the Godot prototype (0.1–0.6, in `dinakarsaim/so-they-say`).

## Unreleased
- **A style test of the new art direction, "Coloured in"** (`Assets/SoTheySay/StyleTest/`,
  separate from the game): ink outlines and pen strokes on every hard edge with corner
  overshoot, pencil hatching for shade, ruled-paper ground, drawn character cards with line
  boil, crayon belief rising from the feet, a dashed red-pen gaze, a biro-blue night with a
  torchlight circle, and a dawn where the manor is coloured in and the ghost inks in. Built by
  an editor script; renders stills and a looping preview.
- **The cast, redrawn and approved:** Pip in a yellow raincoat with a pointed hood, Juno the
  teapot, Crump the puffed chest on matchstick legs (plus Nana, Wren and Hollis, front only).
  The style test uses the new Pip, Juno and Crump, each from the front, side and back. The
  drawings are code in `Tools/CastArt/`.
- **Characters turn:** each drawn card has front, side and back drawings, picked by which way
  the character faces. Crump now watches the lane, turns to stare at his manor at night, and
  looks back just as Pip arrives. Press **V** in Play for the camera behind Pip; **C** swaps
  in simple 3D figures, kept only to compare (drawn cards were chosen).

## 0.10.0 (2026-12-17): the slice map, designed (docs/MAP-SLICE.md)
- **A new 68 × 56 m village** replaces the one 14 × 11 m square: a hub-and-spoke layout around
  the green (the well), Nana's bakery with Pip's back yard, the hedged tea garden with its
  chestnut, **Crump's private grounds** (terrace, topiary, kitchen garden and pond, orchard,
  tower), the shrine garden, Hollis's fields, four cottages, and the road out over the stream.
- **A ring of kid-only back lanes** behind every garden, 1.5 m hedges Pip can't vault, with
  kid-sized gaps into each district. The road runs between 0.95 m hedges Pip can crouch behind
  and vault.
- **New routines** (`SliceVillage`): a morning meeting at the bakery door, Crump at tea at midday
  and alone at the well in the afternoon, the shrine meeting, and an evening gathering of four at
  the well. Villagers stand and **face the way the design says** (`Place` stands, per-block
  overrides), so what they can see is predictable.
- **Three poster spots** instead of the noticeboard: the tea-garden gate, the green's board and
  the shrine signpost, each quiet at a set time. A red pin marks empty spots nearby.
- **Hiding spots** by every meeting (flour sacks, a bush under the chestnut, a flower cart, the
  terrace urn, a shrine lantern, a haystack). Timed hints: Crump's rent on the terrace (morning),
  his wig at tea (midday), his hat at the well (afternoon).
- **Crump's grounds are private:** if he sees Pip there, Pip is shooed out of the front gate and
  he guards it for the rest of the block. Getting caught at mischief now walks Pip home; the day
  carries on.
- **The goal is shown:** overhearing Nana and Juno at the bakery door (or reaching midday) puts
  Crump's three reasons to stay on the HUD (coins, top hat, house) with the lies that break each,
  greyed until found.
- **Readable icons:** meetings on orange circles, hints on yellow diamonds, poster spots on red
  squares; a one-line caption in Pip's voice the first time each thing turns up; a lie's card
  carries its name in words until it's been used twice.
- **Meeting sounds** (synthesised placeholders): bakery bell, kettle, well bucket, shrine bell,
  evening chime.
- **Balance:** `HearBase` 0.18 → 0.10 and `EvidenceStrength` 0.4 → 0.3, so no single action
  lands a lie on the new routines. New strategy tests guard that, and that the first morning's
  plan (poster plus a whisper to Juno) still lands.
- **Tests:** 33 edit-mode, 8 play-mode (41 in all), including map checks: each poster spot is
  quiet and read when the design says, and each hiding spot hears its meeting while hiding a
  crouched Pip.

## 0.9.0 (2026-12-17): the core loop in blockout
- **The slice scene** (`Scenes/Slice.unity`, built by `SliceBuilder`): the look-test square
  plus Crump's manor (with a tower) behind its garden fence, Juno's tea stall, Wren's
  shrine, Hollis's fields, and a noticeboard. All five villagers walk their routines.
- **The day runs live** (`GossipDirector`): a 10-minute day in 4 blocks, hold T / Y to make
  time fly, villagers meet and chat, and each spread rumour flies as Pip's doodle from
  head to head. Villagers wear a stack of what they believe over their heads.
- **Pip's actions**: one interact button. Pick up a found thing, whisper a lie (a menu of
  doodles), or hold to pin a poster on the noticeboard. Six clues unlock lies (3 things to
  find, 2 to watch, 1 to eavesdrop).
- **Getting caught**: being seen pinning a poster, whispering about someone in their sight,
  or contradicting yourself starts the rumour about Pip.
- **Dawn**: the screen fades, the sim's dawn runs, and each lie that came true is shown off:
  a ghost round the haunted manor, a raincloud over a cursed hat or house, a halo, hearts,
  or Pip's doodle stamped on it. A villager who leaves walks out of the village.
- **Pip's doodles** (`DoodlePainter`): 10 lies, 12 subjects, 19 HUD icons, all generated.
- Placeholder HUD in IMGUI: clock, notebook, prompts, menu, toasts, dawn cards.
- **Movement per METRICS** (approved): deep crouch (collider 0.70 m) that stays down under
  low cover, sneak 1.4 m/s, Space climbs or vaults 0.5–1.1 m ledges, controller and
  keyboard through `PipInput`. Fixed Pip never landing at very high frame rates
  (`minMoveDistance` 0).
- **Play-mode tests** (4): a full day at speed lands the haunted manor and transforms it;
  whispering in Crump's sight gets Pip caught; the keyboard drives pick-up, whisper and
  plant; sneak height and vaulting a hedge. With the 31 rules tests: 35 pass.

## 0.8.0 (2026-12-17): gossip core
- `SoTheySay.Gossip`: the village's mind in pure C# (no engine references), reworked from the
  Godot rules to design v1.4:
  - deterministic, with twists always the same per voice;
  - evidence, Sceptics believing their eyes, contradictions caught, and the rumour about
    Pip;
  - dawn makes beliefs literally and permanently true, and Crump's reasons to stay are
    checked.
- `DayRunner` plays whole days headlessly from 4-block routines.
- The slice village as data: Nana, Crump, Juno, Hollis and Wren, plus the comic lie
  library (cursed hat, moustache wig, fairy gold, haunted or sinking manor, love).
- Unity Test Framework added; 31 edit-mode tests (rules, strategy, a balance report).
- `docs/METRICS.md` proposed: the measurements the world is built to.

## 0.7.2 (2026-12-16): design review
- Player-appeal review of the design (`docs/REVIEW-2026-12-16.md`); all eight
  recommendations accepted. Design doc v1.4: lies come true literally, payoffs every
  few seconds/minutes/dawn, predictable villagers, a comic lie library, Pip's doodles as
  the interface and the magic, getting caught starts a rumour about Pip, 4–5 targets with
  Crump as the finale, controller first.
- New rules in CLAUDE.md: judge everything by player appeal; our own game, not a copy.

## 0.7.1 (2026-12-16): handoff docs
- `CLAUDE.md` plus `docs/` (STATUS, DESIGN, DECISIONS, ARCHITECTURE) so a new session can
  pick up the work from the repo alone.

## 0.7.0 (2026-12-16): Unity look test
- New Unity 6.7 LTS (URP) project, new Input System, Git LFS for binaries.
- The look test: one corner of the village square, all generated by editor scripts:
  - houses, the bakery, well, hedges, fences, trees, lamps, props, backdrop hills;
  - soft lighting and a colour grade.
- Pip is playable: walk, run, sneak, jump, follow camera, bouncy procedural animation, five
  drawn faces that blink.
- Crump turns to watch Pip and changes expression (smug, suspicious, shocked).
- Screenshot tour rendered from batch mode into `Captures/`.
