# M3.8-D — Optimization & QA Foundation (2026-12-04)

Status: **CLOSED 2026-12-04.** Founder acceptance 16/16 on Preview incl. phone (§11); committed and pushed, verified build from the approved commit on Preview (§13). Production is unchanged (`853aa120`, M3.7) until all of M3.8 is done.

## Founder decisions (2026-12-04)
- M3.8 is an official milestone, split into **M3.8-D** Optimization Foundation (this report), **M3.8-A** Visual & UI Polish (TextMeshPro approved), **M3.8-B** Character & Gameplay Animation (Maya and Kai move here), **M3.8-C** Audio System, and **M3.8 Final QA & Release** (after A, B and C).
- Unity CLI stays on 1.2.0 (no update). See "Limitations": the Windows package was updated outside this session.
- Preview deployment of the M3.8-D Local build approved after all checks pass. No production deploy.

## 1. Baseline and safety
| Item | Value |
|---|---|
| Git | `main` = `origin/main` = `5c21887`; only the local `Web.asset` modified at start |
| Production | `853aa120`, build `M3-07-20261203-2232`. MD5 of every production file equals the local build folder |
| M3.7 traceability finding | Production `version.json` says commit `6ba57a5`, dirty. The build was made before `e1ef1e1` was committed; the code inside equals `e1ef1e1` (file mtimes before the build start). Fixed for future builds (§3) |
| RAM | 8 GB laptop; builds only with the Editor closed, one at a time; never `-IgnoreLowMemory` |
| Backup | `../lifetopia-m3-8-d-backup-20261204/` (outside the repo): 535 local-only files (191 PNG incl. favicons + `.meta`, `GameplayPrototype.unity`, local data), local `Web.asset`, `.git/info/exclude`, `ProjectSettings/`, `EditorUserBuildSettings.asset`, `SHA256SUMS.txt` |
| Player saves | No production save touched. All browser tests run in Playwright's own isolated browser on the test origin `http://127.0.0.1:8765` or on the preview URL; Editor tests back up and restore the Editor's `lifetopia.save.*` keys |

Baseline player settings (Web profile): Brotli, no decompression fallback, engine code stripping on, managed stripping **Minimal**, IL2CPP **OptimizeSpeed**, code optimization **RuntimeSpeed**, exceptions ExplicitlyThrown, wasm2023 off, memory 32 MB initial / 2048 max geometric, quality Ultra, vSync 1, Linear colour space, Sprite Atlas V2.

## 2. Texture / import audit (190 PNG)
- All 190 sprites: Uncompressed RGBA32, no Web override, no mipmaps, bilinear, max size 2048, not readable. 106 are 128², 53 are 64², largest 384².
- **Compression evaluation** (all 190 textures encoded and Brotli-compressed, quality vs RGBA32):

| Format | Brotli size | RGB RMSE median / max | Alpha max error | Browser support here |
|---|---|---|---|---|
| RGBA32 (current) | 2.03 MiB | 0 / 0 | 0 | all |
| DXT5 (BC3) | 0.57 MiB | 7.9 / 19 | 18 | desktop (s3tc yes) |
| ASTC 4×4 | 0.90 MiB | 3.8 / 10.5 | 130 | phones; **no** on this desktop |
| ASTC 6×6 | 0.46 MiB | 8.5 / 21 | 218 | phones |
| ETC2 | 0.62 MiB | 7.2 / 17 | 25 | some phones; **no** on this desktop |

**Decision: keep RGBA32.** Saving is at most ~1.5 MiB, every compressed format shows measurable colour/alpha error on soft chibi edges, and one single format would make the other platform fall back to software decompression (more memory, slower; Unity manual). A dual build (DXT + ASTC, chosen in `index.html`) is the documented option for later (backlog T-67).
- **Sprite Atlas experiment (rejected, reverted):** four atlases (2048×1024 + 1024² + 1024² + 1024×512) ≈ 18 MiB GPU memory vs ≈ 7.9 MiB for the member sprites; tight packing did not help. Gain in the Editor: batches 33 → 30, draw calls 83 → 72, SetPass ~30 → ~22. Not worth the memory; the atlases (files created in this session) were deleted and the folder is listed in `.git/info/exclude`.
- Mipmaps: stay off (2D, fixed orthographic zoom). PPU, pivots, Y-sorting, colliders, tile seams, animations: untouched (no import setting changed).

