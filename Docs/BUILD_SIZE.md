# Build size – Clink (19 Dec 2026)

*AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Nisanur (art).*

The Windows build is about **730 MB**. 572 MB of that is one file, `Clink_Data/sharedassets1.assets.resS`: the textures used in Scene_Game.

`Clink > Build > Report texture sizes` (new, read-only) shows why:

- `Assets/Laboratory_Pack` + `Assets/RobotSphere`: 145 textures.
- **44 of them are imported uncompressed** (32 bits per pixel, about 22 MB each with mipmaps): about 808 MB if all were used.
- None use crunch compression.

## What this branch does
1. Adds `TextureBudget.cs` (editor only): the report above, and a menu item
   `Clink > Build > Compress Laboratory_Pack textures (team decision)`. It switches only the uncompressed textures to
   high-quality block compression. The resolution stays the same; build size and video memory drop to about 1/4 for those textures.
   **It is not run** because it edits `.meta` files inside the third-party pack (CLAUDE.md rule). It asks for confirmation.
2. Removes three Unity packages the project does not use: `com.unity.collab-proxy` (Unity Version Control; the team
   uses GitHub), `com.unity.visualscripting`, `com.unity.multiplayer.center`. Nothing in the project references them.
   The "Unity VCS" button in the editor toolbar goes away.

## Suggested next step for the team
Run the compress menu once, rebuild Scene_Game screenshots and the Windows build, and compare the walls and floors up close.
If it looks fine, commit the `.meta` changes. Expected result: a build of roughly 250 MB instead of 730 MB. This is an estimate, not measured.
