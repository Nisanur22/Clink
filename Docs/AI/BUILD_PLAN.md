# Clink — Build Plan (P0–P8)

Each phase maps to cards on our GitHub task board (github.com/users/Nisanur22/projects/3).
The **owner** is the teammate who runs that phase's prompt, reviews the result in Unity and commits it.
A phase is done only when **every acceptance check is ticked after actually running it**.

Status keys: `[ ]` not started · `[~]` in progress · `[x]` done and verified · `[!]` blocked (see TODO_HUMAN.md)

---

## P0 · Project setup and discovery — card #1 · owner **Nisanur**
Branch `feature/p0-setup`

Steps
1. Read editor state and `mcpforunity://project/info`. Confirm Unity 6000.0.x, URP, AI Navigation, Input System,
   TextMeshPro. Set *Active Input Handling* to **Input System Package (New)** if it is not already New or Both.
2. Add `com.unity.probuilder` and make sure `com.unity.test-framework` is present (`manage_packages`).
3. Create the `Assets/_Project/` folder tree from CLAUDE.md, plus `Scripts/Tests/EditMode` and `Scripts/Tests/PlayMode`.
4. Assembly definitions: `Clink.Runtime` (Scripts/, references Unity.AI.Navigation, Unity.InputSystem,
   Unity.TextMeshPro), `Clink.Tests.EditMode`, `Clink.Tests.PlayMode`.
5. Move the current SampleScene to `Assets/_Project/Scenes/Scene_Game.unity` (move, do not duplicate). Create
   `Scene_MainMenu`. Build settings order: MainMenu, Game.
6. Tags: `Player`, `Robot`, `Scrap`, `PowerCell`. Layers: `Player`, `Robot`, `Interactable`.
7. **Inventory**: list every prefab in `Laboratory_Pack/` and `RobotSphere/` (name, path, rough size from
   its renderer bounds) into `Docs/AI/ASSET_INVENTORY.md`, grouped: floors, walls, wall-with-doorway,
   corridor pieces, hatch doors, ceilings, lights, benches, storage units, other props, robot.
8. Check `.gitignore` excludes Library, Temp, Logs, UserSettings, Build(s).

Acceptance checks
- [ ] Zero console errors after a refresh.
- [ ] Both scenes exist and are in build settings; `Scene_Game` opens.
- [ ] `ASSET_INVENTORY.md` lists the robot prefab and at least the floor, wall, doorway and door pieces.
- [ ] No file inside `Laboratory_Pack/` or `RobotSphere/` changed (`git status` shows none).

---

## P1 · Core: tuning, sound bus, player — cards #2 (Bünyamin) and #3 (Berk)
Branch `feature/p1-core`