## 3. Player / build settings changed (Web build profile only)
| Setting | Before | After | Why |
|---|---|---|---|
| Unity splash logo | `m_ShowUnitySplashLogo: 1` | `0` | Splash was disabled but the logo texture (2.7 MB, 25 % of textures) was still packed |
| IL2CPP code generation | OptimizeSpeed | **OptimizeSize** | smaller wasm |
| Managed stripping | Minimal | **High** | smaller wasm; save (JsonUtility), Input System, UI verified in the browser |
| Code optimization | RuntimeSpeed | **DiskSize** (no LTO) | smaller wasm, faster link on 8 GB |

Not changed on purpose: exception support (ExplicitlyThrown, keeps error messages), wasm2023 (off; browser support decision later), memory settings, quality.

`Web.asset` is local-only (T-2). **At commit time** the public Git version must receive the same four lines (`m_ShowUnitySplashLogo: 0`, `il2cppCodeGeneration WebGL: 1`, `managedStrippingLevel WebGL: 3`, `m_CodeOptimization: 2`) through the hash-object / update-index method in `HANDOVER.md` §5, never by staging the local file.

## 4. Traceability (`version.json` schema 2) and build label
- `Tools/LifetopiaWeb.psm1`: `Get-LtSourceState` (full + short SHA, branch, dirty files, dirty fingerprint, intentional local overrides with SHA-256, fingerprint of all Git-ignored local content under `Assets/`), `Get-LtProfileBuildConfig` (reads Release/Development and the three code settings from the build profile).
- `Tools/Build-Web.ps1`: snapshot **before** Unity starts; `version.json` now has `schema 2`, `channel` (Release/Development from the profile, not from config), `variant`, `contentMode`, `commit`, honest `dirty`, `source{commit, branch, dirty, dirtyFiles, dirtyFingerprint, sourceChangedDuringBuild}`, `localOverrides`, `localContent` (Local builds), `build{configuration, codeOptimization, il2cppCodeGeneration, managedStripping}`, `unity`. If source changes during the build, `dirty` becomes true.
- Intentional local config (`Web.asset`) and local art are recorded as `localOverrides` / `localContent` and do **not** make `dirty` true; uncommitted source does.
- `Tools/Deploy-Web.ps1`: the Cloudflare commit hash / dirty flag and `deploy-history.csv` now come from the build's `version.json` (not the Git state at deploy time).
- `WebDeploy.config.psd1`: version `0.3.8`, milestone `M3.8-D`, `Channel` key removed, `SourcePaths`, `LocalOverrideFiles`.
- Web template: the badge said "Development Build" on a Release build. Now `Release → "Playtest Build"`, `Development → "Development Build"`, plus version, milestone, date, commit and `+local` when dirty.
- Builds in this milestone are honestly `dirty: true` (13 uncommitted files: template + new PlayMode tests). **The final build from a verified commit is made after the founder approves the commit.**

## 5. Tests actually run
| Suite | Result |
|---|---|
| EditMode (existing) | **246/246** before and after the changes (Unity Test Runner via CLI) |
| PlayMode (new assembly `Lifetopia.Tests.PlayMode`) | **12/12** in the Editor (run time ~190 s, Editor unfocused). Console: 0 errors besides the one asserted below |
| Browser save compatibility M3.7 → M3.8-D | **Pass** (`Tools/E2E/save-compat-1-capture.js` on M3.7, then `save-compat-2-load.js` on the M3.8-D Local build, same test origin): "[Lifetopia] Save loaded", hotbar slot kept, coins kept, save rewritten readable, M3.7 save became the backup, 0 errors |
| Browser New Game (real clicks) | **Pass** (`Tools/E2E/new-game-flow.js`): Menu → New Game → Delete & Restart deletes main + backup, scene reloads with a fresh save (08:00, slot 1), page reload loads it, 0 errors |
| Public build smoke | Loads, placeholders, walking, 0 errors; no local art in the data (only public item IDs / placeholder keys matched local file names) |
| Preview smoke | 60 FPS, 0 errors, badge "Playtest Build v0.3.8 · M3.8-D · 2026-12-03 · 5c21887+local" |

