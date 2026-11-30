# Rush

Third-person momentum platformer in Unity 6000.6.8f1 (URP 3D): outrun the goo
wave to the end of the track. Three levels (Level1_Meadow, Level2_Volcano,
Level3_Alien) plus TitleScreen; best times, ghost replay, campaign progress.
Next steps: WebGL build on itch, then GIF/README/CREDITS.

## How we work

- I write the scripts by hand to learn. Claude reviews, explains, and gives
  code as snippets in chat for me to type.
- Claude edits project files only when I explicitly ask ("pode você mesmo
  fazer"). When it does, it adds **no comments** to the code: my files are
  comment-free. Teaching comments (`// C#:` for syntax, `// Game:` for the role
  in the game) belong only in snippets shown in chat.
- In reviews, never ask for comments or doc comments.
- Never touch `Library/`, `Temp/`, `Logs/`, `UserSettings/` or `.meta` files.
  Never hand-edit `.unity`, `.prefab` or `.asset` files: give me the Editor
  steps (or use the Editor menu builders below). Never delete without asking.
- Commit or push only when I ask.
- Reply in Portuguese (pt-BR). Code and identifiers in English.

## Code layout (`Assets/_Project/Scripts`)

| asmdef | Folder | References | Contents |
|---|---|---|---|
| Rush.Core | Core/ | none, noEngineReferences | CoyoteTimer, InputBuffer, DashMeter, CollapseWave, GhostRecording/Sample/Interpolation, RunRecord, CampaignProgress |
| Rush.Movement | Movement/ | Core, Input System | PlayerController, state machine (Grounded/Air/Dash/Dive states), MovementSettings (ScriptableObject), LandingQuality, RushControls |
| Rush.Race | Race/ | Core, Movement, Input System | CollapseRun (wave chase), CollapseGrid/Piece, LevelFlow, LevelSequence, RunEnd, storage, Track* (layout, path, segments, builder), TerrainShaper, VegetationScatter |
| Rush.Replay | Replay/ | Core, Movement, Race | GhostRecorder, GhostPlayer, GhostStorage |
| Rush.Presentation | Presentation/ | all + Cinemachine, TMP, UGUI, URP | HUD, result screen, pause, title menu, audio, animation, camera feel, VFX |
| Rush.Editor | Editor/ (Editor only) | all + URP, TMP, UGUI | Level builders and setup menus under "Rush > Levels > ..." (they rebuild objects and reset manual tweaks) |

- Tests: `Assets/_Project/Tests/EditMode` (Rush.Tests), Unity Test
  Framework 1.8.
- Data: `Assets/_Project/Data/PlayerMovement.asset` (MovementSettings),
  per-level folders (Meadow, Volcano, Alien, Terrains).
- Dependencies point inward. Only Rush.Core is pure C#.
- `Find`/`FindAnyObjectByType` are fine in Rush.Editor; flag them in runtime
  code.
- Private fields are camelCase without underscore.
- Input System only. Cinemachine 3+ API (`Unity.Cinemachine`).

## Balance

Systems and where their numbers live:

- **Movement feel**: `MovementSettings` fields (speed, acceleration, jump
  height, gravity, coyote time, jump buffer, slope speed, dive, perfect landing
  window and boost, hard landing) in `PlayerMovement.asset`.
- **Dash meter**: `MovementSettings` dash fields (fill by speed, per second, on
  perfect landing; drain when slow or on hard landing), `Core/DashMeter.cs`.
- **Wave chase**: `CollapseRun` serialized fields per level scene
  (`waveStartPosition`, `waveStartSpeed`, `waveAcceleration`, `waveMaxSpeed`,
  `killHeight`), `Core/CollapseWave.cs`. The question is always: can a good
  player escape, and does an average player feel chased but not hopeless?
- **Records**: best time per level, ghost.

A "level" in this game is a **track**: built from `TrackLayout`/`TrackSegment`
by the level builders in Rush.Editor, with terrain and vegetation scatter.
Design docs, balance and performance reports go in `Docs/` at the project root
(outside `Assets/`), created only when needed.

Map of tasks: https://claude.ai/artifact/44hxoQKwgeqBWFEJ8brVZw. Screens
sketch: https://claude.ai/artifact/7b8sxnBwZ1KMNKvripEZ7p.

## Performance budgets

Not set yet. `/perf-profile` reports them as NÃO AVALIADO until I fill them in.

- Target frame rate (PC Editor and WebGL build): not set
- Draw calls per level: not set
- Likely hotspots: terrain and vegetation scatter (draw calls), CollapseGrid
  pieces, ghost recording size over a long run, audio loops, WebGL limits.

## Claude Code setup

`.claude/` holds a lean subset adapted from Claude Code Game Studios (MIT, see
`.claude/NOTICE.md`). Everything is read-only:

- Agents: `unity-specialist`, `systems-designer`, `level-designer`.
- Skills: `/unity-review [file|folder]` (empty = uncommitted changes),
  `/balance-check <system>`, `/design-review <doc> [--full]`,
  `/perf-profile <system|full>`.
