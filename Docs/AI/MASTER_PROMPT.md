# Prompts for building Clink with Claude Code

Paste these into Claude Code, started from the Unity project folder (the one that contains `Assets/`),
with the Unity Editor open and **Window → MCP for Unity** showing the server as connected.
Every prompt you send is logged automatically to `Docs/AI/PromptLog_ClaudeCode.md`.

---

## A. Master prompt — whole game, one run

```text
You are the build agent for our Unity game Clink. Build the full playable game described in
Docs/AI/GAME_SPEC.md by working through every phase of Docs/AI/BUILD_PLAN.md, in order, P0 to P8.

Before you start:
1. Read CLAUDE.md, Docs/AI/GAME_SPEC.md and Docs/AI/BUILD_PLAN.md completely.
2. Load the unity-mcp-skill skill. Use the other unity-* skills when a phase touches their topic
   (navigation, input, state machines, NPC behaviour, level design, UI, audio, testing, physics).
3. Check the Unity connection: read mcpforunity://editor/state and mcpforunity://project/info and tell me
   the Unity version, render pipeline and installed packages. If UnityMCP is not connected, stop and tell me.
4. Run `git status`. If there are uncommitted changes, stop and list them instead of continuing.

For each phase:
a. Mark it [~] in BUILD_PLAN.md and create its branch from the previous phase's branch.
b. Plan the phase in at most 10 bullet points, then do the steps using the MCP tools.
   Discover real asset names before using them; never invent Laboratory_Pack or RobotSphere prefab names.
c. After each script change: wait for compilation, read the console, fix every error before going on.
d. Run every acceptance check of the phase for real (tests, short Play-mode run, screenshots).
   Tick a check only if it passed. If a check fails, fix and re-run it up to 3 times; if it still fails,
   mark the phase [!], explain why in TODO_HUMAN.md, and continue with the next phase only if it does
   not depend on the failed part.
e. Save scenes, commit with "P<N>: <summary> (card #<n>)", and append a Progress log entry
   (date, branch, commit hash, checks with results, placeholders left, what the owner should look at).

Rules you must keep the whole time:
- Never edit anything inside Assets/Laboratory_Pack or Assets/RobotSphere; use prefab variants.
- All values from SO_GameTuning; class names as in GAME_SPEC §10; the AI-assisted header on every script.
- No runtime AI/LLM/API, no keys, no extra features beyond GAME_SPEC §9 until all must-haves pass.
- Leave audio clips empty unless they already exist in Assets/_Project/Audio; list what is missing.
- Do not push, merge or open pull requests.
- Prefer small, verifiable steps over large untested ones. Use batch_execute for groups of scene edits.

When all phases are done (or blocked), finish with a report: a table of phases with status, the final
test summary, the list from TODO_HUMAN.md, and the 5 things a human should playtest first.
```

---

## B. One phase at a time (recommended for the team)

Each owner runs their own phase from their own Claude Code account, so the commit history and the
prompt log show who did what. Shortest form: type `/clink-phase <N>` (the project skill in
`.claude/skills/clink-phase`). Or paste this and replace `<N>`:

```text
Read CLAUDE.md, Docs/AI/GAME_SPEC.md and Docs/AI/BUILD_PLAN.md. Load the unity-mcp-skill skill.
Check the UnityMCP connection and git status first.
Then do phase P<N> of BUILD_PLAN.md exactly as written: plan it in a few bullets, build it through the
MCP tools, run every acceptance check for real, fix failures, save scenes, commit on the phase branch,
and add the Progress log entry. Stop after P<N> and report what passed, what is placeholder and what I
should check by hand in Unity.
```

---

## C. Resume after a break or a crash

```text
Read CLAUDE.md and Docs/AI/BUILD_PLAN.md (especially the Progress log and the [~] / [!] markers),
check git status and the UnityMCP connection, then continue from the first phase that is not [x].
Re-run that phase's acceptance checks before adding anything new.
```

---

## D. Short follow-ups that work well

- `Take a top-down screenshot of Room <n> and tell me if it matches the layout in GAME_SPEC §6.`
- `Run all tests and show me only the failures with their cause.`
- `Change <value> in SO_GameTuning to <x>, then re-run the P3 tests.`
- `List everything in TODO_HUMAN.md that is assigned to <name>.`
- `Explain how RobotBrain picks which sound to investigate, pointing to the code.`