PlayMode tests (FirstPlayable, public placeholder scene, so they run from a clean public clone): new game starter kit + first save; save/reload keeps coins, fish, hotbar, day and does not regrant starter items/furniture; farm plot persists; truncated main save → backup recovery; unreadable saves → new game with the corrupt copy kept; furniture placement persists; full tutorial quest through the real market/farm/decor services, reward 50 paid once and not again after reload (double-reward prevention); New Game from the menu deletes main + backup; house enter/exit (additive interior, input gate released); bag and market lock input and pause time; real M3.7 browser save fixture decodes and loads as `LoadedMain`.

Note: in the Editor, scenes loaded through `EditorSceneManager` have build index −1, so the New Game reload logs "Cannot load scene" there; the test asserts that log and reloads manually. The real reload is covered by the browser E2E above. Runtime code was not changed.

Not run: real phone (Android/iOS), gamepad, Safari, Firefox.

## 6. Size and performance — before vs after
| Build folder `Build/` | Before | After | Change |
|---|---|---|---|
| **Local** (original art) | `M3-07-20261203-2232`: **10.49 MiB** (10,998,314 B) | `M3-08-D-20261204-0122`: **8.12 MiB** (8,519,382 B) | **−22.5 %** |
| — wasm.br | 7,366,387 | 5,333,118 | −27.6 % |
| — data.br | 3,529,374 | 3,084,845 | −12.6 % (splash logo) |
| — framework.js.br | 75,570 | 74,436 | |
| **Public** (placeholder) | `M3-06-public-20261127-final`: 8.83 MiB | `M3-08-D-public-20261204-0114`: **6.47 MiB** | −26.7 % (older code base, rough comparison) |

Unity build report (uncompressed): Textures 11.4 MB → 8.7 MB, complete build 10.6 MB → 8.3 MB.

Browser, desktop, this laptop only (Chromium, Intel UHD, D3D11, localhost, 1280×720, 3 cold runs, isolated contexts):
| Metric | Before (M3.7) | After (M3.8-D) |
|---|---|---|
| Load (navigation → loading screen hidden), median | 1140 ms | **984 ms** |
| FPS idle / walking | 60 / 60 | **60 / 60** (worst frame ~17 ms) |
| Console errors | 0 | 0 |

Over the internet (one run each, same laptop, 2026-12-04): production M3.7 5105 ms, preview M3.8-D 4263–4304 ms; both 60 FPS.

**Emulation only (not a phone):** Chromium with 844×390, DPR 3, touch, CPU ×4, ~4 Mbit/s, 60 ms latency, 2 runs: load 26.8 s → **20.9 s**, idle ~37–39 → ~40 FPS. Phone FPS, memory and iOS are **not measured**.

Measurement note: one desktop run gave ~47 FPS / 3.9 s because another game tab was still running in the same browser; it was discarded and re-measured with that tab closed (noted in `perf-load-fps.js`).

Editor draw calls / texture memory were measured at baseline (draw calls 83, batches 33, SetPass 29–31, Lifetopia textures 5.96 MiB) and not re-measured: no import setting or scene changed, so they are unchanged by design.

## 7. Visual comparison
Local-only screenshots (`Documentation/Progress/M3-08-D-screenshots-local/`, excluded from Git): `compare_before_production_M3-7_1280.png` vs `compare_after_preview_M3-8-D_1280.png` (same viewport, same spawn) are identical apart from the build badge; also `after_browser_menu.png`, `after_browser_newgame_confirm.png`, `after_browser_public_build.png`, `after_preview_925d945c.png`, `before_village_spawn_editor.png`, `experiment_atlas_village_editor.png`.

