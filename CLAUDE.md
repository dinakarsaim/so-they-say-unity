# CLAUDE.md: So They Say (Unity)

A cosy, cheeky third-person mischief game. You play Pip, a 10-year-old who sneaks round a
village, eavesdrops and whispers lies; whatever most of the village believes comes true
at dawn. The goal is to drive out Mr Crump, the landlord who doubled the rent on Nana
Pell's bakery.

**Start every session by reading [docs/STATUS.md](docs/STATUS.md)**: where things stand and
what to do next. Then read only what the task needs:

| Doc | Read it for |
|---|---|
| [docs/STATUS.md](docs/STATUS.md) | Current state, the roadmap, the next step, open questions |
| [docs/DESIGN.md](docs/DESIGN.md) | The game: story, pillars, verbs, core loop, systems, cast, look |
| [docs/DECISIONS.md](docs/DECISIONS.md) | Decisions already made and why. Don't reopen them without a reason |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Code layout, conventions, how the generated scene works, the Godot porting map |
| [CHANGELOG.md](CHANGELOG.md) | What changed in each version |
| [docs/REVIEW-2026-12-16.md](docs/REVIEW-2026-12-16.md) | Player-appeal review behind design v1.4: problems, alternatives, reasoning |

## The bar: a commercial game players want
The user is betting on this game to make money; it is not a hobby project. **Every
feature, change and piece of content is judged by whether players would want it**: does
it pull them in, make them laugh, make them want one more day, make a clip worth sharing?
- Before adding anything, ask: what does the player see, feel or get from this, and how
  fast?
- Critique honestly. If something in the design or a request would hurt player appeal,
  say so and propose a better alternative, rather than quietly building it.
- Prefer what sells and what's cheap to make well over what's clever under the hood.
- **Our own game, not a copy.** Successful games (Goose, Little Kitty, Peak, Hitman…) are
  references for lessons, never templates. Don't lift their features; solve the same
  problem through our own mechanic, belief that becomes reality (Pip's doodles, the
  village gossiping about Pip, lies that stay true). If an idea would fit any mischief
  game unchanged, find the version only So They Say could have.

## Keeping this handoff working
Context runs out; these files are the memory. **Before ending a chunk of work** (and
before context gets tight):
1. Update **docs/STATUS.md**: what's done, what's in progress (with the exact next step),
   anything half-finished or unverified.
2. Add any new decision to **docs/DECISIONS.md** (date, decision, why).
3. Add user-visible changes to **CHANGELOG.md**.
4. Keep this file short; detail belongs in docs/.

## The user and how to work with them
- **Git only through the terminal** (`git` CLI). Never connect Claude or this machine to
  GitHub through a connector, app or OAuth. `gh` is not installed. The token for pushing is
  in the macOS keychain.
- **Commit and push only when the user asks.** Commits end with the attribution line the
  session gives. Repo-local `user.name` is "So They Say".
- **Art budget is $0**: generated blockouts, free/CC0 assets, and the user's own Blender
  work. No paid assets.
- **Machine:** MacBook Air M1, 8 GB RAM, macOS 26. Keep scenes small and the editor lean.
- The user isn't a Unity expert: explain choices in plain words and recommend one option.

## Project facts
- **Engine:** Unity **6.7 LTS (6000.7.0f1)**, URP, new Input System only.
- **Repo:** https://github.com/dinakarsaim/so-they-say-unity (private, `main`), cloned at
  `~/Documents/SoTheySay-Unity`. Git LFS covers images, models and audio (`.gitattributes`).
- **Reference (Godot prototype, v0.6):** https://github.com/dinakarsaim/so-they-say, cloned
  at `~/Documents/SoTheySay-history`. It holds the **tested gossip rules**
  (`scripts/sim/`, about 1,600 lines of GDScript, 92 tests) to port to C#. Read it, don't
  build on it. `~/Documents/SoTheySay` is an older unpacked copy of it; ignore it.
- **Tools installed:** Unity Hub, Blender 5.3.1 (`/Applications/Blender.app`), Git LFS 3.7.
  No system .NET SDK; Unity bundles one (see "Compile check without Unity" below).

