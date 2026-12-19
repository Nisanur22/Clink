# Clink — Game Spec for the build agent

Condensed from `Clinkers_Midterm_GDD` and `Clinkers_Midterm_TechnicalProductionPlan` (7 Nov 2026).
If this file and the GDD ever disagree, **the GDD wins**: tell the human. Lines marked
*(impl.)* are implementation choices the GDD leaves open; change them only if the team asks.

## 1. Pitch

You are a lab technician locked inside an abandoned underground research lab. Collect **three power
cells** to open the exit. A **blind security robot** ("the Listener") that hunts **only by sound** patrols
each room. Throw **metal scraps** to lure it away, or lure it onto **pressure plates** that open doors.

- Genre: stealth puzzle · Platform: PC (Windows), keyboard + mouse · Play time: 5–10 min
- Camera: **first person**.
- USPs: (1) sound is your only tool, every action makes noise; (2) the robot is also the only thing heavy
  enough to press plates; (3) readable AI — light colour, icons and audio show what it is doing.

## 2. Core loop, win, lose

1. Observe the room and the robot's patrol route. 2. Pick up scrap. 3. Throw scrap to make a noise.
4. Slip past, or lure the robot onto a pressure plate. 5. Take the power cell, go to the next room.

- **Win:** all 3 cells inserted into the exit panel → exit door opens → player walks through → End screen
  ("You escaped!" + completion time, Play again).
- **Lose:** the robot **touches** the player → restart from the checkpoint at the entrance of the current room.
  No health, no time limit.

## 3. Controls (Input System action map `Player`)

| Action | Binding |
|---|---|
| Move | WASD |
| Look / aim | Mouse |
| Sneak (hold) | Left Shift |
| Interact / pick up / insert cell | E |
| Throw scrap | Left mouse button |
| Restart from checkpoint | R |
| Pause | Esc |

## 4. Tuning values (initial — store in `SO_GameTuning`)

| Group | Field | Value |
|---|---|---|
| Player | walkSpeed | 3.5 m/s |
| Player | sneakSpeed | 1.5 m/s |
| Scrap | maxCarried | 3 |
| Scrap | throwMaxRange | 12 m |
| Scrap | throwCooldown | 0.5 s |
| Sound radius | walking (per footstep) | 3 m |
| Sound radius | sneaking | 0 m (silent) |
| Sound radius | scrap impact | 10 m |
| Sound radius | power-cell pickup | 4 m |
| Sound radius | pressure-plate click | 6 m |
| Robot | patrolSpeed | 1.5 m/s |
| Robot | investigateSpeed | 3.0 m/s (**must stay below walkSpeed**) |
| Robot | reactionDelay | 0.5 s |
| Robot | searchWait | 3.5 s (GDD: "3–4 s") |
| Robot | stuckTimeout | 3 s without progress |
| Plate | triggerDelay | 0.2 s |
| Plate / door | doorStaysOpen | 8 s |
| Door | openTime | 1 s |
| Footsteps | stepInterval *(impl.)* | 0.5 s while walking |

## 5. Systems

**Sound events.** One global channel, `SoundEventBus`. Every noise is `SoundEvent { Vector3 position;
float radius; SoundType type; float time; }`. A robot hears an event when the distance from the robot
to `position` ≤ `radius`. *(impl.)* Distance is straight-line; walls do not block sound.
Sources: player footsteps (walk only), scrap impact, power-cell pickup, plate click.

**Player.** `CharacterController` first-person controller. Walking makes footstep sound events, sneaking
makes none. Interact (E) uses a short forward raycast *(impl.: 2.5 m)* against `IInteractable`
(scrap, power cell, exit panel). The HUD prompt shows "E – Pick up" / "E – Insert cell" when an
interactable is targeted.

**Scrap.** Picked up from benches, storage units or floor with E, max 3 carried. Throw: aimed with the
camera, flies in an arc (Rigidbody), creates a scrap-impact sound event **where it first lands**
(first collision). Landed scraps can be picked up again. *(impl.)* Throw speed is computed so that a
45° throw lands at about `throwMaxRange` on flat ground.