## 8. Builds and deployment
| Item | Value |
|---|---|
| Public build | `M3-08-D-public-20261204-0114` (6.47 MiB `Build/`, Unity 7 min 34 s, verified) |
| Local build | `M3-08-D-20261204-0122` (8.12 MiB `Build/`, 8.27 MiB folder, verified) |
| Preview | **https://925d945c.lifetopia-play.pages.dev** (alias https://preview.lifetopia-play.pages.dev), deployment **`925d945c-bce5-4ade-b52e-e645f14ce0b3`**, source `5c21887`, dirty |
| Production | unchanged: `853aa120-590b-4905-bfd8-5e4ddd800ef3` (M3.7), checked by the deploy script and by `version.json` |

## 9. Files changed (uncommitted)
- Modified: `Assets/WebGLTemplates/LifetopiaResponsive/index.html`, `Tools/Build-Web.ps1`, `Tools/Deploy-Web.ps1`, `Tools/LifetopiaWeb.psm1`, `Tools/WebDeploy.config.psd1`; local only: `Assets/_Lifetopia/Settings/BuildProfiles/Web.asset` (never staged).
- New: `Assets/_Lifetopia/Tests/PlayMode/` (asmdef, `VillageSessionFixture.cs`, `SaveAndSessionPlayModeTests.cs`, `SaveCompatibilityPlayModeTests.cs`, `Fixtures/m37-browser-save-main.txt` — game state only, + `.meta`), `Tools/E2E/` (`perf-load-fps.js`, `perf-mobile-emulation.js`, `save-compat-1-capture.js`, `save-compat-2-load.js`, `new-game-flow.js`), `Tools/Web/serve_build.py` (stdlib only), this report, `CHANGELOG.md`; docs updated (roadmap, backlog, decisions, handover).
- Local only: `.git/info/exclude` (+ atlas folder, M3.8-D screenshots).
- Runtime gameplay code, economy and scenes: **not changed**.

## 10. Limitations and risks
- **Unity CLI is now 1.3.0**: the Windows package `UnityTechnologies.UnityCLI` was updated at 2026-12-03 22:11 by Windows/App Installer, not by this session. Founder decision needed (keep, or ask how to roll back / disable automatic app updates).
- High stripping can remove code reached only via reflection in future features; re-test save/load and new UI after every milestone (the E2E scripts make this quick).
- Builds are dirty until the commit is approved; the release build must be rebuilt from the approved commit.
- No real-phone or iOS measurement (G-1 still open). Emulation numbers are for comparing builds only.
- PlayMode suite takes ~3 minutes with the Editor unfocused; the Editor must be open for it.
- E2E click positions are tied to the 1280×720 layout of the current menu.

## 11. Founder acceptance (2026-12-04)
### Founder-reported manual playtest on Preview `925d945c` (build `M3-08-D-20261204-0122`) — 16/16 passed
Reported by the founder (not run by Claude): smooth loading; artwork quality not reduced; character and animations normal; inventory and hotbar; game time and day/night; farming; fishing; market buy & sell; housing and decorating; quest Island Starter; quest reward not received twice after reload; local save after reload; coins, inventory, crops and furniture saved; New Game with confirmation; display and controls comfortable on a phone; no crash or disruptive bug. Phone model, browser, FPS and memory were not recorded (G-1 stays open).

### Founder decisions
1. Keep Unity CLI 1.3.0 (works; closes T-71).
2. Keep IL2CPP Optimize Size, managed stripping High and Disk Size optimization.
3. Keep RGBA32 textures to protect artwork quality.
4. Postpone Sprite Atlas and texture compression until there is a need and stronger evidence of benefit.
5. Approve `version.json` schema 2 and the "Playtest Build" label.
6. Keep the PlayMode test assembly and the browser E2E tests.
7. Production stays on M3.7 until all of M3.8 is finished.
8. Commit + push of the safe M3.8-D changes to `origin/main` approved; a verified Local build from that commit may go to Cloudflare Preview after all checks.

