# Things a human must do or decide

Written by Claude on 25 Nov 2026 after the first build. Tick items as you do them.

- [ ] **Everyone** — install Unity **6000.4.2f1** and open the project with it (the project was upgraded).
- [ ] **Bünyamin** — push `feature/ai-build` and open a pull request when the team agrees (the agent did not push).
- [ ] **Everyone** — play the whole game once from Scene_MainMenu and note what feels wrong (Docs/AI/PLAYTEST_CHECKLIST.md).
- [ ] **Nisanur** — audio: no sound files yet. Slots that play a clip when one is assigned:
      MetalPiece.impactClip (PF_Scrap), PowerCell.pickupClip (PF_PowerCell), PressurePlate.clickClip (PF_PressurePlate),
      Door.openClip (PF_Door), robot motor AudioSource on PF_Robot, ambience AudioSource on GameSystems in Scene_Game.
      Footstep sounds: add a clip + AudioSource to PF_Player if wanted (sound events already work without audio).
      Record every source and licence in the asset table and in MainMenu credits.
- [ ] **Özge** — check the room layouts in Scene_Game (numbers are in LevelBuilder.cs and GAME_SPEC §11) and the
      balance values in Assets/_Project/Resources/SO_GameTuning.asset after the first playtest.
      Decide whether to keep generating the scene from LevelBuilder.cs or to edit Scene_Game by hand from now on
      (re-running the builder overwrites hand edits).
- [ ] **Berk** — review RobotStateMachine.cs / RobotBrain.cs against the GDD; the eye "yellow" colour is also used
      for ReturnToPatrol (the GDD only names blue/yellow/red).
- [ ] **Nisanur** — the HUD and menus use plain uGUI Text built in code (UIFactory.cs); restyle or replace with
      designed prefabs if you want.
- [ ] **Team** — prompt log: this build was done in one Claude conversation; add it to the Prompt Log sheet
      (prompts are listed in Docs/AI/PromptLog_ClaudeChat_2026-11-25.md).
- [ ] **Optional (Claude Code)** — CLAUDE.md and Docs/AI are in the repo, but the `.claude/` folder (skills, prompt-log
      hook) and `.mcp.json` could not be written remotely. If the team wants to continue with Claude Code, run
      `setup/setup_windows.ps1` from Clink_ClaudeKit.zip once (it copies them in and adds MCP for Unity).
- [ ] **Optional** — delete Assets/_Project/Editor/AgentBridge (the agent's editor helper) when no AI agent needs it.
