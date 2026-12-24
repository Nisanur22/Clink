# CLINK

*Every sound is a choice.*

Clink is a first-person stealth puzzle game where you escape a lab by throwing scrap metal to lure robots away with noise.

## Team

| Name | Student No | GitHub | Role |
|------|------------|--------|------|
| Nisanur Yılmaz | 230404001 | [Nisanur22](https://github.com/Nisanur22) | Audio and game artist |
| Özge Ceren Tekatlı | 230404002 | [cern7e](https://github.com/cern7e) | Audio and level designer |
| Bünyamin Aslan | 230404011 | [Neet7272](https://github.com/Neet7272) | Gameplay programmer |
| Yusuf Berk Şahan | 230404010 | [yusufberksahan50](https://github.com/yusufberksahan50) | AI / robot programmer |

## Gameplay video

[Watch the gameplay video (2:55)](Docs/Video/Clink_Gameplay_Video.mp4): one full run from the main menu to the exit, with the key sounds. If GitHub does not play it, use **Download raw file** on that page.

## How to run the game (Windows)

1. Download [`Clinkers_Final_Build.zip`](https://github.com/Nisanur22/Clink/releases/download/v1.0/Clinkers_Final_Build.zip) from the [v1.0 release](https://github.com/Nisanur22/Clink/releases/tag/v1.0) and unzip it into any folder (for example the Desktop).
2. Open the unzipped folder and double-click `Clink.exe`. No Unity, internet or extra install is needed.
3. If Windows SmartScreen says "Windows protected your PC", click **More info → Run anyway** (the build is not signed).
4. The game starts on the main menu. **How to play** explains the controls; **Esc** pauses, and the pause menu has **Quit game**.

Requirements: Windows 10 or 11 (64-bit), a DirectX 11 graphics card, about 1 GB of free disk space, keyboard and mouse.

## Unity version and packages

- Unity **6000.4.2f1** (Unity 6.4), 3D project with the Universal Render Pipeline (URP).
- Packages: AI Navigation 2.0.12 (NavMesh), Input System 1.19.0, URP 17.4.0, uGUI 2.0.0, Timeline 1.8.12, Test Framework 1.6.0.
- To open the project: clone this repository, add the folder in Unity Hub, open it with 6000.4.2f1 and press Play in `Assets/_Project/Scenes/Scene_MainMenu`.

## Known bugs

- The build is larger than it needs to be (about 730 MB), because 44 textures of the Laboratory_Pack are imported uncompressed. See [Docs/BUILD_SIZE.md](Docs/BUILD_SIZE.md).
- During development the Unity Editor once closed by itself after a long automated test run. It did not happen again and has not been seen in the game itself.

---

## 1. Concept

You are trapped in an abandoned lab guarded by robots that hunt by sound. To get out, you have to find five power cells and insert them into the exit panel. You can't fight the robots, but you can trick them: pick up scrap metal and throw it, and the robots go to check the noise while you slip past. Some cells are locked away, and only the heavy robot can open them by stepping on a glowing pressure plate. So you have to use noise to steer the robot exactly where you need it.

## 2. Genre & Mood

**Genre:** First-person stealth / puzzle

**Mood:** Tense but playful. The lab is quiet and empty, so every sound you make feels risky. We want the player to hold their breath when sneaking past a robot, and then feel clever when a well-placed throw pulls the robot away or onto a plate.

## 3. Core Loop

Explore the room → find scrap → throw scrap to lure a robot away (or onto a plate) → sneak past / open the locked closet → pick up a power cell → go to the next room

When all 5 cells are collected: insert them at the exit panel in the last room → the exit opens → escape.

## 4. Controls

| Key | Action |
|-----|--------|
| WASD | Walk |
| Mouse | Look around |
| Shift (hold) | Sneak silently |
| E | Pick up / use |
| Left Mouse | Throw scrap |
| R | Restart room |
| Esc | Pause |

## 5. Scope

- **Size:** 5 rooms (Supply Room, Test Chamber, Archive Hall, Server Hall, Reactor Control), 5 power cells, about 8–15 minutes of play. Room 4 adds metal grates that are heard even when sneaking; Room 5 adds a vault lever that opens the last cell's vault but is loud enough to call every robot in the room.
- **Enemies:** 2 robot types: a small sphere robot and a heavy robot. Only the heavy robot can activate pressure plates.
- **Rules:** Robots react to sound only. Walking makes noise, sneaking (Shift) is silent. If a robot catches you, the room restarts.
- **Not in the game:** no weapons or combat, no health bar, no save system (only settings and the best time are remembered), no music during play (only on the main menu), no extra levels.

## 6. Audio Vision

**What does the world sound like?**
An empty, abandoned lab: quiet, cold and mechanical. The silence is part of the design. Because there is no music during play, the player hears every footstep, every robot beep and every piece of metal hitting the floor, so every sound feels important.

**The 3 most important sounds, and why**
1. **Scrap impact ("clink")**: this is the core mechanic and the name of the game. It is the player's only tool: the sound is literally what moves the robots.
2. **Robot alert voice**: when a robot hears a noise, it beeps and a "?" appears. This tells the player instantly that a robot is coming to investigate, and from which direction.
3. **Player footsteps**: they remind the player that walking makes noise. Hearing your own steps makes you switch to sneaking (Shift) near robots.

**How does sound help the player play?**
- Hearing that a robot has noticed a noise (alert beeps) and where it is, even out of view.
- Understanding that their own footsteps are dangerous: walking is audible, sneaking is silent.
- Knowing where the thrown scrap landed by the impact sound, so they can predict where the robot will go.
- Confirmation sounds tell the player that a plate is activated, a closet has opened, or an object was picked up, without needing to look.

## 7. Sound List

Sounds come from Pixabay, our own recordings and our own script (`Tools/make_sfx.py`). Every Pixabay sound was edited before use (trimmed, EQ, level matched to the game, exported as 48 kHz 16-bit WAV at about −1 dB) with help from Claude (Anthropic).

| # | Sound | Category | Trigger | Where / When | Source | Why | Status |
|---|---|---|---|---|---|---|---|
| 1 | Scrap impact ("clink") | SFX | Collision (3D) | When thrown scrap hits the floor or a wall | Pixabay – [Servant Bell Ring 1](https://pixabay.com/sound-effects/film-special-effects-servant-bell-ring-1-211684/), ring shortened | Core mechanic: the noise that lures robots | Implemented |
| 2 | Scrap throw | SFX | Key press (Left Mouse) | When the player throws scrap | Pixabay – [Thud Impact Sound SFX](https://pixabay.com/sound-effects/film-special-effects-thud-impact-sound-sfx-379990/), kept quiet under the landing | Throw feedback | Implemented |
| 3 | Scrap pickup | Foley | Key press (E) | When the player picks up scrap | **Own recording** (cloth movement) – Özge Ceren Tekatlı | Confirms the scrap is in the inventory | Implemented |
| 4 | Player footsteps | Foley | Movement | Player walking (silent while sneaking); 3 different steps + random pitch | Pixabay – [Footsteps on Wood](https://pixabay.com/sound-effects/film-special-effects-footsteps-on-wood-397989/), EQ'd to a hard lab floor | Shows the player they are making noise | Implemented |
| 5 | Robot alert voice | SFX | Game state (3D) | When a robot hears a noise and goes to investigate ("?" appears); once per investigation | Own script – [Tools/make_sfx.py](Tools/make_sfx.py) (`sfx_robot_alert`) | Danger warning: a robot is coming, and from where | Implemented |
| 6 | Robot "huh?" | Voice | Game state (3D) | Once, right after the alert chirp, when the "?" appears over the robot | **Own recording** (voice) – Nisanur Yılmaz | Gives the robot a curious character and backs up the warning | Implemented |
| 7 | Robot movement | SFX | Distance (3D, loop) | Attached to every robot | Own script – [Tools/make_sfx.py](Tools/make_sfx.py) | Tells the player a robot is near, and where | Implemented |
| 8 | Caught | SFX | Game state | When a robot catches the player (room restarts) | Own script – [Tools/make_sfx.py](Tools/make_sfx.py) | Clear fail feedback | Implemented |
| 9 | Pressure plate | SFX | Entering an area (3D) | When the heavy robot stands on the glowing plate | Pixabay – [Light Switch On](https://pixabay.com/sound-effects/household-light-switch-on-382714/), pitched down for weight | Confirms the puzzle step worked | Implemented |
| 10 | Closet / door open | SFX | Game state (3D) | When a locked closet or doorway opens | Pixabay – [SFX Door Open](https://pixabay.com/sound-effects/film-special-effects-sfx-door-open-85017/), shortened to the 1 s door | Tells the player a new path is open | Implemented |
| 11 | Power cell pickup | SFX | Key press (E) | When the player takes a power cell | Pixabay – [Item Pick Up](https://pixabay.com/sound-effects/film-special-effects-item-pick-up-38258/), shortened | Confirms progress | Implemented |
| 12 | Cell insert / exit open | SFX | Key press (E) | At the exit panel on the far wall: a latch for each cell, a power-up chord when the fifth (last) one opens the exit | Own script – [Tools/make_sfx.py](Tools/make_sfx.py) (`sfx_cell_insert`, `sfx_exit_unlock`) | Final goal feedback | Implemented |
| 13 | Win | SFX | Game state (2D) | When the player escapes | Pixabay – [Video Game - Bonus](https://pixabay.com/sound-effects/film-special-effects-video-game-bonus-323603/), shortened | Reward after the tense silence | Implemented |
| 14 | Lab ambience (hum) | Ambience | Always on (2D loop) | Whole level and main menu | Own script – [Tools/make_sfx.py](Tools/make_sfx.py) | Sets the cold, empty lab mood | Implemented |
| 15 | UI select / confirm | UI | UI click | Main menu rows | Own script – [Tools/make_sfx.py](Tools/make_sfx.py) | Menu feedback | Implemented |
| 16 | Settings slider | UI | UI drag (continuous) | While a slider on the Settings page is dragged; its loudness follows the volume being set, also in the pause menu | **Own recording** (fingernail scratch) – Özge Ceren Tekatlı | Lets the player hear the new volume while setting it | Implemented |
| 17 | Main menu music | Music | Game state (2D loop) | Main menu only; fades out when the game starts | Own script – [Tools/make_sfx.py](Tools/make_sfx.py) (`music_menu_loop`, 32 s seamless loop) | Contrast with the silent lab | Implemented |
| 18 | Metal grate steps | Foley | Movement (3D) | Room 4 grates: every step rattles, also while sneaking; 3 clips + random pitch | Own script – [Tools/make_sfx.py](Tools/make_sfx.py) (`sfx_grate_step_1-3`) | Tells the player this floor gives them away | Implemented |
| 19 | Vault lever | SFX | Key press (E, 3D) | Room 5 lever: ratchet, heavy clunk and an alarm buzz | Own script – [Tools/make_sfx.py](Tools/make_sfx.py) (`sfx_lever_pull`) | The loud trade-off: the vault opens, the robots come | Implemented |
| 20 | Server fans / reactor hum | Ambience | Distance (3D loop) | Server racks in Room 4, reactor core in Room 5 | Own script – [Tools/make_sfx.py](Tools/make_sfx.py) (`amb_server_loop`, `amb_reactor_loop`) | Each new room sounds different | Implemented |
| 21 | Distant creaks, steam, clank | Ambience | Random time (3D) | Every 9–20 s at a far corner of the level; robots cannot hear these | Own script – [Tools/make_sfx.py](Tools/make_sfx.py) (`amb_creak_1-2`, `amb_steam_hiss`, `amb_distant_clank`) | Keeps the silence tense without changing the gameplay | Implemented |
| 22 | Danger heartbeat | SFX | Distance (2D loop) | Fades in and speeds up when a hunting robot is close | Own script – [Tools/make_sfx.py](Tools/make_sfx.py) (`sfx_heartbeat_loop`) | Warns the player without extra UI | Implemented |

All 22 sounds in the table are in the game (status *Implemented*). None of the sounds were made with an AI audio tool.

### Audio setup in Unity

- **Audio Mixer** `Assets/_Project/Audio/MainMixer`: groups **Music**, **SFX**, **Ambience**, **UI** under Master. Every AudioSource is routed to a group (menu *Clink > Audio > Route All Sounds To Mixer*).
- **2D / 3D:** sounds in the world (scrap impact and throw, robots, plate, door, pickups) are 3D and mono; ambience, UI and the win sound are 2D. The player's own footsteps are 2D because they come from the listener's position.
- **Variation:** footsteps use 3 different clips and a random pitch; one-shot world sounds get a small random pitch change, so repeats never sound identical.
- New sounds are assigned with *Clink > Audio > Apply Sound Pack (17 Dec)*. *Clink > Setup Project* and *Clink > Build Scene_Game* apply the same pack and mixer routing, so rebuilding never brings the old placeholder sounds back.
- **Reverb:** each room has an Audio Reverb Zone (small room, stone room, hallway, stone corridor, auditorium for the reactor hall), so the same sound feels different in each room.
- **Settings page** (main menu and pause menu): Master, Music, Sound effects and Ambience sliders drive the exposed mixer parameters `MasterVolume`, `MusicVolume`, `SfxVolume` + `UiVolume` and `AmbienceVolume`. They are saved on the player's PC (PlayerPrefs).

## AI feature: the robot hunch

The robots are blind and walk to every noise. When a robot finds nothing at a noise, a small neural network that we
trained for Clink guesses where the player went from the player's last noises, and the robot checks that spot. The
player sees a purple ring where the robot will look, the robot's icon shows `?..` while the model thinks and `?!` while
it checks, and the HUD names it.

- **Runs locally**, inside the game: Unity Sentis (`com.unity.ai.inference` 2.6.1) on the CPU. No internet, no API,
  no key, nothing to install or download: the model file (`Assets/_Project/Resources/AI/robot_hunch.onnx`, 6.9 KB) is
  part of the build.
- **Model:** 12 inputs → 32 → 32 → 2 (tanh), trained with scikit-learn on 642 robot searches recorded in the game.
  Data, training script and results: [Tools/hunch/](Tools/hunch/README.md).
- **The code decides:** an answer that is not a number, too far, too close or not reachable on the NavMesh is refused.
- **Fallback:** without the model (missing file, error, refused answer) robots use a simple rule (the player's newest
  noise), or return to their patrol as before. `SO_GameTuning > Use Hunches` switches the feature off.
- **Measured:** about 0.04 ms per call, answer in the next frame, 19.6 ms to load. Details, diagram and all checks:
  [Docs/AI/AI_FEATURE.md](Docs/AI/AI_FEATURE.md).

## 8. Credits & Licences

| Asset | Author | Link | Licence |
|---|---|---|---|
| Sci-Fi Laboratory Pack 2 (environment) | Velkin Labs | [Unity Asset Store](https://assetstore.unity.com/packages/3d/environments/sci-fi/sci-fi-laboratory-pack-2-35688) | Standard Unity Asset Store EULA |
| Robot Sphere (robot models) | Razgrizzz Demon | [Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/robots/robot-sphere-136226) | Standard Unity Asset Store EULA |
| Chakra Petch (font) | Cadson Demak | [Google Fonts](https://fonts.google.com/specimen/Chakra+Petch) | SIL Open Font License |
| Sentis (`com.unity.ai.inference` 2.6.1), runs the hunch model | Unity Technologies | [Unity docs](https://docs.unity3d.com/Packages/com.unity.ai.inference@2.6/manual/index.html) | Unity Terms of Service (package LICENSE.md) |
| Robot hunch model (`robot_hunch.onnx`) and its training data | Clinkers team, made with Claude (Anthropic) | [Tools/hunch](Tools/hunch/README.md) | Our own work |

**Sounds:**

| Sound | Author | Link | Licence |
|---|---|---|---|
| Servant Bell Ring 1 (scrap impact) | floraphonic | [Pixabay](https://pixabay.com/sound-effects/film-special-effects-servant-bell-ring-1-211684/) | Pixabay Content License |
| Thud Impact Sound SFX (scrap throw) | Virtual_Vibes | [Pixabay](https://pixabay.com/sound-effects/film-special-effects-thud-impact-sound-sfx-379990/) | Pixabay Content License |
| Footsteps on Wood (player footsteps) | DRAGON-STUDIO | [Pixabay](https://pixabay.com/sound-effects/film-special-effects-footsteps-on-wood-397989/) | Pixabay Content License |
| Light Switch On (pressure plate) | DRAGON-STUDIO | [Pixabay](https://pixabay.com/sound-effects/household-light-switch-on-382714/) | Pixabay Content License |
| SFX Door Open (closet / door) | freesound_community | [Pixabay](https://pixabay.com/sound-effects/film-special-effects-sfx-door-open-85017/) | Pixabay Content License |
| Item Pick Up (power cell pickup) | freesound_community | [Pixabay](https://pixabay.com/sound-effects/film-special-effects-item-pick-up-38258/) | Pixabay Content License |
| Video Game - Bonus (win) | Universfield | [Pixabay](https://pixabay.com/sound-effects/film-special-effects-video-game-bonus-323603/) | Pixabay Content License |

**Own recordings:** scrap pickup and settings slider – Özge Ceren Tekatlı; robot "huh?" voice – Nisanur Yılmaz.

The remaining effects (robot movement, robot alert voice, caught, cell insert, exit unlock, lab ambience, UI) and the main menu music were made by our own script ([Tools/make_sfx.py](Tools/make_sfx.py), written with Claude), owned by the team.

**AI use:** Built with help from Claude (Anthropic). Every prompt is in our prompt log. The robot hunch model was trained with scikit-learn (BSD-3-Clause) and exported with skl2onnx (Apache-2.0); these tools are not part of the build.