## 13. Commit, verified build and closure (2026-12-04)
| Item | Value |
|---|---|
| Implementation commit | `4a61d53` feat(m3.8-d): web build optimization, build traceability and QA foundation |
| Documentation commit | `abcf23b` docs(m3.8-d): record founder acceptance 16/16 and decisions; add M3.8 milestone |
| Closure commit | docs + E2E script fixes, see `git log` (after `abcf23b`) |
| Push | `5c21887..abcf23b` to `origin/main` |
| Staging | explicit paths only (no `git add -A`). Public `Web.asset` = HEAD + the 4 optimization lines via `git hash-object -w` + `git update-index --cacheinfo` (no GameplayPrototype, `preloadedAssets` unchanged). Secret scan 559 files clean; 0 public references to local GUIDs; no PNG/scene/build/screenshot/backup staged. Test fixture checked: game state only (item ids, coins, clock, farm, house, quest), no personal data |
| **Verified Local build** | **`M3-08-D-20261204-0912-v`** from `abcf23b`: `Build/` 8,518,928 B (**8.12 MiB**), folder 8.27 MiB |
| version.json | schema 2, channel Release, commit `abcf23b` (`source.commit` = full SHA `abcf23b5c10d…`), **`dirty: false`** honestly (no uncommitted source in Assets/Packages/ProjectSettings), `localOverrides`: `Web.asset` (differs from commit, sha256 `35c1b607…`), `localContent`: 533 files (fingerprint `e52dc5b4…`), build Release / DiskSize / OptimizeSize / High |
| Same code as accepted build | `wasm.br`, `framework.js.br`, `loader.js` byte-identical to the accepted build `M3-08-D-20261204-0122`; `data.br` differs by 454 bytes (build metadata) |
| **Verified Public build** | **`M3-08-D-public-20261204-0916-v`** from `abcf23b`: `Build/` 6,781,945 B (**6.47 MiB**), `dirty: false`; loads, walk + bag, 0 errors, badge "Playtest Build v0.3.8 · M3.8-D · 2026-12-04 · abcf23b"; data contains no local art (only public item ids / placeholder keys match local file names) |
| Builds | One at a time, Editor closed; started only with ≥1.5 GB free RAM (the build script refused once at 1.47 GB; waited, no `-IgnoreLowMemory`) |
| **Preview** | **https://97a21f7b.lifetopia-play.pages.dev** (alias https://preview.lifetopia-play.pages.dev), deployment **`97a21f7b-6eb2-4208-bb7b-b7ddde93d785`**, source `abcf23b`, dirty false. Load 3.5 s over the internet, 60 FPS, 0 errors |
| Production | unchanged: `853aa120` (M3.7, build `M3-07-20261203-2232`) |

### Tests re-run on the approved commit / verified build
| Test | Result |
|---|---|
| EditMode (Unity batchmode, Editor closed) | **246/246** passed |
| PlayMode (Unity batchmode) | **12/12** passed (includes quest reward paid once + not again after reload, M3.7 save fixture, New Game, input lock) |
| Browser save compatibility M3.7 → verified build | **pass** (Save loaded, hotbar + coins kept, rewritten readable, M3.7 save → backup, 0 errors) — confirms High managed stripping does not break JsonUtility save/load |
| Browser New Game (real clicks) | **pass** |
| Browser load/FPS (desktop, localhost, 3 runs) | load median 1183 ms (laptop low on free RAM during the run), 60 / 60 FPS, 0 errors |

E2E script fixes made during this run (committed in the closure commit): `save-compat-1/2` clear the Playwright HTTP cache first (an earlier build's cached `index.html` pointed at a missing loader) and ignore the browser's own `/favicon.ico` 404 on the raw `version.json` page.

### Closure
M3.8-D is **closed**: founder acceptance 16/16 and the verified build passed every check. The verified build runs the same code as the accepted one, so no extra founder playtest is required; an optional quick look at the new preview is welcome. Production stays on M3.7 until all of M3.8 is done.

## 12. Recommended next step (written before acceptance)
Founder acceptance of the preview, then approval of the commit (stage explicitly, apply the four public `Web.asset` lines via hash-object). After that: rebuild the Local build from the approved commit. Then start **M3.8-A Visual & UI Polish** (TextMeshPro) only with founder instruction.
