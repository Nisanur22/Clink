# Performance notes – Clink (19 Dec 2026)

*AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Nisanur.*

## Changed in this branch
| What | Why | Change |
|------|-----|--------|
| URP additional-light shadows (`Assets/Settings/PC_RPAsset.asset`) | Up to 30 point-light shadow maps (5 shadowed room lights x 6 faces, at the "High" 1024 tier) did not fit the 2048 atlas. URP shrank them on the fly and logged "Reduced additional punctual light shadows resolution..." every second or so (about 3,200 lines in one long session). | Atlas 2048 -> 4096 and High tier 1024 -> 512. 30 maps x 512² fit with room to spare, so nothing is shrunk at runtime and the log stays quiet. The shadows look the same as before, because URP was already shrinking them to this size or smaller. Costs about 32 MB more GPU memory (16-bit depth), fine for a PC build. |
| HUD counters (`HUDController`) | "Cells x/5" and "Scraps x/3" strings were built every frame, which makes garbage for the GC. | The strings are rebuilt only when a number changes. |
| Exit panel prompt (`ExitPanel.Prompt`) | Called `FindAnyObjectByType<PlayerInventory>()` every frame while the player looked at the panel. | The inventory is cached. |

## Found but not changed (team decision needed)
- **Build size.** The Windows build is about 730 MB, and 572 MB of that is `sharedassets1.assets.resS` (the textures of Scene_Game, mostly from `Assets/Laboratory_Pack`). A Standalone "Max Size 2048" override on those textures would probably cut this by more than half. Those files are in a third-party folder that our rules say not to edit (CLAUDE.md), so this was **not** done. If the team agrees, do it with one editor script and test how the rooms look.
- **Unused packages** (`collab-proxy`, `visualscripting`, `multiplayer.center`) add editor load time; see `Docs/SECURITY_REVIEW.md`.
- Frame time was not profiled on the target PC. Suggestion: one Profiler capture in Room 5 (most lights) on the slowest team laptop.
