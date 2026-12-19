# CLAUDE.md — Clink (team Clinkers)

You are working inside the Unity project for **Clink**, a first-person stealth-puzzle game made by the
four-person student team **Clinkers** for the course *Game Studio: AI in Game Development*.
You control the open Unity Editor through the **MCP for Unity** server (`UnityMCP`, CoplayDev, v10.3.0).

Read these before doing anything substantial:

| File | What it is |
|---|---|
| `Docs/AI/GAME_SPEC.md` | The game, condensed from our GDD. Every number, state and rule. **Source of truth.** |
| `Docs/AI/BUILD_PLAN.md` | The build split into phases P0–P8, each with owner, steps and acceptance checks. Progress is tracked here. |
| `Docs/AI/MASTER_PROMPT.md` | The prompts the team uses to start work. |
| `.claude/skills/unity-mcp-skill/` | How to drive Unity through MCP. Load it before your first Unity tool call. |

## Project facts (verified from the repository)

- Unity **6000.4.2f1** (upgraded from 6000.0.25f1 on 25 Nov 2026, team decision), 3D, URP with a Global Volume.
- Packages: AI Navigation (NavMeshSurface / NavMeshAgent), Input System, uGUI, Test Framework. UI is built with uGUI `Text` in code
  (no TextMeshPro setup needed). MCP for Unity (`com.coplaydev.unity-mcp`) is added only if you run Docs/AI/setup.
- Third-party content, **never edit files inside these folders**:
  - `Assets/Laboratory_Pack/` — modular lab rooms, corridors, hatch doors, props.
  - `Assets/RobotSphere/` — "Robot Sphere" by Razgrizzz Demon, the robot model.
  When a change is needed, make a **prefab variant** inside `Assets/_Project/Prefabs/`.
  (Exception already made: the 6000.4 upgrade re-saved Laboratory_Pack materials automatically, 25 Nov 2026.)
- Our own work lives only under `Assets/_Project/`:
  ```
  Assets/_Project/
    Scripts/   Core/ Player/ Robot/ Sound/ Puzzle/ UI/   (+ Tests/EditMode, Tests/PlayMode)
    Prefabs/   PF_* prefabs and prefab variants
    Scenes/    Scene_MainMenu, Scene_Game
    Art/       Models/ Materials/ Textures/ Icons/
    Audio/     SFX/ Music/
    Settings/  ScriptableObjects, input actions, URP settings
  ```
- Runtime AI (changed 19 Dec 2026 for the final project guide): one **local** neural network, the robot hunch
  (`Assets/_Project/Resources/AI/robot_hunch.onnx`, run with Sentis, see `Docs/AI/AI_FEATURE.md`).
  Still **no external API, no cloud LLM and no API keys**.

## Conventions

- Classes / methods `PascalCase`, fields `camelCase`, private serialized fields `[SerializeField] private float walkSpeed`.
- Prefabs start with `PF_`, scenes with `Scene_`, ScriptableObject assets with `SO_`, materials with `M_`.
- Namespaces: `Clink.Core`, `Clink.Player`, `Clink.Robot`, `Clink.Sound`, `Clink.Puzzle`, `Clink.UI`.
- One assembly definition for runtime (`Clink.Runtime`) and one per test folder, so tests can reference it.
- **Every script you create or substantially change starts with this header** (course disclosure rule):
  ```csharp
  // AI-assisted: Claude Code (Anthropic), <YYYY-MM-DD>. Reviewed by: <owner from BUILD_PLAN>.
  ```
- All tuning values come from `SO_GameTuning` (a `GameTuning` ScriptableObject) or Inspector fields,
  never hard-coded. Initial values are in `GAME_SPEC.md` §4.
- Keep logic testable: put decision logic (robot FSM transitions, sound-radius checks, throw velocity)
  in plain C# classes, and keep MonoBehaviours thin.
- Use the new Input System (an `.inputactions` asset in `Settings/`), not `UnityEngine.Input`.

