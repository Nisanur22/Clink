# Security review – Clink (19 Dec 2026)

*AI-assisted: Claude (Anthropic), 2026-12-19. Reviewed by: Bünyamin.*

Scope: the Unity project in this repository (runtime code, editor tools, the Python sound script, packages).
Clink is an offline single-player game: no server, no accounts, no network code, no external API at runtime.
Web items from a generic checklist (HTTP security headers, server input validation) therefore do not apply.

## Findings and what was done

| # | Area | Finding | Status |
|---|------|---------|--------|
| 1 | Editor tool (AgentBridge) | Loaded for **everyone** who opened the project (`[InitializeOnLoad]`). It ran commands from JSON files in `<project>/AgentBridge/cmd/`, and its `invoke` command could call **any static method of any loaded assembly** with a string argument (for example `System.IO.File.Delete` or `System.Diagnostics.Process.Start`). Any program able to write into the project folder could run code inside the Editor. | **Fixed**: off by default, switched on per PC via *Clink > Agent Bridge > Enable on this PC* (EditorPrefs, never committed). `invoke` only reaches public static methods of `Clink.*` types in `Clink.*` assemblies; `menu` only runs `Clink/` items; `import` / `openScene` only take `Assets/...` or `Packages/...` paths; screenshot paths must stay inside the project folder. |
| 2 | Secrets | Regex scan of all tracked text files outside the vendor packs (AWS/GitHub/Slack/OpenAI/Google key patterns, private keys, `password=`/`api_key=`/`secret=` literals) and of file names (`.env`, `.pem`, `.key`, keystores). | Clean. No secrets found. `AgentBridge/` output folder is git-ignored. |
| 3 | Python dependencies | `Tools/make_sfx.py` needs numpy and scipy. `pip-audit` on `numpy>=1.26, scipy>=1.11`. | No known vulnerabilities. Added `Tools/requirements.txt`. |
| 4 | Unity engine | CVE-2025-59489 (Unity runtime loads code via crafted command-line arguments; Windows builds affected). Fixed in 6000.0.58f2 / 6000.2.6f2 / 6000.3.0b4. | The project uses **6000.4.2f1**, a later line, so builds include the fix. Keep building with the current editor. |
| 5 | Unity packages | `Packages/manifest.json` only uses Unity-registry packages, no git or scoped third-party registries. `com.unity.collab-proxy`, `com.unity.visualscripting` and `com.unity.multiplayer.center` are installed but unused. | No action (removing packages changes the project for the whole team). Suggestion for the team: remove the three unused packages. |
| 6 | Saved data / input | The only data read back is PlayerPrefs (settings, best time). All values are clamped (`GameSettings`: volumes 0–1, sensitivity 0.25–2.5) and the best time is checked for > 0. | OK. |

## How to use the agent bridge now
1. Open the project, then *Clink > Agent Bridge > Enable on this PC*.
2. Turn it off again with *Clink > Agent Bridge > Disable on this PC* when no agent is working.