Steps
1. `GameTuning` ScriptableObject + `SO_GameTuning` asset with every value from GAME_SPEC §4.
2. `SoundEventBus` (static C# event or ScriptableObject channel) and `SoundEvent` struct; `SoundType` enum
   (Footstep, ScrapImpact, CellPickup, PlateClick). Pure helper `SoundMath.CanHear(listenerPos, evt)`.
3. Input actions asset `Settings/ClinkInput.inputactions` with the `Player` map from GAME_SPEC §3 and a
   generated C# class.
4. `PlayerController`: CharacterController, mouse look (clamped pitch), walk/sneak speeds from tuning,
   footstep sound events every stepInterval while walking (none while sneaking or standing).
5. `PlayerInteractor`: raycast for `IInteractable`, exposes the current prompt text, E calls `Interact()`.
6. `PF_Player` prefab (capsule + camera at eye height ~1.6 m), placed at a temporary spawn in `Scene_Game`
   on a simple floor so it can be tested before rooms exist.

Acceptance checks
- [ ] EditMode tests pass: `CanHear` inside/outside radius; sneak radius 0 never heard; tuning asset values equal GAME_SPEC.
- [ ] PlayMode test: moving the player for 2 s at walk speed raises ≥ 1 Footstep event; at sneak speed raises 0.
- [ ] Play mode for 5 s: no errors in console.

---

## P2 · Scrap and Room 1 — cards #4 (Bünyamin) and #6 (Özge)
Branch `feature/p2-scrap-room1`

Steps
1. `MetalPiece` (`PF_Scrap`, ProBuilder shape, Rigidbody, IInteractable): pickup → inventory (max 3);
   first collision after a throw → one ScrapImpact event (radius 10) at the contact point; can be picked up again.
2. `ScrapThrower` on the player: left click throws from the camera, arc velocity per GAME_SPEC §5,
   cooldown 0.5 s, does nothing at 0 scraps. Optional: LineRenderer arc preview while holding aim.
3. Room 1 "Supply Room" from `Laboratory_Pack` pieces listed in `ASSET_INVENTORY.md`: floor, walls, ceiling,
   lights, a lab bench for cell 1, a row of storage units blocking the direct path, entrance doorway and a
   corridor + hatch door toward Room 2. 3 scraps placed. Parent everything under `Room1`.
4. `NavMeshSurface` on a `Level` root, bake. Mark storage units/benches so they carve or are not walkable.
5. Screenshot from above (`batch="surround"` or a top-down view) to check the layout.

Acceptance checks
- [ ] EditMode test: computed throw velocity lands within ±1 m of target on flat ground for 4 m and 12 m.
- [ ] PlayMode test: a thrown scrap raises exactly one ScrapImpact event; inventory never exceeds 3.
- [ ] NavMesh exists in Room 1 and there is a path from the room's patrol area to its entrance.
- [ ] Top-down screenshot saved to `Docs/AI/screens/p2_room1.png` and matches the GAME_SPEC layout.

---

## P3 · Robot: Patrol and Investigate — card #5 · owner **Berk**
Branch `feature/p3-robot-core`

Steps
1. `PF_Robot`: prefab **variant** of the RobotSphere prefab + NavMeshAgent (speed from tuning, radius fitted to
   the model), trigger collider for contact, tag `Robot`, layer `Robot`, a point light for the eye.
2. `RobotStateMachine` (plain C#): states Patrol / Investigate / Capture / ReturnToPatrol, inputs
   (heard sound, arrived, search timer done, stuck, touched player), outputs (target, speed, state). Unit-testable.
3. `RobotBrain` (MonoBehaviour): subscribes to SoundEventBus, filters with `CanHear`, applies reactionDelay,
   picks loudest-then-latest, drives NavMeshAgent, raises `OnStateChanged`.
4. `PatrolRoute` component with waypoint children; Room 1 robot uses a simple loop.

Acceptance checks
- [ ] EditMode tests: every transition in the GAME_SPEC table, including "new sound while investigating retargets"
      and "two sounds at once → loudest wins".
- [ ] PlayMode test: a robot on a NavMesh hears a ScrapImpact 8 m away, enters Investigate after ~0.5 s and its
      destination is within 1 m of the sound; a sound 12 m away (radius 10) is ignored.
- [ ] investigateSpeed < walkSpeed is asserted in a test.

---

## P4 · Robot: Capture, Return, fallbacks + game flow — card #7 (Berk)
Branch `feature/p4-robot-capture`

Steps
1. Capture on trigger contact with `Player` (any state) → `GameManager.PlayerCaught(room)`.
2. ReturnToPatrol to nearest waypoint; fallbacks: `NavMesh.SamplePosition` when no path, stuck timer 3 s.
3. `GameManager` (cells collected/inserted, win, lose, restart R) and `CheckpointManager` (trigger volume at each
   room entrance; snapshot of player position, scrap and cell counts; resets that room's robot).

Acceptance checks
- [ ] EditMode tests: stuck → ReturnToPatrol; investigate timer end → ReturnToPatrol; arrive → Patrol.
- [ ] PlayMode test: robot touching the player teleports the player to the Room 1 checkpoint and resets the robot to Patrol.
- [ ] PlayMode test: a sound inside an unreachable spot sends the robot to the nearest NavMesh point, not stuck forever.

---

## P5 · Pressure plate, door, robot readability, HUD — cards #8 (Bünyamin) and #9 (Nisanur)
Branch `feature/p5-plate-hud`

Steps
1. `PressurePlate` (`PF_PressurePlate`): reacts only to colliders tagged `Robot`; triggerDelay; click event (radius 6);
   tells its linked `Door`. `Door` (`PF_Door`, variant of a Laboratory_Pack hatch door if one exists): open over 1 s,
   stays open 8 s after the robot leaves, then closes. Door carves the NavMesh when closed.
2. `RobotStateVisuals`: eye-light colour per state, world-space ?/! icon (TextMeshPro or sprite, faces camera),
   motor AudioSource pitch per state (clip slot may be empty).
3. HUD (uGUI Canvas + TMP): `Cells x/3`, `Scraps x/3`, interaction prompt. `HUDController` listens to events, no polling of FindObject.

Acceptance checks
- [ ] PlayMode tests: player alone on the plate → door stays closed; robot on the plate ≥ 0.2 s → door opens;
      door closes about 8 s after the robot leaves.
- [ ] PlayMode test: state change Patrol→Investigate changes eye colour blue→yellow and shows "?".
- [ ] Screenshot of the HUD in play mode saved to `Docs/AI/screens/p5_hud.png`.

---

## P6 · Rooms 2 and 3, power cells, exit — card #10 (Özge, Bünyamin)
Branch `feature/p6-rooms`

Steps
1. Room 2 "Test Chamber": robot + patrol, plate linked to a door, cell 2 behind the door, checkpoint at entrance.
2. Room 3 "Archive Hall": narrow aisles of tall storage units, plate + door, cell 3, exit panel, exit door, checkpoint.
3. Corridors with hatch doors between rooms; robots cannot leave their rooms.
4. `PowerCell` (`PF_PowerCell`, green emissive, pickup sound event radius 4), `ExitPanel` (insert cells; 3 → open exit),
   exit trigger → win.
5. ≥ 6 scraps in total, placed so each room is solvable. Re-bake the NavMesh.

Acceptance checks
- [ ] PlayMode test: for each plate, `NavMesh.CalculatePath` from that room's first waypoint to the plate is complete.
- [ ] PlayMode test: giving the player 3 cells and interacting with the exit panel opens the exit door; entering the exit trigger fires win.
- [ ] Top-down screenshots of rooms 2 and 3 saved to `Docs/AI/screens/`.
- [ ] Count check: 3 robots, 3 cells, ≥ 6 scraps, 2 plates, 3 checkpoints in `Scene_Game`.

---

## P7 · Audio hooks, menus, end screen — cards #11 and #13 (Nisanur)
Branch `feature/p7-ui-audio`

Steps
1. `AudioSource` slots on scrap impact, footsteps, robot motor, door, plate, cell pickup, ambience. Use clips from
   `Assets/_Project/Audio/` if they exist; otherwise leave empty and list each missing clip in `TODO_HUMAN.md`.
2. `Scene_MainMenu`: Start, Credits (reads a credits text asset listing Laboratory_Pack, Robot Sphere by Razgrizzz Demon,
   sound credits placeholder), Quit.
3. Pause menu (Esc): Resume, Restart, Main menu; time scale 0 while paused; cursor unlocked.
4. End screen: "You escaped!", completion time, Play again.
5. Should-have: sound-ring effect at scrap impact (expanding transparent ring, 1 s).

Acceptance checks
- [ ] Play mode from `Scene_MainMenu` → Start loads `Scene_Game` with no errors.
- [ ] Esc pauses (timeScale 0) and Resume restores 1.
- [ ] Credits text names both Asset Store packs and their licence.

---

## P8 · Playtest support, balance, build — cards #12 (Özge), #14 and #15 (everyone)
Branch `feature/p8-polish`

Steps
1. Dev overlay toggled with F1 (only in Editor / development builds): robot state, last heard sound, player speed.
2. Run every test. Fix failures.
3. Lighting pass: dim lights, Global Volume (slight bloom so cells and eye lights glow, vignette). Screenshot each room.
4. `manage_build`: Windows development build to `Builds/` (not committed). Record build size and any warnings.
5. Write `Docs/AI/PLAYTEST_CHECKLIST.md` for the humans: what to try in each room and which tuning values to change.

Acceptance checks
- [ ] All EditMode and PlayMode tests pass (paste the summary into the progress log).
- [ ] Windows build completes.
- [ ] Every must-have in GAME_SPEC §9 is present, or listed in TODO_HUMAN.md with the reason.

---

## Progress log

### 25 Nov 2026 · P0–P6 built, P7 partly, P8 partly · branch `feature/ai-build` (local, not pushed)

Done by Claude (Anthropic) driving the Unity Editor on Bünyamin's PC, with his permission. Not done through
Claude Code/MCP: the agent wrote the code, then ran Unity menus, tests and screenshots through a small
editor helper (`Assets/_Project/Editor/AgentBridge`).

- **Unity upgraded 6000.0.25f1 → 6000.4.2f1** (team decision; 6000.0.25f1 also carried a security alert in Hub).
  Everyone must open the project with 6000.4.2f1 from now on.
- P0: folders, tags (Robot, Scrap, PowerCell), layers (Robot, Interactable), `SO_GameTuning`, build list
  (Scene_MainMenu, Scene_Game). SampleScene kept untouched, not in the build.
- Third-party folders: no file was edited by hand or by our scripts. **But the Unity 6000.4 upgrade itself re-saved
  the Laboratory_Pack materials (.mat)** when the editor's URP material-upgrade prompt was accepted; those changes are
  in the first commit. They are Unity's automatic format upgrade, not design changes.
- P1–P5: all scripts from GAME_SPEC §10 written (Clink.Runtime). Prefabs PF_Player, PF_Robot (Robot Sphere scaled
  to 1.3 m, demo script removed, feet snapped to the floor at runtime), PF_Scrap, PF_PowerCell, PF_PressurePlate, PF_Door.
- P6: Scene_Game generated from Laboratory_Pack by `Clink > Build Scene_Game` (layout in GAME_SPEC §11).
- P7: HUD, pause menu, main menu with credits, end screen, sound ring — done. **Audio clips: not done** (slots only).
- P8: dev overlay (F1), lighting + Global Volume, Windows development build (see below). **Playtest: not done.**

Checks run (all for real, results from the Unity Test Runner):
- EditMode 17/17 passed — FSM transitions, loudest/latest sound, stuck timer, capture, hearing radius, sneak = silent,
  tuning asset = GDD values, robot slower than player, throw maths.
- PlayMode 12/12 passed — robot reacts after ~0.5 s and ignores sounds out of range, unreachable sound → nearest
  NavMesh point, footsteps only when walking, one impact sound per throw, max 3 scraps, plate opens door only for the
  robot and closes 8 s after it leaves, capture → checkpoint + robot reset, eye light/? icon, exit panel → win,
  **full run-through of Scene_Game** (pick up + throw scrap, lure robots 2 and 3 onto plates, take 3 cells,
  insert them, leave through the exit, end screen shown, 0 captures) and capture in Room 1 → back to start.
- Scene check: 3 robots, 3 cells, 7 scraps, 2 plates, 3 doors, 3 checkpoints, 1 exit panel; each robot is on the
  NavMesh and has a complete path to its plate.
- Play mode: no errors or exceptions in the console.

What each owner should look at: see TODO_HUMAN.md.

### 25 Nov 2026, evening – playtest fixes (after the user got stuck in Room 2)
- New PlayMode test `WalkabilityTest.PlayerCanWalkTheWholeLevel` walks the player with real CharacterController
  physics (no teleports). It found: Scanner_Base_1 blocking the Room 2 north doorway; Room 3 locker rows too close
  to the closet door. Fixed in `LevelBuilder` (scanner moved to (-3.4, 28.7); locker rows end at z 44.5).
- `Door.holdCenter/holdSize`: a closet door will not close while the player is inside (no soft-lock).
- HUD objective line (`ObjectiveText`, unit tested) + controls hint for the first 20 s; main menu "How to Play".
- Results: EditMode 21/21, PlayMode 13/13; scene rebuilt; Windows build refreshed.
- Turkish team overview of the game logic: `Docs/OYUN_MANTIGI.md`.

### 26 Nov 2026 – UI pass (committed 11 Dec as "jj")
- Chakra Petch (OFL, Google Fonts repo) in `Resources/UI`, menu background rendered from our own Scene_Game,
  menu rows with selection bar, sound ring + "clink" on select, How to play / Credits panels, restyled pause and end
  screens, `MenuUiTest` with screenshots.

### 17 Dec 2026 – Özge: Audio Mixer and sound pack
- `MainMixer` (Music, SFX, Ambience, UI), `SO_AudioGroups`, `SfxPlayer`, menus *Clink > Audio > Route All Sounds To
  Mixer* and *Apply Sound Pack (17 Dec)*; Pixabay + own recording sounds (see README).

### 19 Dec 2026 – full project scan and improvements
- Build tools keep the 17 Dec sound pack and mixer routing (Setup Project / Build Scene_Game call
  `ApplySoundPack.ApplyPrefabs/ApplyGameScene/ApplyMenuScene` and `AudioMixerRouting.RoutePrefabsQuiet/RouteOpenScene`).
  Verified: prefab audio values identical before/after running both tools.
- README "Planned" sounds implemented with our script: robot alert (#5), cell insert / exit unlock (#11), menu music (#15).
- Settings page (main menu + pause): Master/Music/Effects/Ambience sliders on exposed mixer params, mouse
  sensitivity, invert Y; `GameSettings` (PlayerPrefs).
- Door status lamps, pulsing pressure plates, HUD noise line, best time on the end screen.
- Fix: times were written with a decimal comma on Turkish Windows (InvariantCulture now).
- Tests: EditMode 24/24, PlayMode 18/18 (new: SettingsTests, PolishPlayModeTests, settings in MenuUiTest).


### 19 Dec 2026 (night) – bigger map and ambience
- Level grows from 3 to 5 rooms (54 m → 98 m), 7 robots, 5 cells (`GameManager.cellsNeeded`, set by the level builder).
  Exit panel and exit door moved to Room 5.
- Room 4 Server Hall: rack lanes, blinking rack LEDs, metal grates (`NoisyFloor`): walking 7 m, sneaking 4.5 m (normal
  floor: 3 m / silent). Room 5 Reactor Control: glowing reactor core, vault with the cell, `NoiseLever` (vault open 20 s after the playtest,
  17 m clank that pulls both Room 5 robots; checked that Room 4 robots are out of range).
- Ambience: Audio Reverb Zone per room, server fan / reactor hum 3D loops, `AmbientOneShots` (creak, steam, distant
  clank; never on the SoundEventBus), `LightFlicker` corridor and emergency lamps, `LightPulse` reactor, `DangerHeartbeat`.
- HUD: room title card ("Room 4/5 – Server Hall"), vault countdown, grate warning, objectives for rooms 4–5.
- Fix: respawn no longer hands back cells already in the exit panel (would have opened the exit early).
- New sounds by `Tools/make_sfx.py` sections 13–18. The 17 Dec sound pack is unchanged.
- Tests: EditMode 29/29, PlayMode 24/24 (new: ExpansionTests, ExpansionPlayModeTests; FullRunThroughTest and
  WalkabilityTest cover all five rooms).

### 19 Dec 2026 (night) – playtest as a player
- New `PlayerBotPlaythrough` PlayMode test: plays the whole level with real movement, robots on, sneaking, backing
  off, real scrap throws, plates, grates and the lever; writes a report and screenshots to `AgentBridge/shots/bot/`.
- Fixes from its first run: 2 m gap in the Room 4 rack rows (the east robot could not be lured out of its lane),
  vault open time 14 s -> 20 s, best time saved under a new key (old 3-room times are not comparable).
- Result: careful player escapes in about 209 s game time, 0 captures.

### 19 Dec 2026 (evening) – AI feature: the robot hunch (branch `feature/ai-robot-hunch`)
- Checked the project against the Final Project Guide: the game had no runtime AI model (A1–A7), so the team chose a
  local Sentis network. Robots that find nothing at a noise get a "hunch" where the player went and check it
  (new FSM state `Hunch`, purple ring, `?..` / `?!` icons, HUD line, How to play and Credits text).
- `PlayerNoiseMemory`, `HunchFeatures` (inputs, output checks, fallback rule), `HunchModel` (Sentis, async, measured),
  `HunchRecorder` + `HunchDataCollection` test (642 searches recorded), `Tools/hunch/train_hunch.py`.
- Model vs simple rule (4-fold by session): mean error 4.10 m vs 4.43 m (no hunch 4.86 m). Compute 0.04 ms per call.
- Tests: EditMode 42/42 (new HunchTests), new HunchPlayModeTests 4/4 (model path, fallback, feature off, measurements).
- Still for a human: play it and judge whether hunches are fair; record real playtests to retrain (TODO_HUMAN).