**Robot ("the Listener").** Finite state machine on a `NavMeshAgent`. Blind: it never uses sight or the
player's position, only sound events.

| State | Behaviour | Transitions |
|---|---|---|
| Patrol | Walk slowly between predefined waypoints (loop). | Hears a sound → (after reactionDelay) Investigate |
| Investigate | Go to the last heard sound's position at investigateSpeed, then wait and look around for searchWait. | New sound → retarget · touches player → Capture · timer ends → ReturnToPatrol |
| Capture | Player caught on contact. | Room resets from checkpoint |
| ReturnToPatrol | Walk back to the **nearest** patrol waypoint. | Reaches waypoint → Patrol · new sound → Investigate |

Rules: capture happens **only on physical contact**, in any state. It investigates only the **last**
sound; with several sounds at once, pick the loudest (largest radius), ties → most recent.

Fallbacks: no path to the sound → go to `NavMesh.SamplePosition` nearest valid point; no progress for
`stuckTimeout` → abandon target → ReturnToPatrol; player stuck inside the robot → Capture.

Readability (`RobotStateVisuals`, listens to the brain's state-changed event): eye light **blue** = Patrol,
**yellow** = Investigate / ReturnToPatrol *(impl.)*, **red** = Capture; world-space icon above the head:
**?** while investigating, **!** on capture; motor sound pitch changes with state.

**Pressure plate.** Triggered only by the robot (a heavy object), never by the player alone. After the
robot has stood on it for triggerDelay, it clicks (sound event, radius 6 m) and opens its linked door.
The door stays open doorStaysOpen seconds and then closes. *(impl.)* The 8-s timer starts when the robot
leaves the plate. The intended lure: throw scrap onto/next to the plate → robot investigates there →
stands on the plate during its search wait.

**Door.** Linked to one plate; opens over openTime; closes when the timer ends. Hatch doors between
rooms keep each robot inside its own room *(impl.: they are simply never opened for robots; use
`NavMeshObstacle` carving or separate NavMesh areas)*.

**Power cell.** One per room, glows green (emissive). Pickup makes a 4 m sound event. HUD shows `Cells x/3`.

**Exit panel.** In Room 3. Interact to insert all carried cells; when 3 are inserted the exit door opens.

**Checkpoint.** Automatic at each room entrance (3 total, Room 1 = start). On capture or R: player goes to
the current room's checkpoint, that room's robot resets to its first waypoint in Patrol, and the
cells picked up in that room are put back. *(impl., as built)* The player keeps the scraps they carry, so
scraps are never duplicated or lost.

## 6. World and levels

Setting: abandoned underground research lab — white/light-grey wall panels, orange safety trim, tall
storage units, hatch doors, dim ceiling lights. Near-future sci-fi, quiet and lonely, not horror.
Built only from `Laboratory_Pack` modular pieces. Power cells glow green to stand out from the orange trim.

```
+--------------+      +--------------+      +--------------+
|    ROOM 1    |      |    ROOM 2    |      |    ROOM 3    |
| Supply Room  | ===> | Test Chamber | ===> | Archive Hall | ===> EXIT
|   [S] [C1]   |      | [P]=[D] [C2] |      | [P]=[D] [C3] |
|  CP (start)  |      |      CP      |      |   CP   [X]   |
+--------------+      +--------------+      +--------------+
C = power cell · P = pressure plate · D = door · S = metal scrap · X = exit panel · CP = checkpoint
```

| Room | Teaches | Content |
|---|---|---|
| 1 Supply Room | Throwing | 1 robot (simple route), 3 scraps, cell 1 on a lab bench, a row of storage units blocking the direct path |
| 2 Test Chamber | Using the robot as a tool | 1 robot, pressure plate, door linked to the plate, cell 2 behind the door |
| 3 Archive Hall | Both together | 1 robot, narrow aisles between tall storage units, plate + door, cell 3, exit panel |

Totals: 3 robots (same prefab), 3 power cells, ≥ 6 scraps, 2 plates, 2 doors + exit door, 1 exit panel.
Every plate must have a valid NavMesh path from the robot's patrol area (checked in tests).

## 7. Art and audio

- Rendering: URP, Global Volume for post-processing, lights dimmed for an abandoned feel.
- Robot: `RobotSphere` prefab (via a `PF_Robot` variant); the team adds eye light, behaviour, sounds.
- Power cells, scraps, plates: simple ProBuilder shapes with emissive materials (own work).
- Audio: metal impact, robot motor, door, plate click, cell pickup, footsteps, ambience. Sources chosen by
  Nisanur (Freesound CC0 first, ElevenLabs Sound Effects for gaps; each licence recorded). **The agent
  only creates `AudioSource` slots and leaves clips empty** unless the clips already exist in
  `Assets/_Project/Audio/`.

## 8. UI

| Screen | Content |
|---|---|
| Main menu (`Scene_MainMenu`) | Start, Credits (asset and sound credits), Quit |
| HUD | `Cells x/3`, `Scraps x/3`, interaction prompt ("E – Pick up") |
| In-world | ? / ! icon above robot, sound ring at impact point (should-have) |
| Pause (Esc) | Resume, Restart, Main menu |
| End screen | "You escaped!" + time, Play again |

## 9. Scope

- **Must have:** 3 rooms, 3 cells, exit panel · movement + scrap throwing · sound-event system · robot FSM
  with NavMesh (all 4 states) · eye-light states + ? icon · checkpoints · pressure plate + door ·
  main menu + end screen.
- **Should have:** sound-ring effect · sound effects and ambience · pause menu · credits screen.
- **Nice to have (only if everything above passes):** second robot in Room 3 · hiding locker ·
  completion-time score · difficulty setting.
- **Out of scope:** multiplayer, cutscenes, dialogue, inventory/crafting, LLM-based characters, any runtime AI API.
- **Added 19 Dec 2026 (final project guide asks for one AI model at runtime):** the robot hunch, a small local
  neural network run with Sentis. See `Docs/AI/AI_FEATURE.md`. No cloud API.

## 10. Script map (from the Technical Plan)

`PlayerController` (movement, footsteps) → `SoundEventBus` ← `MetalPiece` (impact) → `RobotBrain`
(FSM + NavMeshAgent) → walks over `PressurePlate` → opens `Door`.
Also: `GameManager` (cells, win/lose, restart), `CheckpointManager`, `PowerCell`, `ExitPanel`,
`RobotStateVisuals`, `HUDController`, plus `GameTuning` (ScriptableObject).
Keep these class names so the code matches our documents.

## 11. As built (25 Nov 2026)

- Rooms (x, z in metres, 2 m grid, walls 3 m + 1 m trim, ceiling 4 m): Room 1 x -7..7, z 0..12 · corridor z 12..16 ·
  Room 2 x -7..7, z 16..30 · corridor z 30..34 · Room 3 x -7..7, z 34..50 · exit corridor z 50..54.
- Room 1: locker row at z = 6 from the west wall to x ≈ 3 (gap on the east), cell 1 on a lab bench in the north-west,
  3 scraps near the start, robot loop in the north half.
- Room 2: plate at (-4.5, 24); closet x 3..7, z 26..30 with the plate door; cell 2 inside; 2 scraps.
- Room 3: two locker rows at x = ±3.5 (three aisles); plate at (5.5, 40) in the east aisle; closet x -7..-3, z 46..50 with
  the plate door and cell 3; exit panel (console) at (3.2, 49.2); exit door at (0, 50); 2 scraps; robot patrols the
  middle aisle z 38.5..45.6.
- Robots cannot leave their room: corridors have no robot NavMesh (NavMeshModifierVolume, Not Walkable).
- Robot model: Robot Sphere scaled to 1.3 m, wrapped in PF_Robot (its demo script RobotFreeAnim is removed there).
- Total: 3 robots, 3 cells, 7 scraps, 2 plates, 3 doors, 3 checkpoints, 1 exit panel.
- Audio (placeholders, synthesised by Tools/make_sfx.py, team-owned): sfx_scrap_impact, sfx_footstep_1-3,
  sfx_door_slide, sfx_plate_click, sfx_cell_pickup, sfx_robot_motor_loop (pitch follows robot state),
  amb_lab_loop, sfx_capture_alarm.