## What already exists (built 25 Nov 2026)

- Runtime code in `Assets/_Project/Scripts` (assembly `Clink.Runtime`), tests in `Scripts/Tests` (27 EditMode/PlayMode tests
  plus a full run-through of Scene_Game).
- **Generated content.** `Clink > Setup Project` (ProjectSetup.cs) makes tags/layers, `SO_GameTuning`, materials and the
  PF_* prefabs. `Clink > Build Scene_Game` (LevelBuilder.cs) rebuilds the three rooms, gameplay objects, lights and NavMesh
  from the numbers in LevelBuilder.cs, and creates Scene_MainMenu and the build list. Change layouts there and rebuild,
  or switch to editing Scene_Game by hand (then stop re-running the builder, it overwrites the scene).
- `Assets/_Project/Editor/AgentBridge` is an editor-only helper the build agent used to drive Unity through files
  (`<project>/AgentBridge/`, git-ignored). Since 19 Dec 2026 it is **off by default**: switch it on per PC with
  *Clink > Agent Bridge > Enable on this PC*. It only invokes `Clink.*` code and keeps paths inside the project
  (see `Docs/SECURITY_REVIEW.md`). Delete it if unwanted.
- `Assets/Scenes/SampleScene` is the team's earlier WIP scene, kept untouched and not in the build.

## How to work with Unity (MCP loop)

1. Read `mcpforunity://editor/state` and only act when `ready_for_tools` is true and nothing is compiling.
2. Before building anything, **discover what exists**: `find_gameobjects`, `manage_asset` search, `manage_scene`
   read. Never guess prefab names from `Laboratory_Pack` or `RobotSphere`; look them up and record them in
   `Docs/AI/ASSET_INVENTORY.md`.
3. Write scripts with `create_script` / `script_apply_edits`, wait for compilation, then
   `read_console(types=["error"])`. **Zero compile errors before moving on.**
4. Use `batch_execute` for groups of scene edits (max 25 per batch).
5. Verify: EditMode/PlayMode tests with `run_tests`, a short Play-mode run
   (`manage_editor` play → wait → `read_console` → stop), and a screenshot with
   `manage_camera(action="screenshot", include_image=True, max_resolution=512)` for anything visual.
6. Save the scene (`manage_scene` save) after scene edits.
7. When the API is unclear, trust in this order: `unity_reflect` (live API) > project code > `unity_docs` > skill notes.
   The `unity-*` reference skills describe Unity 6.3; this project is 6.0, so check with `unity_reflect` when unsure.

## Git

- Work on a feature branch, never directly on `main` (team rule: `main` must always open and run).
  Default branch name: `feature/p<N>-<short-name>` per phase, branched from the previous phase.
- Commit at the end of every phase that passes its checks: `P<N>: <summary> (card #<n>)`.
- **Do not push, merge or open PRs** unless the human asks. A teammate reviews and opens the PR.
- Never commit `Library/`, `Temp/`, `Logs/`, `UserSettings/`, builds, or any secret.

## Logging and honesty (course rules)

- Every prompt typed into Claude Code is appended automatically to `Docs/AI/PromptLog_ClaudeCode.md`
  by the hook in `.claude/settings.json`. Do not edit or delete existing log entries.
- At the end of each phase, add a short entry under **Progress log** in `BUILD_PLAN.md`: what was built,
  what was verified, what is still placeholder, what a human must check.
- If something could not be done or verified, say so plainly. Never mark a check as passed without running it.
- Placeholders are fine (grey-box geometry, empty `AudioClip` slots) but must be listed in
  `Docs/AI/TODO_HUMAN.md` so the owner can replace them.

## When blocked

If a phase needs something only a human can provide (an audio file, an asset that is not in the project,
a design decision the spec does not answer), write it to `Docs/AI/TODO_HUMAN.md`, choose the simplest
option consistent with `GAME_SPEC.md`, and continue. Stop and ask only before something destructive
(deleting user content, rewriting git history, editing third-party folders).
