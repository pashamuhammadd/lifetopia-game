# Development roadmap — implementation gates

| Gate | Deliverable | Acceptance evidence |
| --- | --- | --- |
| M0 Foundation | Safe repo, docs, Web smoke scene/build | Actual CLI/editor ready; no compile errors; Git audit; desktop HTTP smoke and mobile if device available; pending tests noted |
| M1 FirstPlayable greybox | One player, camera, boundaries, keyboard + touch, interaction prompt | Play Mode & Web tests; no diagonal acceleration, no camera jitter, touch release, collision and focus; no gameplay economy |
| M2 Art calibration | One avatar, grass/path, palm, house, HUD; sample idle/walk | Check seam, scale, foot anchor, Y-sort, mobile readability and performance; founder approves art before mass production |
| M3 Gameplay | Farming, fishing, inventory, market, tutorial quest, local save | Tests for crop states, inventory capacity, transactions, one-time reward, reload/recovery |
| M3.8 Polish & release foundation | M3.8-D Optimization & QA Foundation → M3.8-A Visual & UI Polish (TextMeshPro) → M3.8-B Character & Gameplay Animation (incl. Maya, Kai) → M3.8-C Audio System → M3.8 Final QA & Release | D: before/after size + performance, PlayMode + browser E2E tests, save compatibility, Public and Local builds; Final QA only after A, B, C |
| M4 Vertical slice | 5–8 minute loop in tropical village | End-to-end browser tests, target 5 independent playtesters, log defects and actual device data |
| M5 Connected alpha | Shared Lifetopia Account, authoritative save, basic social integration | Auth audit, test environment, session/ownership/expiry tests, privacy review |
| M6 Online beta | Real-time plaza, chat, visit, reconnect | Server-authoritative movement/rewards, rate limits, reporting, moderation, load tests |
| M7 Optional Web3 | Wallet link, devnet ownership experiment | Security review, signed challenge, replay protection, no client secrets; no mainnet without approval |

## Status (2026-12-04)

