# Changelog — Lifetopia World game client

Newest first. Versions follow `Tools/WebDeploy.config.psd1` (`GameVersion`). Details per milestone in `Progress/`.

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