## Commands
The editor binary:
`/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity`

- **Build the look-test scene and render screenshots** (Unity must be closed: one editor per
  project):
  ```bash
  /Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity -batchmode \
    -projectPath ~/Documents/SoTheySay-Unity \
    -executeMethod SoTheySay.EditorTools.LookTestBuilder.BuildAndCapture -logFile ~/Documents/SoTheySay-Unity/Logs/batch.log
  ```
  Takes 1–2 minutes. Screenshots land in `Captures/` (git-ignored). Then check `Logs/batch.log` for
  `error CS`, `Exception` and `[LookTest]`, and **look at the PNGs** to judge changes.
- **Screenshots only:** `-executeMethod SoTheySay.EditorTools.LookTestBuilder.CaptureOnly`.
- **Build the slice scene** (the game so far) and render stills to `Captures/Slice/`:
  `-executeMethod SoTheySay.EditorTools.SliceBuilder.BuildAndCapture` (same form as above).
  Rebuild it after changing any builder, character or doodle code.
- **Tests** (edit mode, about 1–2 minutes; Unity must be closed):
  ```bash
  /Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity -batchmode \
    -projectPath ~/Documents/SoTheySay-Unity -runTests -testPlatform EditMode \
    -testResults <scratchpad>/results.xml -logFile <scratchpad>/test.log
  ```
  Exit code 0 means all passed. Read failures and test notes from the `test-case` elements
  of the results XML (`result`, `failure/message`, `output`). Add `-testFilter <name>` to run
  one test. **After changing any number in `Gossip/Tuning.cs`, run the tests and read the
  `BalanceReport` output.**
- **Play-mode tests** (the slice actually playing, about 1 minute): the same command with
  `-testPlatform PlayMode`. They load `Slice`, play a day at speed, drive the keyboard, and
  save `Captures/Slice/play_*.png`: **look at them**. `[SliceTest]` lines in the log show how
  far the rumour got.

- **Batch runs while the user's editor is open:** Unity won't open a project twice, so clone it
  into the scratchpad (APFS clone, near-instant, no extra disk): `cp -cR` the `Assets`,
  `Packages`, `ProjectSettings` and `Library` folders. Run the build or tests with
  `-projectPath <clone>`, and drop `-nographics` when capturing stills. Copy the builder's output
  back: `GeneratedSlice/`, `Scenes/Slice.unity`, and the `.meta` of any new script, so scene
  references keep their GUIDs. Captures go too.
- **Compile check without Unity:** a scratch `.csproj` (net10.0) can compile
  `Assets/SoTheySay/Scripts/**/*.cs` against `Unity.app/Contents/Resources/Scripting/Managed/UnityEngine/*.dll`
  and `Library/ScriptAssemblies/Unity.*.dll`, using Unity's bundled
  `Contents/Resources/Scripting/DotNetSdk/dotnet`. It takes seconds and catches errors before a
  batch run.

## Gotchas found so far
- The first `Camera.Render()` in batch mode can show scrambled material colours; render a
  throwaway warm-up frame first (`LookTestShots` does).
- SSAO is turned **off** in `Assets/Settings/PC_Renderer.asset`: its noise looked like grain
  on the soft shapes. MSAA is 4× in `PC_RPAsset.asset`.
- `Assets/SoTheySay/Generated/` and `GeneratedSlice/` are **deleted and rebuilt** by their
  builders. Never hand-edit them; change the builder scripts instead.
- Play-mode tests check the rules and the controls, but not how it *feels*: camera, pacing,
  readability and fun are only judged when the user presses Play.
- Batch play-mode frames are very fast: a `CharacterController` with the default
  `minMoveDistance` never lands. Keep it at 0 (PipController sets it).
- A screenshot from a moved camera needs a frame first so the doodle cards turn to face it
  (`SliceDayTests.ShotFrom`).
- `StaticEditorFlags.OccluderStatic`/`OccludeeStatic` are obsolete in 6000.7; don't use them.
