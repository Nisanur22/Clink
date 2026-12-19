# AI feature: the robot hunch

*AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Bünyamin. Material for report section 2 ("AI feature").*

## What it does in play

The robots in Clink are blind: they walk to every noise they hear. Before this feature, a robot that found nothing at
the noise simply went back to its patrol, so a thrown scrap was always a free escape.

Now, when a robot reaches a noise and finds nothing, it gets a **hunch**. A small neural network that we trained
for Clink looks at what the robot could know (the player's last few noises, how old they are, where the robot came
from, and whether the noise was a lure or the player) and guesses where the player went. After its normal 3.5 s
look-around the robot walks to that spot and searches there for 2 s, then returns to its patrol.

The player sees it happen:

- while the model is thinking, the robot's icon shows `?..`;
- as soon as the hunch is accepted, a **purple ring** appears on the floor where the robot will look, and the HUD says
  *"A robot has a hunch where you went: see the purple ring"*;
- while it checks the spot the robot's eye turns purple, its icon is `?!`, and the HUD says
  *"A robot is checking its hunch: stay out of the purple ring"*.

This changes what the player decides: throwing scrap and then walking loudly away is now punished, the player has
about 3 seconds to leave the ring, and sneaking after a throw matters more. How to play and Credits explain it.

## How the game calls the model

```mermaid
flowchart LR
    A[Player makes a noise<br/>steps, grate, cell, lever] --> B[PlayerNoiseMemory<br/>last 8 player noises]
    C[Robot reaches a noise<br/>RobotStateMachine.SearchStarted] --> D[HunchFeatures.Build<br/>12 numbers]
    B --> D
    D --> E[HunchModel.Predict<br/>Sentis Worker, CPU<br/>Schedule + ReadbackAndCloneAsync]
    E -->|2 numbers| F{Code decides<br/>HunchFeatures.Check<br/>+ NavMesh path}
    E -->|no model / error| G[Fallback rule<br/>newest player noise<br/>from the last 6 s]
    F -->|refused| G
    F -->|accepted| H[Robot.OfferHunch<br/>purple ring + HUD line]
    G -->|found| H
    G -->|nothing| I[Robot returns to patrol<br/>as before]
    H --> J[Search ends: Hunch state<br/>walk there, look 2 s, return]
```

## Model inputs and output

Everything is relative to the noise the robot just checked, so one model works in every room.

| Input | Meaning |
|---|---|
| 0–8 | The player's last 3 noises: x and z offset from the noise (÷10 m) and age (÷15 s). A noise older than 15 s or more than 20 m away counts as "not heard" (0, 0, 1). |
| 9 | 1 if the robot came for a noise the player made, 0 if it was a lure (scrap, plate). |
| 10–11 | Direction the robot came from (unit vector x, z). |

Output: 2 numbers, the x and z offset (÷10 m) from the noise to where the player probably is.

Network: 12 → 32 (tanh) → 32 (tanh) → 2, 1 538 weights, ONNX opset 15, 6.9 KB file
(`Assets/_Project/Resources/AI/robot_hunch.onnx`).

## How the code checks the output (A4: the model proposes, the code decides)

1. The two numbers must be finite (not NaN or infinity).
2. The point must be between 1.5 m and 12 m from the noise.
3. It must be on the NavMesh (within 2 m), reachable with a complete path, and the walk must be under 20 m.
4. The answer is only used if the robot is still searching that same noise (a newer noise or a reset cancels it).

A refused answer is counted (`HunchesRefused`) and the fallback rule is tried instead.

## Fallback (A3)

If the model file is missing, fails to load, throws an error or its answer is refused, the robot uses the simple rule
in `HunchFeatures.Fallback`: go to the player's newest noise from the last 6 seconds (if it is 1.5–12 m away). If
there is none, the robot returns to its patrol like before. The game never waits for the model: no internet, no
install, no key. `GameTuning.useHunches` switches the whole feature off.

## Training data and training

