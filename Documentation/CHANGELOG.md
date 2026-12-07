# Changelog — Lifetopia World game client

Newest first. Versions follow `Tools/WebDeploy.config.psd1` (`GameVersion`). Details per milestone in `Progress/`.

## 0.3.8 — M3.8-C Audio System (accepted by founder 2026-12-07: Audio Asset Acceptance v03 5/5, in-game Audio Acceptance 22/22, GeneralUser GS Audio Acceptance 4/4, founder-reported; no deployment; production stays M3.7)
- Acceptance build `M3-8-C-20261207-0147` (Local, 16.35 MiB, dirty) and `M3-8-C-20261207-0139` (Public, 7.02 MiB). Local size accepted; temporary Local build limit 19 MiB.
- BGM replaced by GeneralUser GS 2.0.3 renders of the same score (same names, lengths, loops, −18 LUFS); TimGM6mb renders retired (rights not confirmable). All 44 audio files CLEARED with documented evidence. Credit: "Instruments: GeneralUser GS by S. Christian Collins".
- Deployment safety: `version.json` records the audio set (path + SHA-256 + fingerprint + credits); `Deploy-Web.ps1` refuses audio that is not CLEARED in `Tools/AudioLicenseRegister.json` and needs `-AudioApproved <fingerprint>` (Preview and production); `Tools/Tests/Test-AudioDeployGuard.ps1`.
- SAVE-4: save written by M3.8-C opens in M3.7 and back without loss or double reward (`Tools/E2E/save4-*.js`).
- Closed technically 2026-12-07: commit `cb5d046` (pushed); verified builds `M3-08-C-20261207-1519-v` (Local, 16.34 MiB, dirty false, audio fingerprint `eae4614a…5f24`) and `M3-08-C-public-20261207-1521-v` (Public, 7.02 MiB); automated Final QA passed (EditMode 315/315, PlayMode 30/30 ×3, guard 17/17, browser E2E incl. full quest, night music, SAVE-4 on the final build, Edge smoke) — `Progress/M3-08-final-qa.md`. New QA scripts `Tools/E2E/m38-final-*.js`.
- Preview `5bffdbaa` (2026-12-07) of the verified build; **Final Founder Acceptance 38/38** (founder-reported: desktop 12/12 + 10/10, real Android Chrome 14/14, final 2/2); GO for production release. iOS Safari, phone silent mode and Firefox not tested.
- **Released to production 2026-12-07:** https://play.lifetopiaworld.io = deployment `655e0af6-78dd-4cc7-bcdc-7aba6ec97335` (same files as Preview `5bffdbaa`); previous production `853aa120` (M3.7) is the rollback target. Production smoke test 0 errors; M3.7 save opens in v0.3.8 on the production origin. M3.8 closed.
### Added
- Audio system (`Scripts/Audio/`): AudioManager with mixer groups Master/Music/Ambience/SFX, context music (Home > Night > Beach > Village, 2 s crossfade, no restart on menus), ambience layers, fixed SFX pool, footsteps per surface (grass/dirt, sand, wood), cues for farming (contact frames), fishing (reel loop stops on every exit), market, housing, NPC dialogue, quest, new day and UI.
- Audio starts after the first input; pauses while the tab is hidden or unfocused.
- Game Menu → Settings: Music, Ambience, Sound Effects sliders, Mute All, Reset to Default, Back (defaults 65/45/80 %, saved in `lifetopia.settings.audio`, kept by New Game, not part of the save schema).
- Public build: same system without audio clips (silent, no errors).
### Tests
- EditMode 315 (36 new), PlayMode 30 (13 new); browser E2E `Tools/E2E/m38c-*.js`.

