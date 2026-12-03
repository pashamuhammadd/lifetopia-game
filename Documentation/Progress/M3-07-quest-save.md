# M3.7 Quest & Local Save — progress report

Status: **M3.7 CLOSED 2026-12-03** — founder-reported playtest on production incl. real phone **20/20**. Code `e1ef1e1` (pushed to `main`); production `853aa120` (build `M3-07-20261203-2232`, deployed 2026-12-03 on founder instruction without a Preview); rollback target `a063dbd4`.

## Founder decisions (2026-12-03)
- Save: **local first, Supabase-ready** — local browser save behind a store interface; cloud save stays in M5 together with the shared Lifetopia Account and server-owned economy (`PLATFORM-INTEGRATION.md`). No Supabase access in this milestone.
- Tutorial quest one-time reward: **50 coins**.

## What was built
### Local save (`Lifetopia.SaveSystem`)
- `SaveData` v1: one save combining the existing validated snapshots — `PlayerProfileData` (coins, 12 slots, hotbar, starter flag), `GameClockData` (day, minute, active play seconds), `FarmFieldData` (6 plots, relative growth), `HouseLayoutData` (placements, starter flag), `QuestStateData`. No Unity references, no real-world timestamps (nothing grows while the game is closed). Player position is not saved: a loaded game starts at the village spawn.
- `SaveCodec`: envelope `{format, checksum, body}`; FNV-1a checksum detects truncated/damaged writes (not security — a local save can be edited by its player). Decode results: Empty, Malformed, ChecksumMismatch, UnsupportedVersion, Incomplete.
- `SaveSlots`: main + backup. Each write first moves the previous good save to `backup`, then writes `main`; load tries main, then backup; every candidate must decode AND pass full validation (unknown items, impossible quantities, invalid clock, bad farm data, overlapping furniture / blocked door, invalid quest state). Nothing usable → new game, damaged text kept in `corrupt`.
- `ISaveStore` + `PlayerPrefsSaveStore` (browser IndexedDB on Web, `PlayerPrefs.Save()` after each write, never throws, 256 K char cap). M5 can add an authenticated cloud store behind the same interface; local saves are never promoted into an online economy.
- `SaveGameHost` (village scene, `GameSystems`, execution order -200): validates the whole save on scratch copies before any host initialises, then hands parts to the hosts (`PlayerProfileHost.UseLoadedProfile`, `GameClockHost.TryRestoreState`, `HousingSessionHost.SetPendingLayout`, `FarmFieldHost.SetPendingState`, `QuestHost.TryRestoreState`). Starter kit and starter furniture are only granted for a new game (flags travel in the save).
- Auto-save: event-driven dirty flag (bag, coins, hotbar, farm, house, quest, house enter/exit) written after 1.5 s quiet; quest changes almost immediately; periodic 30 s (clock, growing crops); immediately on focus loss/tab hidden and app pause. New game is written on its first frame.
- Player messages: storage blocked/full, damaged save restored from backup, unreadable save → new game.

### Tutorial quest (`Lifetopia.Quests`)
- `QuestDefinition` (ScriptableObject) `Data/Quests/Quest_TutorialIslandStarter.asset` — "Island Starter", 8 ordered steps, reward 50 coins:
  1 Talk to Rio · 2 Till a plot · 3 Plant seeds · 4 Water · 5 Harvest · 6 Sell to Rio · 7 Buy furniture · 8 Place furniture at home.