| Gate | Status | Evidence |
| --- | --- | --- |
| M0 | Done, committed 09e19ca | `Progress/M0-foundation.md` |
| M1 | Done, committed 5104ce0 | `Progress/M1-first-playable.md` |
| M2 | **Closed as calibration milestone** (founder approved 2026-11-26) with accepted exceptions: 4-key walk, procedural idle, minor rendition change. Open gates before public release: real-phone test, art distribution rights. Art kept local. | `Progress/M2-A0-static.md`, `Progress/M2-art-calibration-final.md` |
| M3.1 Item, Inventory & Hotbar | **Approved by founder 2026-11-26**, committed 79cbae8. "1-5" text fix verified on Web (M3.2 build). Real phone: founder-reported playtest passed for inventory open/close and hotbar selection (2026-11-26); drag & drop on phone not reported. Pending: gamepad test. | `Progress/M3-01-inventory-hotbar.md` |
| M3.2 Game Time & Day/Night | **Approved by founder 2026-11-26** (incl. Web build 9.37 MiB). Real phone: founder-reported playtest passed (clock, day/night) 2026-11-26. Pending: gamepad. | `Progress/M3-02-game-time.md` |
| M3.2-D Cloudflare Web Deployment Foundation | **Completed and approved by founder 2026-11-26.** (M3.2 production was deployment `002b0658`, now the M3.3 rollback target) (original-art build `M3-02-20261126-1527`, via `Deploy-Web.ps1`); rollback target `2cbfb971`. Founder-reported real-phone playtest 10/10 passed. | `Progress/M3-02-D-cloudflare-deployment.md`, `WEB-DEPLOYMENT.md` |
| M3.3 Farming + Gameplay Asset Pack 01 A/B | **Completed and approved by founder 2026-11-26.** Production `play.lifetopiaworld.io` = deployment `6cd1a5bf` (Build `M3-03-20261126-1741`); rollback target `002b0658`. Founder-reported playtest (preview + real phone) 12/12. Follow-ups: T-41 plot save, T-42 action animations, T-45 SFX, V-3 gamepad, G-1 device metrics. | `Progress/M3-03-farming.md` |
| M3.4 Fishing + Environment (Asset Pack 01 C/D/E) | **Closed 2026-11-26.** Dual-grid terrain/shore, market stall + info sign art, decorations, south beach + 2x3 dock (world to y -15), fishing mini game with existing rod/fish, game time keeps running while fishing. EditMode 176/176; founder-reported manual playtest on Preview incl. real phone 15/15. Code `7a7ee0b`; production `5784f2eb` (build `M3-04-20261126-2103`); rollback `6cd1a5bf`. Deployment details: `WEB-DEPLOYMENT.md` | `Progress/M3-04-fishing.md` |
| M3.5 Market & Economy (NPC Asset Pack 01) | **Closed 2026-11-26.** Rio NPC at the stall, Rio's Market Buy/Sell UI, atomic economy on existing wallet/inventory (baseline seed 10 / fruit 18 / fish 12). EditMode 204/204; founder-reported manual playtest on Preview incl. real phone 16/16. Code `4bc582f`; production `94abb7f9` (build `M3-05-20261126-2211`); rollback `5784f2eb`. Deployment details: `WEB-DEPLOYMENT.md` | `Progress/M3-05-market.md` |
| M3.6 Housing System (Housing Asset Pack 01) | **Closed 2026-11-27** (founder acceptance 18/18). Code `61b7e6c`; production `8c7e39de` (build `M3-06-20261127-1037`); rollback `94abb7f9`. Starter house interior (separate additive scene, 8 x 8), Living/Decorating Mode, grid placement with exit reachability, move/rotate(bed)/store, furniture in Rio's Market (prices = baseline), adaptive camera + responsive HUD, session state across scenes. EditMode 230/230; Public build `M3-06-public-20261127-final` verified | `Progress/M3-06-housing.md` |
| M3.7 Quest & Local Save | **Closed 2026-12-03** (founder acceptance 20/20 on production incl. real phone). Code `e1ef1e1`. Local browser save (Supabase-ready interface, cloud save stays M5), main/backup slots, validation and recovery, auto-save, New Game; tutorial quest Island Starter (8 steps, 50 coins once), quest tracker and game menu. EditMode 246/246. Local build `M3-07-20261203-2232` (10.63 MiB) tested in Chromium. Production `853aa120` (2026-12-03, founder instruction, no preview); rollback `a063dbd4` | `Progress/M3-07-quest-save.md` |
| M3.8-D Optimization & QA Foundation | **Closed 2026-12-04** (founder acceptance 16/16 on Preview incl. phone). Code `4a61d53`, docs `abcf23b`; verified build `M3-08-D-20261204-0912-v` (8.12 MiB, `dirty:false`) on Preview `97a21f7b`; Public `M3-08-D-public-20261204-0916-v` (6.47 MiB). Production stays M3.7 until all of M3.8 is done. Local build 10.49 → 8.12 MiB (`M3-08-D-20261204-0122`), Public 6.47 MiB; IL2CPP OptimizeSize, stripping High, code DiskSize, splash logo removed; textures stay RGBA32 (measured), atlas rejected (measured). `version.json` schema 2 + "Playtest Build" label. EditMode 246/246, new PlayMode 12/12, browser E2E (M3.7 save compatibility, New Game). Preview `925d945c`; production unchanged `853aa120` | `Progress/M3-08-D-optimization.md` |
| M3.8-A Visual & UI Polish | Not started (TextMeshPro approved 2026-12-04) | — |
| M3.8-B Character & Gameplay Animation | Not started (includes Maya and Kai) | — |
| M3.8-C Audio System | Not started | — |
| M3.8 Final QA & Release | Not started (after A, B, C) | — |
| M4 Vertical slice | Not started (M3 gameplay complete; requires founder go-ahead and scope) | `HANDOVER.md` |

M0 is the only task authorized by the foundation prompt. No commitment to fixed delivery dates. M2 and M3 can iterate, but do not mass-produce sprites until calibration passes. Keep a dated milestone report in `Documentation/Progress/` with actual tests and screenshots approved for public release. Check previous grant agreement before changing milestones or live game.
