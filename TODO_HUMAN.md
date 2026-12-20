# Things a human must do or decide

Written by Claude on 25 Nov 2026 after the first build. Tick items as you do them.

- [ ] **Everyone** — install Unity **6000.4.2f1** and open the project with it (the project was upgraded).
- [ ] **Team** — review the pull request for `feature/ai-build` (pushed by the agent on 25 Nov) before merging into main.
- [ ] **Everyone** — play the whole game once from Scene_MainMenu and note what feels wrong (Docs/AI/PLAYTEST_CHECKLIST.md).
- [ ] **Nisanur** — audio: placeholder sounds now exist and play (Assets/_Project/Audio/SFX, made by Tools/make_sfx.py:
      scrap impact, 3 footsteps, door slide, plate click, cell pickup, robot motor loop, lab ambience, capture alarm).
      Listen to them in game; replace any with Freesound CC0 / ElevenLabs sounds by dropping a file with the same
      name into Audio/SFX (or re-assign on the prefab). Record every replaced sound and its licence in the asset table
      and in the MainMenu credits text.
- [ ] **Özge** — check the room layouts in Scene_Game (numbers are in LevelBuilder.cs and GAME_SPEC §11) and the
      balance values in Assets/_Project/Resources/SO_GameTuning.asset after the first playtest.
      Decide whether to keep generating the scene from LevelBuilder.cs or to edit Scene_Game by hand from now on
      (re-running the builder overwrites hand edits).
- [ ] **Berk** — review RobotStateMachine.cs / RobotBrain.cs against the GDD; the eye "yellow" colour is also used
      for ReturnToPatrol (the GDD only names blue/yellow/red).
- [ ] **Nisanur** — the HUD and menus use plain uGUI Text built in code (UIFactory.cs); restyle or replace with
      designed prefabs if you want.
- [x] Prompt log: this session's prompts were added to the Prompt Log sheet (rows of 25.11.2026).
- [ ] **Optional (Claude Code)** — CLAUDE.md and Docs/AI are in the repo, but the `.claude/` folder (skills, prompt-log
      hook) and `.mcp.json` could not be written remotely. If the team wants to continue with Claude Code, run
      `setup/setup_windows.ps1` from Clink_ClaudeKit.zip once (it copies them in and adds MCP for Unity).
- [ ] **Optional** — delete Assets/_Project/Editor/AgentBridge (the agent's editor helper) when no AI agent needs it.
- [ ] **Everyone** (19 Dec) — play with the new robot hunch (purple ring). Is it fair and readable? The numbers to tune
      are `hunchWait` and `useHunches` in SO_GameTuning, and the 1.5–12 m limits in `HunchFeatures.cs`.
- [ ] **Team** (19 Dec) — for the report (section 2 and A7): use `Docs/AI/AI_FEATURE.md`; repeat the timing in the
      Windows build on a lab PC with the F1 overlay (press F1 in a development build).
- [ ] **Optional** (19 Dec) — the hunch model learned from a bot. Record real playtests with the
      `HunchDataCollection` approach (or a recorder in a development build) and re-run `Tools/hunch/train_hunch.py`.
- [x] **Yusuf** (19 Dec) — add your row (student no, GitHub, role) to the README team table.
