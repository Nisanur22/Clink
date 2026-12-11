# CLINK

*Every sound is a choice.*

Clink is a first-person stealth puzzle game where you escape a lab by throwing scrap metal to lure robots away with noise.

## Team

| Name | Student No | GitHub | Role |
|------|------------|--------|------|
| Nisanur Yılmaz | 230404001 | [Nisanur22](https://github.com/Nisanur22) | Game artist |
| Özge Ceren Tekatlı | 230404002 | [cern7e](https://github.com/cern7e) | Game developer |

---

## 1. Concept

You are trapped in an abandoned lab guarded by robots that hunt by sound. To get out, you have to find three power cells and insert them into the exit panel. You can't fight the robots, but you can trick them: pick up scrap metal and throw it, and the robots go to check the noise while you slip past. Some cells are locked away, and only the heavy robot can open them by stepping on a glowing pressure plate. So you have to use noise to steer the robot exactly where you need it.

## 2. Genre & Mood

**Genre:** First-person stealth / puzzle

**Mood:** Tense but playful. The lab is quiet and empty, so every sound you make feels risky. We want the player to hold their breath when sneaking past a robot, and then feel clever when a well-placed throw pulls the robot away or onto a plate.

## 3. Core Loop

Explore the room → find scrap → throw scrap to lure a robot away (or onto a plate) → sneak past / open the locked closet → pick up a power cell → go to the next room

When all 3 cells are collected: insert them at the exit panel → the exit opens → escape.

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

- **Size:** 2 rooms (starting lab room + archive hall), 3 power cells, about 2–5 minutes of play.
- **Enemies:** 2 robot types: a small sphere robot and a heavy robot. Only the heavy robot can activate pressure plates.
- **Rules:** Robots react to sound only. Walking makes noise, sneaking (Shift) is silent. If a robot catches you, the room restarts.
- **Not in the game:** no weapons or combat, no health bar, no save system, no music, no extra levels.

## 6. Audio Vision

**What does the world sound like?**
An empty, abandoned lab: quiet, cold and mechanical. The silence is part of the design. Because there is no music, the player hears every footstep, every robot beep and every piece of metal hitting the floor, so every sound feels important.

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

Sounds come from our own script (`Tools/make_sfx.py`) and from Pixabay (see Credits & Licences).

| # | Sound | Category | Trigger | Where / When | Source | Why | Status |
|---|---|---|---|---|---|---|---|
| 1 | Scrap impact ("clink") | SFX | Collision (3D) | When thrown scrap hits the floor or a wall | Pixabay – [Thud Impact Sound SFX](https://pixabay.com/sound-effects/film-special-effects-thud-impact-sound-sfx-379990/) | Core mechanic: the noise that lures robots | Implemented |
| 2 | Scrap throw | SFX | Key press (Left Mouse) | When the player throws scrap | Pixabay – [Break something up](https://pixabay.com/sound-effects/break-something-up-456385/) | Throw feedback | Implemented |
| 3 | Object pickup | SFX | Key press (E) | When the player picks up scrap or a power cell | Pixabay – [take-it](https://pixabay.com/sound-effects/film-special-effects-take-it-90781/) | Confirms the player has picked something up | Implemented |
| 4 | Player footsteps | Foley | Movement | Player walking (silent while sneaking) | Pixabay – [Walk on hard floor 4](https://pixabay.com/sound-effects/film-special-effects-walk-on-hard-floor-4-402752/) | Shows the player they are making noise | Implemented |
| 5 | Robot alert voice | SFX | Game state (3D) | When a robot hears a noise and goes to investigate ("?" appears) | Pixabay – [Robot](https://pixabay.com/sound-effects/film-special-effects-robot-6282/) | Danger warning: a robot is coming, and from where | Implemented |
| 6 | Heavy robot movement | SFX | Distance (3D, loop) | Attached to the heavy robot | Own script – `Tools/make_sfx.py` | Sounds different from the small robot, so the player knows which one is near | Implemented |
| 7 | Caught | SFX | Game state | When a robot catches the player (room restarts) | Own script – `Tools/make_sfx.py` | Clear fail feedback | Implemented |
| 8 | Pressure plate activate | SFX | Collision | When the heavy robot steps on the glowing plate | Own script – `Tools/make_sfx.py` | Confirms the puzzle step worked | Implemented |
| 9 | Closet / door open | SFX | Game state | When a locked closet or doorway opens | Own script – `Tools/make_sfx.py` | Tells the player a new path is open | Implemented |
| 10 | Cell insert / exit open | SFX | Key press (E) | At the exit panel on the far wall | Own script – `Tools/make_sfx.py` | Final goal feedback | Implemented |
| 11 | Lab ambience (hum) | Ambience | Always on (2D loop) | Whole level | Own script – `Tools/make_sfx.py` | Sets the cold, empty lab mood | Implemented |
| 12 | UI select / click | UI | UI click | Main menu, pause menu, end screen | Own script – `Tools/make_sfx.py` | Menu feedback | Implemented |

Category: Ambience / Foley / SFX / UI / Music / Voice
Trigger: UI click · Distance (3D) · Enter area · Key press · Collision · Movement · Speed · Game state
Source: Own recording / Internet (link) / AI (tool + prompt)
Status: Planned / Implemented / Final

## 8. Credits & Licences

| Asset | Author | Link | Licence |
|---|---|---|---|
| Sci-Fi Laboratory Pack 2 (environment) | Velkin Labs | [Unity Asset Store](https://assetstore.unity.com/packages/3d/environments/sci-fi/sci-fi-laboratory-pack-2-35688) | Standard Unity Asset Store EULA |
| Robot Sphere (robot models) | Razgrizzz Demon | [Unity Asset Store](https://assetstore.unity.com/packages/3d/characters/robots/robot-sphere-136226) | Standard Unity Asset Store EULA |
| Chakra Petch (font) | Cadson Demak | [Google Fonts](https://fonts.google.com/specimen/Chakra+Petch) | SIL Open Font License |

**Sounds:**

| Sound | Author | Link | Licence |
|---|---|---|---|
| Thud Impact Sound SFX (scrap impact) | Virtual_Vibes | [Pixabay](https://pixabay.com/sound-effects/film-special-effects-thud-impact-sound-sfx-379990/) | Pixabay Content License |
| Robot (robot alert voice) | ScreamStudio (Freesound), uploaded by freesound_community | [Pixabay](https://pixabay.com/sound-effects/film-special-effects-robot-6282/) | Pixabay Content License |
| take-it (object pickup) | User1994 (Freesound), uploaded by freesound_community | [Pixabay](https://pixabay.com/sound-effects/film-special-effects-take-it-90781/) | Pixabay Content License |
| Break something up (scrap throw) | spinopel | [Pixabay](https://pixabay.com/sound-effects/break-something-up-456385/) | Pixabay Content License |
| Walk on hard floor 4 (player footsteps) | *add uploader* | [Pixabay](https://pixabay.com/sound-effects/film-special-effects-walk-on-hard-floor-4-402752/) | Pixabay Content License |

All other sound effects were made by our own script (`Tools/make_sfx.py`), owned by the team.

**AI use:** Built with help from Claude (Anthropic). Every prompt is in our prompt log.