## 0.3.8 — M3.8-B Character & Gameplay Animation (closed 2026-12-06; accepted by founder 42/42: initial 28/28 on Preview `a645ae89` + direction revision 14/14 on Preview `531f36c5`, founder-reported; Preview only, production stays M3.7 until all of M3.8 is done)
- Verified build `M3-08-B-20261206-2211-v` from `81bee7d` (dirty false) on Preview `0508ace8`; Public `M3-08-B-public-20261206-2209-v` (6,82 MiB). M3.8-C audio readiness written (no implementation).
### Revision (2026-12-06)
- Farm poses (hoe, plant, water, harvest) face the plot actually worked (player → plot, larger axis wins; dead zone 0.4 keeps the current facing); the player turns to the plot. Targeting, reach and rules unchanged.
- Fishing poses face the bobber: right-facing cast/wait/reel/catch/fail from local Animation Pack 03 (18 PNG, PPU 60 to match the idle size); the line starts at the per-frame right rod tip. Timing, difficulty and rewards unchanged.
- Cancelling fishing hides the line, bobber and ripple at once.
- Tests: EditMode 279, PlayMode 17; E2E `m38b-farm-sides.js`, `m38b-fishing-flow.js`, `m38b-mobile-touch.js`.
### Added
- Player action poses (local Animation Pack 02, cut-out): hoe/plant/water/harvest in 4 directions after a successful farm action; cast/wait/reel/catch/fail while fishing, following the fishing states. Visual only: rules, rewards and saves are unchanged and never repeated by an animation.
- Fishing line starts at the rod tip of the shown frame (one line, one bobber).
- Lightweight sprite VFX (pooled, no particles): soil, water, harvest sparkle, reward sparkle.
- Maya (near the Welcome board) and Kai (near the dock) with English dialogue and portraits; Rio, Maya and Kai breathe while idle.
- Dialogue box shows an optional speaker portrait; signs keep the approved layout.
### Tests
- EditMode 276 (13 new), PlayMode 15 (3 new); browser E2E `Tools/E2E/m38b-actions-flow.js`.

## 0.3.8 — M3.8-A Visual & UI Polish (closed 2026-12-05; accepted by founder 20/20 on Preview `7486510f`, calibration 15/15; verified build `M3-08-A-20261205-0415-v` from `d128735` on Preview `97dd0e53`; Preview only, production stays M3.7 until all of M3.8 is done)
### Calibration (accepted by founder 15/15, founder-reported)
- HUD 20 % smaller on desktop via one shared reference resolution 1600x900 (`HudScale`); phones keep a readable minimum (0.52 CSS px per reference px).
- Outdoor camera shows 10 % more world (orthographic size 6.05); interior adaptive camera unchanged.
- Touch hit areas at least 44 CSS px (`TouchHitAreas`); new generated joystick and Interact button art.
### Changed
- All game UI text uses TextMeshPro: Fredoka SemiBold for headings and primary buttons, Nunito Sans for body text (OFL 1.1, static SDF atlases, no missing glyphs).
- Local build: UI Asset Pack 02 frames (9-slice panels, buttons with pressed/disabled states, slots, rows, tabs, toast, dialogue panel and nameplate, quest panel, progress bars) and icons (menu, save status, help, keyboard, chevrons, plus/minus, play, restart, sunrise/sunset, dialogue next, quest bullet/complete). Public build keeps its code-drawn placeholder look.
- Game menu: icon menu button, stacked Resume / Controls / New Game, a read-only Controls view, save status icon.
- Quest tracker: panel art, step marker, collapse chevron, visual step progress bar.
- Keyboard hint: keyboard icon, tap/click to collapse.
### Not changed
- Gameplay, economy, quest rules, save format, item icons, portraits and world art. M3.8-D build settings kept.

## 0.3.8 — M3.8-D Optimization & QA Foundation (closed 2026-12-04; accepted by founder 16/16; verified build `M3-08-D-20261204-0912-v` from `abcf23b` on Preview `97a21f7b`; not on production until all of M3.8 is done)
### Changed
- Web build is smaller: Local build `Build/` 10.49 → 8.12 MiB (−22.5 %), Public 6.47 MiB. IL2CPP Optimize Size, managed stripping High, code optimization Disk Size, unused Unity splash logo texture removed.
- Build badge: Release builds show "Playtest Build" (was always "Development Build"), with version, milestone, date, commit and `+local` for uncommitted source.
- `version.json` schema 2: honest `dirty` flag, full source record (dirty files, fingerprints), intentional local config and local art listed separately, build settings recorded. Deploy history uses the build's own commit.
### Added
- PlayMode test assembly (`Lifetopia.Tests.PlayMode`, 12 tests) including a real M3.7 save compatibility fixture.
- Browser E2E scripts (`Tools/E2E/`): load/FPS probe, phone emulation probe, M3.7 → new build save compatibility, New Game flow. Local Brotli test server `Tools/Web/serve_build.py`.
### Not changed
- Gameplay, economy, scenes, art and save format. Texture import settings kept (measured, see report).

## 0.3.7 — M3.7 Quest & Local Save (production 2026-12-03, deployment `853aa120`)
- Local browser save (main + backup, validation, recovery, auto-save, New Game), tutorial quest Island Starter (50 coins once), quest tracker and game menu.

## 0.3.6 — M3.6 Housing System (2026-11-27)
- Starter house interior, Decorating mode, furniture in Rio's Market.

## 0.3.5 and earlier — M3.5 Market, M3.4 Fishing, M3.3 Farming, M3.2 Game time + Cloudflare deployment, M3.1 Inventory
- See `DEVELOPMENT-ROADMAP.md` (status table) and the reports in `Progress/`.