- **Data:** the PlayMode test `HunchDataCollection` lets a "restless player" bot wander every room of Scene_Game at
  3× speed (walking, sneaking, throwing scrap, running from robots), with hunches switched off. Each time a robot
  reached a noise we stored the 12 inputs and where the player really was when the robot finished looking.
  16 sessions, **642 searches** (553 with at least one player noise heard). File: `Tools/hunch/data/hunch_data.csv`.
- **Training:** `Tools/hunch/train_hunch.py` (scikit-learn `MLPRegressor`). Every situation is also rotated and
  mirrored (8 × 2), because the inputs are relative to the noise: 10 272 training examples.
- **Evaluation:** 4-fold cross-validation by session, so every search is predicted by a model that never saw its
  session. Result (also in `Tools/hunch/training_report.md`):

| Guess | Mean error | Median error | Within 3 m | Mean error when a clue was heard |
|---|---|---|---|---|
| Hunch model | 4.10 m | 3.26 m | 46 % | 4.16 m |
| Simple rule (newest player noise) | 4.43 m | 3.76 m | 43 % | 4.55 m |
| No hunch (stay at the noise) | 4.86 m | 3.63 m | 44 % | 5.04 m |

The model is better than both simple guesses, but only by about 0.3–0.8 m on average: the player's position is hard
to predict from a few noises. The data comes from a bot, not from people; recording real playtests with the same
test would make the model closer to how humans move (see TODO_HUMAN).

## Measurements (A7)

Measured in the Unity Editor (6000.4.2f1) on Bünyamin's PC, PlayMode test `HunchPlayModeTests`, 19 Dec 2026
(`AgentBridge/shots/hunch_metrics.txt`):

| What | Result |
|---|---|
| Network compute time (blocking call, 200 calls) | average 0.040 ms, max 0.33 ms |
| Time until the answer is back in the game (asynchronous, 200 calls) | average 5.1 ms, max 19 ms: the answer arrives the next frame |
| Model load (first use) | 19.6 ms |
| Model file | 6.9 KB ONNX |
| Managed memory at load | +16 KB |
| Worst frame while a robot used the model in Scene_Game | 6 ms (no frozen frame) |
| Cost per play session | none: runs locally, no API, no internet, no key |

The build size grows only by the Sentis runtime (one Unity package) and the 6.9 KB model. These numbers are from the
Editor; the team should repeat the F1 overlay reading (it shows the same counters) in the Windows build on a lab PC.

## Requirements checklist

| # | How Clink meets it | Checked by |
|---|---|---|
| A1 Runs during play | Called each time a robot reaches a noise the player caused (a throw or their own steps). | `RobotChecksTheModelsHunchAfterAnEmptySearch` |
| A2 Changes the game | The robot walks to a new spot; ring and HUD tell the player where. | same test, screenshot `hunch_ring.png` |
| A3 Fallback | Missing model, error or refused answer → simple rule → old behaviour. | `WithoutTheModelTheGameGoesOnWithTheSimpleRule`, `HunchesOffMeansTheOldBehaviour` |
| A4 Code decides | `HunchFeatures.Check` + NavMesh/path checks. | `CodeRefusesBadModelAnswers` (EditMode) |
| A5 No frozen frames | `Schedule` + `await ReadbackAndCloneAsync`, one request at a time; `?..` while waiting. | worst frame 6 ms in the play test |
| A6 Keys stay secret | No key exists: the model is a local file. | — |
| A7 Measured | Table above. | `ModelResponseTimeAndMemory` |

## Licences

- Our model and data: made for Clink by the team (with Claude), no third-party data.
- Sentis (`com.unity.ai.inference` 2.6.1): Unity package, "subject to the Unity Terms of Service" (its LICENSE.md).
  Free to ship in a Unity game.
- Training tools (not shipped): scikit-learn (BSD-3-Clause), skl2onnx and onnx (Apache-2.0), onnxruntime (MIT).
