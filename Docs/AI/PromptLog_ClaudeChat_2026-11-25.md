# Prompt log — Claude chat, 25 Nov 2026 (Bünyamin)

Tool: Claude (Anthropic), claude.ai chat with computer use and file access to this project on Bünyamin's PC.
Copy these rows into the team Prompt Log sheet and fill in "What we changed" yourselves.

| Time | Prompt (as typed) | What Claude did / result |
|---|---|---|
| 17:12 | "şimdi elinde böyle bir gdd ver plan var yani hemen hemen elinde her şey var … bunu ünity bağlayıp tek ve uzun promptla yaptıracak şekilde claude kode ve ya direkt bu chatten yapacak şekilde ayarlama plan çizim yapalım burdan vs de skill ve gerekli repoları indirirsin" (+ link to a find-skills guide) | Built a Claude Code + Unity MCP kit: CLAUDE.md, GAME_SPEC.md (GDD condensed), BUILD_PLAN.md (P0–P8 mapped to board cards), MASTER_PROMPT.md, prompt-log hook, Unity skills (MCP for Unity official skill + 10 MIT Unity skills), setup scripts; drew architecture and phase diagrams. |
| 17:32 | "şimdi adım adım ne yapmam gerekenş söyle" | Step-by-step setup instructions for Windows. |
| 18:22 | "şimdi sana tam yetki verirsem tüm bur süreci yapar mısın" | Used computer use + file access: cloned the repo, created branch feature/ai-build, asked which Unity version → team chose upgrade to 6000.4.2f1; wrote all gameplay scripts, editor builders and tests; generated prefabs and Scene_Game; ran tests. |
| 19:26 | "şu an meşgulum o yüzden yapıma devam et tam iznin var" | Continued alone: fixed test isolation, robot floating above floor, re-ran 29/29 tests incl. full run-through, Windows build, docs, local commits (no push). |

Notes for the honesty part of the course:
- Every script written in this session starts with `// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: <owner>`.
- The "Reviewed by" owner still has to actually review it.
