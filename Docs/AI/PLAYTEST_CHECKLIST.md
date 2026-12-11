# Playtest checklist (first playtest, card #12)

Open Scene_MainMenu and press Play. Press F1 in game for the dev overlay (robot states, your speed).

Room 1 — Supply Room
- [ ] Can you tell that walking makes noise and Left Shift does not? (watch the robot react)
- [ ] Pick up a scrap (E) and throw it (left click). Does the robot go there and show "?" and a yellow eye?
- [ ] Is the cell on the bench reachable without getting caught on the first try? On the third try?

Room 2 — Test Chamber
- [ ] Is it clear that the robot must stand on the yellow plate? Throw a scrap onto the plate.
- [ ] Is 8 s after the robot leaves enough to reach the closet door?

Room 3 — Archive Hall
- [ ] Do the aisles feel tense but fair? Is the east plate + west closet combination solvable?
- [ ] Exit panel: insert cells, walk through the exit, end screen shows your time.

General
- [ ] Getting caught: red flash, back at the room entrance, robot reset — fair?
- [ ] Esc pause / Resume / Restart / Main menu all work. R returns to the room checkpoint.
- [ ] Too dark / too bright? Motion sickness from mouse sensitivity (SO_GameTuning.mouseSensitivity)?

Values to try in SO_GameTuning: investigateSpeed (3.0), reactionDelay (0.5), searchWait (3.5),
walkingRadius (3), scrapImpactRadius (10), doorStaysOpen (8).
