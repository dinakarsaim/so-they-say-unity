# Slice map: Crump's objective

**Status: approved and built (v0.10, 2026-12-17).** Built in `SliceBuilder.cs` and `SliceVillage.cs`;
`SliceMapTests` check it. Differences from the plan below, found while building:
- The shrine stands at (17, 18.5), not (18, 22).
- The green's board (P2) is read by Hollis in the evening, not by all four: the others face away. The gathering's
  talk spreads it on.
- Seen while posting is checked at 7.5 m (it was 6 m).
This document plans the slice's map, sneak routes, meeting places and daily times. The aim is to
make getting rid of Crump feel like a well-planned caper. Once approved, it replaces the current
one-square layout in `SliceBuilder.cs` and the routines in `SliceVillage.cs`.

![Slice map](slice-map.svg)

The positions in the drawing are in metres. North is up, and one grid metre in the drawing is one
Unity metre (x east, z north). `slice-map.svg` is drawn by `slice_map.py`, which holds every position, routine and facing used here and prints which spots are watched in each block.

---

## 1. What the playtest showed (2026-12-17)

The user played v0.9 and reported four problems:

- **The noticeboard always had people around it.**
- **Sneaking wasn't designed.**
- **The world wasn't designed.**
- **The icons could be confusing.**

Measured against the research in section 2, these are the causes:

| Problem | Cause in v0.9 |
|---|---|
| The board is always watched | It stands in the middle of one 14 × 11 m square, between the tea stall, the well and the bakery. Some villager faces it in every block. |
| Sneaking has nothing to do | Everything is in sight of everything else. There are no back routes, no private space and no cover with a view. The only reason to crouch is to get close to someone. |
| The world feels random | The places have no reason to sit where they do, and nothing tells the player when Crump goes where. Nobody meets in the morning, so the first block of the day is dead. |
| The icons are unclear | Every icon appears at once with no introduction. Clue, poster and meeting icons look alike. |

## 2. What the research says

These are lessons from other games, not features to copy.