- `QuestProgress` (pure C#): events count only for the active step; past/future objectives ignored; completion fires once; `TryClaimReward` pays once, a failed payment (wallet full) is retried later; strict validation of saved state.
- `QuestHost`: listens to `MarketPanelUI.Opened`/`Traded` (new forwarding event), `FarmFieldHost.ActionPerformed` (new), `HouseDecorService.Placed` (new, only pieces placed from the bag). Reward is paid into the existing wallet; the claimed flag is saved together with those coins, so reload can never pay twice.

### UI (code-built, Art Bible colours, own overlay canvases, safe area, `CanvasMinScale` 0.62)
- `QuestHud`: tracker top-left under the controls hint (title, step counter, instruction); tap toggles a compact view; hidden while any modal blocks gameplay; shows "Quest complete! +50 coins" for 6 s, then hides for good.
- `GameMenuUI`: "Menu" button left of the time HUD → save status ("Progress saved on this device N s ago") + **New Game** with confirmation ("Delete & Restart"); pauses time and blocks gameplay like the bag; Esc closes; hidden while another modal is open.
- `UiBuild`: shared helpers for code-built HUD pieces.

### Scenes
- `GameplayPrototype` (local) and `FirstPlayable` (public): `QuestHost` + `SaveGameHost` on `GameSystems`, new `QuestUI` and `GameMenuUI` objects; wired by an Editor script (serialized references, scenes saved via `EditorSceneManager`).
- Build version 0.3.7 / M3.7 (`Tools/WebDeploy.config.psd1`).

## Tests actually run
- EditMode **246/246 passed** (230 existing + 16 new `SaveAndQuestTests`: codec round trip and rejections, checksum, slots main/backup/corrupt/storage failure/delete, full combined restore of profile+clock+farm+house+quest, starter flag, quest order/once/reward once/retry/invalid data, definition validation). Console after compile: 0 errors, 0 warnings. Re-run after the last code change (initial-save fix) in Unity batch mode on 2026-12-03: 246 passed, 0 failed, exit 0.
- Editor Play Mode (GameplayPrototype, scripted via Unity MCP; editor PlayerPrefs cleaned afterwards):
  - New game → save written; quest step + coins changed → reload → `LoadedMain`, step and coins kept, starter kit not granted again.
  - Menu → New Game → confirm: save deleted, scene reloaded, 100 coins, 3 starter furniture, quest step 1, new save written, gate unblocked.
  - Real event paths: opening Rio's market completes "Talk to Rio" (tracker hides while the market is open); Hoe on plot 0 completes "Till"; market Sell → step 6; Buy stool → step 7; place stool in the house → complete; coins 100 + 18 − 25 + 50 = **143** exactly.
  - Completion shows "Quest complete! +50 coins"; reload → reward not paid again, tracker hidden.
  - Damaged main (checksum) + garbage backup → new game, toast "Saved progress could not be loaded. A new game was started.", damaged copy kept, 0 errors.
- Browser (Local Web build `M3-07-20261203-2232`, 10.63 MiB, `Verify-WebBuild` passed; served locally, Playwright Chromium 1280x720 and 844x390):
  - Loads with quest tracker "Quest: Island Starter 1/8" and Menu button; 0 console errors (only known WebGL `getInternalformatParameter`, AudioContext-before-gesture and Unity `JS_FileSystem_Sync` deprecation warnings).
  - Selected hotbar slot 3 with the keyboard → page reload → `[Lifetopia] Save loaded (write #2)`, slot 3 still selected, clock continued (08:34 → 08:45 instead of restarting at 08:00). Save lives in IndexedDB `/idbfs`.
  - Real mouse clicks: Menu → New Game → "Delete & Restart" → new game (clock 08:06, slot 1, quest 1/8).
  - Phone-size landscape 844x390: Menu, clock, coins, bag and quest tracker readable, no overlap.
  - Not repeated in the browser: full quest run and damaged-save recovery (verified in the Editor above).

## Not done / limitations
- Not tested on a real phone or Safari iOS (G-1); menu tested with mouse clicks in desktop Chromium, not with real touch.
- Gamepad not tested (V-3).
- No PlayMode test assembly (T-18/T-65); Play Mode checks were scripted through MCP.
- Saves are per browser and device; clearing site data or private windows lose progress (expected for local save; cloud save is M5).
- The quest tracker and menu are placeholder UI (rounded panels, legacy font) pending final UI art.

## Production deployment (2026-12-03)
- Founder approved deploying straight to production (no M3.7 Preview was made; founder informed and chose production).
- `Deploy-Web.ps1 -Production -SkipBuild -BuildPath Builds/Web/M3-07-20261203-2232 -ArtworkApproved -ConfirmProduction lifetopia-play` → deployment `853aa120-590b-4905-bfd8-5e4ddd800ef3`; previous/rollback `a063dbd4-223a-4ac5-a883-15e8aaeb4076`.
- Post-deploy check reported one transient 404 for `wasm.br` on `play.lifetopiaworld.io` (200 on the deployment URL and `lifetopia-play.pages.dev`); re-checked about a minute later: 200, `version.json` = 0.3.7 / M3.7. Opened production in Chromium: game loads with quest tracker and Menu, 0 console errors.
- Real-phone playtest done by the founder afterwards (see below).

## Founder acceptance & closure (2026-12-03)
### Founder-reported manual playtest — 20/20 passed
Done **by the founder** on production `https://play.lifetopiaworld.io` (v0.3.7, build `M3-07-20261203-2232`), including a real phone. This is the founder's report, not a Claude measurement; phone model, browser, load time and performance numbers were not reported (backlog G-1).

| # | Check | Result |
|---|---|---|
| A1–A4 | Loads without error, quest tracker 1/8 + Menu; New Game resets to 100 coins / starter kit / 1/8; HUD pieces do not overlap (landscape + portrait); tracker tap toggles compact view | Pass |
| B5–B13 | Quest in order: Talk to Rio → Till → Plant → Water → Harvest → Sell (118) → Buy stool (93) → Place at home → "Quest complete! +50 coins" (143); message hides, tracker stays hidden | Pass |
| C14–C18 | Reload keeps coins 143, quest complete, reward not paid twice; stool, bag and hotbar kept; clock continues; planted crop kept after reload; progress kept after switching app / locking the phone | Pass |
| D19–D20 | Menu shows save status and pauses time, closing changes nothing; New Game → Delete & Restart resets and stays reset after reload | Pass |
| E (regression, not scored) | Fishing, bag/hotbar, house enter/exit + Decorating, day/night | Founder: "aman semuanya" |

### Release record
- Code: `e1ef1e1` feat(m3.7) on `main` (pushed). The production build was made from the working tree just before this commit (`version.json`: commit `6ba57a5`, `dirty: true`); the build itself was not rebuilt from `e1ef1e1`.
- Production `853aa120` (build `M3-07-20261203-2232`); rollback target `a063dbd4` (M3.6 + favicon, build `M3-06-20261202-1332`).
- No M3.7 Preview deployment (founder decision).

### Still open (carried in `BACKLOG.md`)
G-1 device metrics and iOS Safari; V-3 gamepad; T-18/T-65 PlayMode test assembly; quest tracker and menu are placeholder UI.
