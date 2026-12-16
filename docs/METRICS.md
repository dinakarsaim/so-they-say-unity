# Metrics: the measurements everything is built to

**Status: approved 2026-12-17** (the user: "Approve, keep going"). Applied in v0.9: deeper
crouch and 0.70 m collider, sneak 1.4 m/s, climb/vault for 0.5–1.1 m ledges, villager sight
and hearing (`Game/Awareness.cs`), whisper reach 1.5 m, evidence noticed within 6 m. Level layout, hiding, eavesdropping
and the camera all depend on these numbers, so change them here first and the scene after.
Unity units are metres. "Now" means the current look-test scene.

## The one idea behind the numbers
**Pip is kid-sized, and that's a power.** Grown-ups look over hedges; Pip ducks behind
them. Grown-ups can't fit under the bread table or behind the barrels; Pip can. The world is
built at adult scale with **kid-sized gaps**, so the village feels big and full of hiding
places only Pip can use. It also means being *seen* is fine (Pip is just a kid in the
village); being seen *doing something* (planting evidence, contradicting yourself) is what
gets you caught.

## Characters

| | Now | Target | Why |
|---|---|---|---|
| Pip standing height (tip of hood) | 1.2 | **1.2** | About 60% of an adult: reads instantly as a child |
| Pip eye height | 0.86 | **0.86** | |
| Pip crouched (sneaking) height | ~1.0 (visual shrinks 16%) | **0.72** | **Must change.** At 1.0 Pip can't hide behind a 0.95 hedge. Crouched Pip has to fit under low cover |
| Pip collider | 1.08 tall, r 0.26 | **1.08 standing, 0.70 crouched**, r 0.26 | Lets crouched Pip go under kid-sized gaps |
| Adult body height | Crump 1.9 | **1.70–1.95** | Varied silhouettes |
| Crump with top hat | 2.24 | **2.24** | The tallest thing in a crowd: easy to find |
| Adult eye height | ~1.65 | **1.55–1.75** | Sight checks start here |

## Movement (Pip)

| | Now | Target | Why |
|---|---|---|---|
| Walk | 2.4 m/s | **2.4** | Faster than villagers, so following someone is easy |
| Run | 4.6 m/s | **4.6** | Crosses the slice in under 20 s |
| Sneak | 1.2 m/s | **1.4** | Slightly faster: sneaking shouldn't feel like waiting |
| Jump height | 0.52 (4.8 m/s, gravity 22) | **0.52** | Hops onto steps and low crates |
| Step-up without jumping | 0.3 | **0.3** | Kerbs and doorsteps |
| Climb (new action) | none | **ledges 0.5–1.1** | Fences, walls and crates are climbable shortcuts. Grown-ups can't follow |
| Blocks Pip | | **1.6 and higher** | Garden walls and house walls are real barriers; gates and gaps are the way through |

**Villagers:** stroll 1.2 m/s, hurry 2.2 m/s (going to tell someone). Pip can always keep up.

## The world

| Thing | Now | Target | Rule |
|---|---|---|---|
| Hedges | 0.95 tall | **0.95** | Low cover: hides crouched Pip, not standing Pip |
| Picket fence | 0.85 | **0.85** | See-through: never hides Pip. Climbable |
| Barrels, crates, carts | 0.6–0.9 | **0.75–1.0** | Low cover |
| Kid-sized gaps | none | **0.75 clear height, 0.6 wide** | Under tables, carts and stalls, behind barrel rows: Pip only |
| Garden and manor walls | | **1.8** | Block Pip and sight |
| Doors | 1.95 × 1.05 | **1.95 × 1.05** | |
| Ground-floor window sill | ~0.95 above ground | **0.9–1.0** | Standing Pip is seen from inside; crouched Pip listens unseen |
| House plinth | 0.45 | **0.45** | |

**Rule for builders:** every conversation spot gets at least one hiding place within
listening range (low cover, a kid-sized gap, or a window).

## Senses

| | Target | Notes |
|---|---|---|
| Villager sight | **130° cone, 7 m** (4 m if Pip is sneaking) | Blocked by any cover between the eyes and Pip's head. Only matters when Pip does something suspicious |
| Villager hearing of Pip | **2.4 m** walking, **0.9 m** sneaking, **4 m** running | Hearing makes them turn and look; it never catches Pip by itself |
| Pip hears a conversation (eavesdrop) | **3.5 m** from either talker, any side; **2.5 m** through an open window | Inside the range the doodle bubbles fill in; outside, it's "...". |
| Conversation signpost ("..." over heads) | **visible from 15 m** | So the player can head over: no waiting |
| Whisper | **within 1.5 m**, facing the villager | |
| Villagers chat with each other | **within 4 m** | Same as the Godot rules |
| Evidence noticed | **in sight, within 6 m** | Planted props are big and readable |

## Camera

| Mode | Distance | Pitch | Field of view | Notes |
|---|---|---|---|---|
| Explore (now) | **4.2** (zoom 1.6–8) | 14° | 46° | Focus 0.85 above Pip's feet |
| Talk / whisper | **2.6** | 8° | 40° | Frames Pip and the villager's face |
| Eavesdrop | **5.5** | 22° | 46° | Pulls back to show the talkers and Pip's hiding spot |
| Dawn reveal | scripted | | | Each transformation gets its own shot |

## Scale and time

| | Target | Why |
|---|---|---|
| Slice area | **about 60 × 60 m** walkable | Anywhere to anywhere in under 20 s running |
| Full village | **about 120 × 120 m**, with climbable shortcuts | Still under 40 s running; shortcuts reward knowing the village |
| Town square | **14 × 11 m** (now) | Big enough for a crowd, small enough to see across |
| A day | **10 real minutes** | |
| Dawn sequence | **at most 45 s**, skippable after the first time | Celebrate, then get out of the way |
| Longest wait with nothing to do | **under 30 s** | Section 5 of DESIGN.md |

## Changes these numbers require in the current scene
1. **Deeper crouch:** Pip's visual crouch from 16% to about 40%, and the collider shrinks
   to 0.70 while sneaking (with a check before standing up under something).
2. **Sneak speed** 1.2 → 1.4.
3. A **climb** action for ledges 0.5–1.1 m.
4. Kid-sized gaps and a tea-stall cart in the square when the slice area is laid out.