- **Make the rules visible.** Mark of the Ninja's first two rules: the player should always be able
  to tell whether they can be seen, and why a guard reacted. The fourth rule is that failure costs
  little, so players experiment.
  ([Game Developer](https://gamedeveloper.com/design/-i-mark-of-the-ninja-i-s-five-stealth-design-rules))
- **Prospect and refuge.** Players want cover that lets them see out without being seen. A hiding
  spot should always be near, and leaving should be no harder than getting in.
  ([Game Developer](https://gamedeveloper.com/design/prospect-and-refuge))
- **Sight is a cone plus a raycast that cover blocks; hearing is a radius.** Information before
  commitment is what makes stealth fair.
  ([Game Developer](https://gamedeveloper.com/design/examining-the-essential-building-blocks-of-stealth-play))
- **Public space and private space.** In Hitman's levels, public spaces are open to the player with
  no threat. Private spaces carry rules and enforcers, and the space itself teaches those rules.
  ([Game Developer](https://gamedeveloper.com/design/mapping-out-the-subtle-social-cues-throughout-i-hitman-i-s-level-design))
- **Layered goals, several routes, small patrol loops.** Payday 2's Murky Station builds layers
  around the goal, lets objectives be done in any order, and splits patrols into small loops.
  ([80.lv](https://80.lv/articles/designing-highly-replayable-stealth-levels-for-payday-2/))
- **A readable layout.** Use Lynch's paths, edges, districts, nodes and landmarks. Landmarks sit by
  the places where people gather.
  ([Game Developer](https://gamedeveloper.com/design/realism-and-legibility-in-open-world-level-design))
- **Guide without words.** Show the goal, take it out of sight, then reveal it closer. Use light,
  movement and leading lines.
  ([Unity](https://unity.com/blog/level-design-basics))
- **A village built from real places,** a set of distinct areas.
  ([GDC](https://gdconf.com/news/come-gdc-and-see-how-untitled-goose-games-levels-were-scouted),
  [A.V. Club](https://avclub.com/with-its-final-puzzle-untitled-goose-game-becomes-a-ma-1838423723))
- **Icons are easy to misread.** Introduce one at a time, in isolation, and check with real players
  that they understand them.

## 3. The layout

The map is a **hub with spokes**. Every place is a short walk from the village green, and the green
is safe.

| District | Kind | What it's for |
|---|---|---|
| **Village green** (the hub) | Public, safe | The well, the green's poster board (P2), and the evening gathering. Pip may be here at any time; only mischief gets noticed. |
| **Nana's bakery** (north) | Pip's home | Where Pip starts, in the back yard. The morning meeting is at the front door. |
| **Tea garden** (west) | Public | Juno's stall. Crump takes tea here at midday. A chestnut tree gives cover and a gap in the back hedge. |
| **Crump's manor** (east) | **Private** (lilac on the map) | A terrace, topiary, kitchen garden, pond and orchard. Being seen here gets Pip shooed out. The tower is the village's landmark. |
| **Shrine hill** (north-east) | Public, uphill | The bell, and the afternoon meeting. The second landmark. |
| **Hollis's fields** (south-west) | Public, open | Crop rows give cover. Hollis works here alone in the morning. |
| **Back lanes** (the ring) | **Pip only** | A hedge path behind every garden. Adults never use it. It is how Pip moves unseen. |

**Landmarks.** Crump's tower shows over the rooftops from Pip's back yard. That is the goal, seen
in the first second. The shrine bell is a second fixed point.

**Lynch.** The paths are the public lanes and the back-lane ring. The edges are the hedges, the
stream and the manor wall. The districts are those in the table above. The nodes are the meeting
points. The landmarks are the tower and the bell.

## 4. Sneak routes

The back lanes form a ring with **kid-sized gaps** (the yellow triangles) into every district.
Adults can't fit through the gaps. Pip can always choose between going **through the front**
(fast, seen, fine in public places) and **round the back** (slower, unseen).

| Route | Connects | Used for |
|---|---|---|
| **North lane** | Pip's yard → bakery yard → behind the cottages → behind the shrine → orchard | The first route Pip learns. It reaches H1, H3 and the orchard gap into the manor. |
| **West lane** | The north lane → the tea garden's back-hedge gap → the fields | Under the chestnut to hear Crump at tea (H6). |
| **Stream bank** | The fields → under the bridge → the kitchen-garden gap | The way to the pond and the frog (H2). |
| **Hedged lane** | The bridge → the south edge of the green | Reaches the green's board (P2) unseen. |

**The manor has four ways in, and each is safe at a different time:**

| Way in | Safe when | Watched when |
|---|---|---|
| Front gate (public path) | Morning (Crump is round the back), midday, afternoon | Evening (Crump sits on the front steps) |
| Orchard gap (north) | Always, if Pip sneaks | Never directly |
| Topiary gap (south-west) | Always; in the morning it's the way to the urn by the terrace (H4) | Never directly |
| Kitchen-garden gap (south-east) | Midday, afternoon, evening | Morning (Crump faces the kitchen garden) |

**Hiding spots** are cover objects at least 0.8 m high. Pip crouches at 0.70 m, so a crouched Pip
behind one is hidden from a cone that would otherwise see Pip. Every meeting place has one within
3.5 m (the clue radius), placed beside the conversation, never in front of a talker.

## 5. Meeting places and times

Four blocks a day: morning, midday, afternoon and evening. Every block has at least one meeting,
and each meeting gives Pip one thing to do there. **Every meeting is announced by a sound**, so the
player learns the clock by ear.

| | Morning | Midday | Afternoon | Evening |
|---|---|---|---|---|
| **Nana Pell** | M1 bakery door | bakery | M4 shrine | M3 green |
| **Juno** | M1 bakery door | M2 tea garden | tea garden | M3 green |
| **Crump** | manor terrace (counting rent) | M2 tea garden | the well (alone) | manor front steps |
| **Hollis** | fields | M3 well | M4 shrine | M3 green |
| **Wren** | shrine steps (sweeping) | M3 well | M4 shrine | M3 green |

| Meeting | When | Who | Sound | What it's for |
|---|---|---|---|---|
| **M1 bakery door** | Morning | Nana Pell, Juno | The bakery bell | **The tutorial meeting.** It's safe to listen, and they grumble about Crump's rent. This teaches the goal and shows Crump's three reasons to stay. |
| **M2 tea garden** | Midday | Crump, Juno | The kettle whistle | Hide under the chestnut and hear Crump fuss about his wig (**H6**). |
| **M3 well** | Midday | Hollis, Wren | The well bucket | Whisper to Hollis, Crump's rival and an exaggerator. |
| **M4 shrine bell** | Afternoon | Nana Pell, Hollis, Wren | The shrine bell | Both exaggerators are together, so a whisper here grows (haunted becomes cursed). |
| **M3 green gathering** | Evening | Everyone except Crump | Lanterns lit | The biggest spread. Four people read whatever is on the green's board. |

Changes from v0.9:

- There is now a morning meeting, so the first block matters.
- Crump's day takes him away from home at midday and in the afternoon, which opens the manor to Pip.
- Everyone gathers in the evening, which gives the day a climax.

## 6. Posters: fixing the noticeboard

The one central noticeboard becomes **three poster spots**. Each one has a **quiet time**, when
Pip can post, and a **busy time**, when people read it. The puzzle is to post before the crowd
arrives. The statuses below are computed from the positions in section 5, with sight at 7 m and
130°.

| Spot | Morning | Midday | Afternoon | Evening | Read by |
|---|---|---|---|---|---|
| **P1 tea-garden gate** | Quiet | In sight of Juno (Crump nearby) | In sight of Juno | Quiet | Juno, and Crump at midday. **Risky:** if Crump reads a lie about himself, he doubts it. |
| **P2 green board** | Quiet | Risky: Wren nearby, facing away | Risky: Crump nearby | Risky: the crowd, facing the well | **Four people in the evening.** The jackpot. Reach it up the hedged lane. |
| **P3 shrine signpost** | In sight of Wren (sweeping) | Quiet | Read by Pell, Hollis and Wren walking up | Quiet | The shrine group |

"Risky" means someone is within 7 m but facing away. A sneaking Pip can do it, because sneaking
cuts their sight range to 4 m. A walking Pip gets caught.

## 7. Hints

Every hint sits on a sneak route and has a safe time. Players learn **when** as well as **where**.

| Hint | Where | Safe to get | How Pip gets it | Lie unlocked | Crump's reason |
|---|---|---|---|---|---|
| **H1** sheet off the washing line | Nana's back yard | Any time | Pick it up: the first thing Pip finds | `haunted` (the manor) | The manor |
| **H2** the frog in Crump's pond | The kitchen garden | Midday, afternoon, evening | Pick it up, via the kitchen-garden gap | `sinking` (the manor) | The manor |
| **H3** a feather at the shrine | Shrine hill | Morning, midday, evening | Pick it up | `blessed` (the well): a lie that doesn't touch Crump, a red herring | — |
| **H4** Crump counting rent | Behind the urn on the terrace | Morning only | Watch, via the orchard or topiary gap | `fairy_gold` | Rent |
| **H5** Crump loses his hat down the well | The flower cart by the well | Afternoon only | Watch | `hat_cursed` | Standing |
| **H6** Crump's wig | Under the chestnut, tea garden | Midday only | Overhear, via the west-lane gap | `moustache_wig` | Standing |

Three hints depend on the time of day (H4, H5 and H6), so a player who misses one has a reason to
plan the next day. The rest can be picked up any time, so nobody gets stuck.

## 8. Crump's objective, start to finish

**The goal:** break two of Crump's three reasons to stay. He leaves once two are broken.

| Reason | Lies that break it |
|---|---|
| Rent (coins) | `fairy_gold` (H4) |
| Standing (top hat) | `hat_cursed` (H5), `moustache_wig` (H6), `cursed` (`hat_cursed` exaggerated) |
| The manor (house) | `haunted` (H1), `sinking` (H2), `cursed` (`haunted` exaggerated) |

**A first-timer's day**, designed to work without help:

1. **Morning.**
   - Nana's sheet (H1) is in the yard where Pip starts.
   - At the bakery door, Nana Pell and Juno explain Crump's rent (M1), which reveals the goal.
   - The green is empty, so Pip posts *the manor is haunted* on P2.
2. **Midday.** Pip goes round the west lane to the chestnut, hears the wig line (H6), then whispers
   it to Hollis at the well (M3).
3. **Afternoon.** At the shrine (M4), Pip whispers *haunted* to the exaggerators. It comes back as
   *cursed*.
4. **Evening.** The crowd reads P2 and talks it over. Dawn: the manor is haunted, which breaks one
   reason. Day 2 finishes the second.

A skilled player can break two reasons on day 1, for example the morning terrace (H4) plus the
midday wig (H6). **Target: about 20 minutes for a first-timer, about 10 minutes for a speedrun.**

## 9. Mistakes you can recover from

- **Caught whispering or posting in public:** the villager scolds Pip and walks Pip home to the
  back yard. That villager starts to doubt Pip's last lie. The day carries on; there is no restart.
- **Seen in Crump's grounds:** Crump shouts and Pip is chased out of the front gate. He watches the
  gate for the rest of the block, so Pip has to use another way in. *(This is a new rule: v0.9
  treats all sightings alike.)*
- **A missed timed hint** comes back the next day at the same time, and the notebook remembers
  when.

## 10. Making the icons readable

1. **Three families, three shapes, three colours**, the same in the game and on this map:
   - meetings are orange circles (a speech bubble);
   - hints are yellow diamonds (an eye, an ear or a hand, for watch, hear or pick up);
   - poster spots are red squares (a pin).
2. **One new icon at a time.** The first morning introduces each in order, in a safe place: hear
   at M1, pick up H1, post at P2, then whisper. Each first time comes with one line in Pip's
   handwriting, for example *"I could hide here and listen…"*.
3. **Word labels until learned.** A lie's doodle card shows its picture plus one word ("HAUNTED")
   for the first two uses.
4. **Crump's reasons are drawn in Pip's notebook:** coins, a top hat and a house, with the lies
   that break each one drawn underneath, greyed out until found.
5. **Test it.** Three first-time players say what each icon means, with no help. Any icon fewer
   than two of them get right is redrawn. Add this to METRICS as a gate.

## 11. Numbers

| Rule | Value |
|---|---|
| Map size | 68 × 56 m. The current one is about 14 × 11 m. |
| The green to any place | ≤ 12 s walking (2.4 m/s) |
| Pip's yard to the manor, by the north lane and the orchard gap | about 48 m: 20 s walking, 35 s sneaking |
| A day block | 150 s (day length 600 s) |
| Sight | 7 m and 130° walking; 4 m when Pip sneaks. Unchanged. |
| Hearing a conversation | 3.5 m (the `ClueSource` radius). Hiding spots sit 2.6–3.2 m from talkers. |
| Seen while posting | 6 m (`EvidenceSpot.seenWithin`) |

## 12. What changes in code once this is approved

- `SliceVillage.cs`: the routines in section 5. There are now two manor spots (the terrace and the
  front steps), and a bakery-door spot for Juno.
- `SliceBuilder.cs`: build the new layout from this map. That means the districts, the back-lane
  ring with its gaps, the hiding spots, three `EvidenceSpot`s instead of one noticeboard, and the
  manor's private-ground trigger.
- New: being seen in the private grounds gets Pip shooed out rather than caught.
- New: a sound tell for each meeting.
- New: first-time icon captions and word labels.
- Tests:
  - an EditMode check that each poster spot is quiet in the blocks section 6 says;
  - a check that each hiding spot is within 3.5 m of its talkers and behind cover;
  - the existing day test rewritten for the new map.

## 13. Open questions

- **Size.** The map is about 5× bigger than now. That is more to build and more walking. Is that
  right? Distances are kept so that no place is more than 12 s from the green.
- **Remembering the schedule.** One idea: Pip's notebook fills in *who was where, when* as Pip
  sees it, so the knowledge Pip gains is the progression. Other games have schedule notebooks, so
  ours must stay Pip's own doodled diary. Decide whether we want it.
- **Getting shooed out of the manor** is softer than being caught. Too forgiving?
