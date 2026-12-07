# Decision register — 25 November 2026

## Approved direction
GDD 2.0 eight founder decisions remain binding. Later approved Island Explorer all-ages concept, neutral male/female base, 4-way turnaround and modular visual direction supersede earlier generic character concepts. Reference files in `reference/` are visual boards, not implementation deliverables. The character illustration should read young adult rather than child; no forced gender-locked cosmetics in future design. First prototype may use one baked male avatar; female and modular variations follow calibration. Both remain product goals.

## Technical reconciliation (validated at M2 — see M2 calibration decisions below)
| Topic | Original draft / later discussion | Working choice |
| --- | --- | --- |
| Character proportions | Art Bible 2–2.5 heads; later approved concept 2.5–3 heads | 2.5–3 heads, matching approved neutral base silhouette; calibrate at runtime |
| Walk frames | Art Bible 6; later turnaround 8 | 8 per direction, 8–10 fps starting point; verify smoothness, may simplify after test |
| Idle | 4 per direction | 4 per direction at ~4 fps |
| Character pivot | Art Bible foot point (64,16) bottom-left origin; presentation board says bottom center | Use actual foot anchor (64,16) on 128x128 padded canvas, normalized (0.5,0.125); feet align across frames. If canvas or padding revised, update all assets together. Do not set bottom edge pivot blindly. |
| Sheet rows | Art Bible D/L/R/U; later boards D/R/L/U | Canonical D,L,R,U in file order from top to bottom; explicit metadata, never infer direction from infographic labels |
| Runtime paths | Art Bible Assets/Art/Lifetopia; later foundation plan Assets/_Lifetopia | Assets/_Lifetopia/Art/...; references outside Assets |
| Scope | GDD vertical slice includes gameplay; later Prototype 0.1 is movement only | M1 first movement scene, M2 art calibration, M3–M4 full vertical slice |
| Input/portrait | PC and HP from start; landscape baseline | landscape first, test mobile; portrait rotate overlay implemented in M2 (see M2 decisions below) |
| Rendering | sprite 2.5D, no 3D world | Built-In 2D; orthographic camera, 64 PPU, 64px tiles, Bilinear, no mipmaps initially |

## Verified repository snapshot
GitHub main checked during kit preparation: public `lifetopia-game`; ProjectVersion 6000.3.29f1; manifest has `com.unity.pipeline` 1.0.1, Input System 1.20.1, 2D feature 2.0.2, Test Framework 1.6.0. Existing Unity .gitignore covers standard caches; .gitattributes uses LFS for images/audio and Unity YAML/text rules. Source links: https://github.com/pashamuhammadd/lifetopia-game/blob/main/Packages/manifest.json and https://github.com/pashamuhammadd/lifetopia-game/blob/main/.gitattributes . Local runtime and current branch must be rechecked by Claude. Earlier platform README describes shared identity; actual auth implementation not audited.

## Still open
Game economy numbers, map 40x40, NPC names, time cycle 24 min, 25 MB compressed target, 30/60 FPS targets remain draft, not guarantees. License, commercial distribution rights, privacy/moderation policy and prior grant milestone alignment require owner review. No claim of production readiness or grant approval.

## M2 calibration decisions — 26 November 2026 (founder approved)
M2 is closed as a **calibration milestone** with the exceptions below. The Art Bible / table above remain the
**final quality target**; the exceptions apply to the calibration assets only and are tracked in `BACKLOG.md`.

| Topic | Calibration result (accepted) | Final target (unchanged, backlog) |
| --- | --- | --- |
| Walk | 4 unique key poses per direction, each held 2 slots → 8 slots at 12 fps (6 pose changes/s) | 8 unique poses per direction, 8–10 fps starting point (table above) |
| Idle | 1 drawn pose + procedural anchored breathing (3 unique states, 4 slots at 4 fps) | 4 hand-drawn frames per direction at ~4 fps |
| Character rendition | A0-02 is a new rendition of the same male design; minor differences from the approved A0-01 static accepted | One consistent master design for all sheets |
| Walk vs input | Walk plays only with move intent **and** real Rigidbody speed ≥ 0.5 u/s; blocked → idle after 0.08 s; last facing kept on stop; no mirroring of L/R | Same rule |
| Import | Single sprites, Full Rect, 64 PPU, pivot (0.5, 0.125), Bilinear, Clamp, no mipmaps, uncompressed | Sprite Atlas + compression after transparency test (backlog) |
| Portrait | "Please rotate your device" overlay in the Web template on touch devices in portrait | Same; revisit if portrait gameplay is ever designed |
| Real phone | Not tested; **mandatory before any public release** | Android Chrome + iOS Safari minimum |
| Art distribution | A0/A0-02 PNGs are **local only**; never committed to a pushed branch or pushed without explicit founder approval | Owner rights review per asset |

## M3.1 implementation decisions — 26 November 2026 (founder approved)
| Topic | Working choice |
| --- | --- |
| Data vs state | Item definitions are immutable ScriptableObjects; inventory/hotbar/wallet are plain C# runtime state; saves use `PlayerProfileData` (IDs + numbers, versioned) |
| Item IDs | lower_snake_case, stable forever once released (e.g. `seed_tropical`) |
| Inventory rules | 12 slots, max 99 per stack, non-stackables one per slot; every operation all-or-nothing; full bag → message, nothing removed |
| Hotbar | 5 references to items in the inventory (no own quantities); one slot per item; cleared automatically at 0 |
| Tools | Category Tool is never consumed on use |
| Starter | 100 coins, 3 Tropical Seeds, Hoe, Watering Can, Fishing Rod; granted once (flag stored in save data) |
| Placeholder prices | Seeds buy 10 / crop 18 / fish 12 from GDD; other prices are test values, economy still draft |
| UI art | No new PNGs: rounded corners/shadows generated in code, category-coloured placeholder icons; final icons via the Icon field |
| Scenes | `FirstPlayable` (public greybox) carries the inventory test path; `GameplayPrototype` (copy of ArtCalibration) is local-only |
| UI text | ASCII only in UI strings until a licensed font is bundled (built-in Web font lacks e.g. en dash) |
| Web builds | Build once per milestone when features are stable; close the Unity Editor (or build in batchmode) on the 8 GB dev laptop |

## M3.8-A visual & UI polish decisions — 4 December 2026 (founder approved; **accepted: calibration 15/15 on 2026-12-04, final 20/20 on 2026-12-05**, both founder-reported on Preview)
| Topic | Working choice |
| --- | --- |
| Acceptance (founder-reported) | Calibration 15/15 (2026-12-04, builds `M3-8-A-20261204-1340`/`-1354`). Final 20/20 (2026-12-05, Preview `7486510f`, build `M3-8-A-20261204-1843`): HUD design, HUD size + camera distance, font readability, no clipped text/missing glyphs, hotbar + active slot, Backpack, Rio's Market + transactions, quest tracker, Game Menu, Resume/Controls, New Game confirmation, Fishing UI, Housing/Decorating UI, joystick on phone, no clipped buttons/panels on phone, local save after reload, no farming/fishing regression, no crash, Modern Tropical Cozy identity, founder satisfied |
| M3.8-B implementation (**accepted 42/42: 28/28 + revision 14/14, 2026-12-06**) | Animation Pack 02 is cut-out (not full-body) and local-only; poses are visual only and follow events after the rules ran (`FarmFieldHost.ActionSucceeded`, `FishingController.VisualStateChanged`); contact frame = VFX only; walking interrupts a farm pose; cast stretched to `castSeconds`; fishing poses Down only; rod tip per frame from the manifest feeds the existing line. Maya (3.6, 0.4); Kai moved to (-1.6, -7.9) because the proposed spot overlapped the rope fence. Dialogue portrait optional (signs keep the M3.8-A layout); ANIMATION-GUIDE lines split per sentence so none is truncated. NPC breathing without blinks |
| M3.8-B direction revision (2026-12-06, founder requested; **accepted 14/14**) | Farm poses face the plot worked (player → plot centre, larger axis wins, dead zone 0.4 keeps facing), player turns via `PlayerFacing.Face`; facing stays presentation only (targeting unchanged). Fishing poses face the bobber using per-direction frames + rod tips (`rodTipsRight` …), fallback Down when art is missing; fishing does not change facing. Side art = Animation Pack 03 (founder option 1), local only; imported at **PPU 60 instead of the requested 64** because the pack is ~7 % smaller than the idle (measured). Cancelled fishing hides line/bobber/ripple |
| **M3.8-B founder decisions (2026-12-06, final)** | Animation Pack 02 and 03 approved (local only, never in GitHub). **PPU 60 approved only for the Pack 03 side-fishing sprites**; all other world/character sprites stay PPU 64. Farming auto-faces the target plot; fishing faces right at the current dock. Rio/Maya/Kai positions, dialogue, portraits and idle approved; all gameplay VFX approved; small face/hair differences in fishing sprites accepted. Backlog: full-body animation, NPC blinks, more fishing directions, hoe Down polish. No further visual revisions in M3.8-B |
| **UI baseline (from M3.8-A)** | HUD desktop 0.8x; mobile minimum scale 0.52; outdoor camera orthographic size 6.05; canvas reference 1600x900 (match 0.5); approved touch hit areas (min 44 CSS px) and generated joystick/Interact; Modern Tropical Cozy UI; TextMeshPro with Fredoka SemiBold + Nunito Sans; UI Asset Pack 02 (local art, public procedural fallback). Changes to this baseline need founder approval |
| Calibration (accepted 15/15, founder-reported, 2026-12-04) | Kept as baseline: HUD 0.8x via shared `HudScale` reference 1600x900 (match 0.5), mobile minimum 0.52 CSS px per reference px, outdoor camera orthographic size 6.05, `TouchHitAreas` (min 44 CSS px), generated joystick/interact skin (`TouchControlSprites`), interior adaptive camera unchanged. **Do not shrink the HUD again** |
| Fonts | TextMeshPro (in com.unity.ugui 2.0, no new package). **Fredoka SemiBold** for headings and primary buttons, **Nunito Sans** Regular/Bold/Italic for body text. OFL 1.1, official sources, hashes in `Assets/_Lifetopia/Fonts/README.md`. Static SDF atlases 512x512 (105 glyphs, none missing), no fallback, no emoji/sprite asset, trimmed TMP Essentials. Minimum auto-size 16 reference px |
| UI Asset Pack 02 | Imported locally only (`Assets/_Lifetopia/Art/UIPack02/`, 56 PNG, SHA-256 checked against the manifest, excluded from Git). 9-slice borders from the manifest, PPU 100, uncompressed, no mipmaps. World PPU unchanged |
| Skin pattern | `UiSkin` ScriptableObject (local `Data/LocalArt/UiSkinPack02.asset`) registered by `LocalArtBindings`; tracked prefabs/scenes only name roles through `UiSkinPart`. Without a skin (public build) the existing procedural look stays. Buttons use Sprite Swap for pressed/disabled |
| Joystick | Batch N (pack joystick/interact) compared with the approved generated skin: Batch N base is opaque and plain and hides the world, so **the approved generated skin is kept**. Batch N stays imported and can be enabled later (`UiSkin` touch sprites) |
| Not added | No fake Settings/Audio controls (audio is M3.8-C). No new gameplay, economy, quest or save-schema change. Item icons, portraits and world art unchanged |
| Game menu | Icon menu button; Resume / Controls / New Game stacked; read-only Controls view; New Game confirmation unchanged in behaviour |

## M3.8-D optimization & QA decisions — 4 December 2026 (founder approved; accepted 16/16)
| Topic | Working choice |
| --- | --- |
| M3.8 structure | Official milestone: M3.8-D Optimization & QA Foundation → M3.8-A Visual & UI Polish (TextMeshPro approved) → M3.8-B Character & Gameplay Animation (Maya and Kai move here) → M3.8-C Audio System → M3.8 Final QA & Release (only after A, B, C). M4 not started |
| Unity CLI | Founder first asked to stay on 1.2.0; Windows updated the package to 1.3.0 outside the session. **Founder decision 2026-12-04: keep 1.3.0 (works)** |
| Web code settings | IL2CPP OptimizeSize, managed stripping High, code optimization DiskSize (no LTO), splash logo off. Exceptions (ExplicitlyThrown), wasm2023 (off), memory and quality unchanged |
| Textures | **Founder: keep RGBA32** for artwork quality (measured: compression error on soft edges and alpha; a single format forces software fallback on the other platform). Sprite Atlas and texture compression postponed until there is a need and stronger evidence of benefit (T-67) |
| Sprite Atlas | Not used (measured: ≈18 MiB atlas pages vs ≈7.9 MiB sprites for 3 fewer batches) |
| version.json | Schema 2: honest `dirty` from uncommitted source; intentional local config (`Web.asset`) and local art recorded separately as `localOverrides` / `localContent` with SHA-256 fingerprints; channel from the build profile; deploy record uses the build's own commit/dirty |
| Build label | Release builds show "Playtest Build", development builds "Development Build"; `+local` marks a dirty source |
| Release build | The build for acceptance/production must come from the commit the founder approved; builds before that are labelled dirty |
| Tests | PlayMode tests use the public FirstPlayable scene so they run from a clean public clone; Editor save keys are backed up and restored; browser tests run only in Playwright's isolated browser on a local test origin or the preview URL, never on a player's browser or production save |
| Preview / production | Founder approved the M3.8-D Local build on Cloudflare Preview after all checks. **Production stays on M3.7 (`853aa120`) until all of M3.8 is finished** |
| Kept (founder 2026-12-04) | IL2CPP Optimize Size, stripping High, Disk Size; `version.json` schema 2 + "Playtest Build" label; PlayMode test assembly + browser E2E tests |

## M3.7 quest & local save decisions — 3 December 2026 (founder approved; accepted 20/20, milestone closed)
| Topic | Decision |
|---|---|
| Save location | Local browser save first (PlayerPrefs → IndexedDB on Web) behind `ISaveStore`; **no Supabase in M3.7**. Cloud save moves with the shared Lifetopia Account to M5, where the server owns coins/inventory/rewards; local saves are never promoted into an online economy |
| Save format | `SaveData` v1 = profile + clock + farm + house + quest snapshots; envelope with FNV-1a checksum; main + backup slots; whole save validated before use, otherwise backup, otherwise new game (damaged copy kept) |
| Not saved | Player position (load starts at the village spawn); no real-world timestamps, nothing progresses while closed |
| Auto-save | Event-driven (1.5 s quiet), quest changes at once, every 30 s, on focus loss/tab hidden |
| New Game | Menu → New Game → "Delete & Restart" confirmation; deletes the local save and reloads |
| Tutorial quest | "Island Starter", 8 ordered steps (Rio → till → plant → water → harvest → sell → buy furniture → place at home); only events during the active step count |
| Quest reward | **50 coins, once** (founder decision); claimed flag saved with the coins |

## M3.6 housing & decorating decisions — 27 November 2026 (founder approved; accepted 18/18, milestone closed)
| Topic | Working choice |
| --- | --- |
| Scope change | GDD 2.0 limited decoration in alpha; founder approved (M3.6 prompt) a basic decorating system now: Living/Decorating Mode, grid placement, move, rotate (validated sprite variants only), store, furniture in Rio's Market. Still out of scope: extra properties, house themes B/C (Coastal/Forest = expansion references only), multiplayer, database, Web3, cross-reload persistence |
| Scene model | Separate scene `HomeInterior.unity` (tracked, art-free) loaded **additively** at a far offset (200, 0); the village scene stays loaded, so profile/wallet/hotbar/clock/farm/HUD/player/camera exist exactly once and crops keep growing on `ActivePlaySeconds`. Leaving unloads the interior. Session layout lives in `HousingSessionHost` (village scene) |
| Art binding | One interior scene for both variants: the village scene passes a `HousingVisualSet` (local asset, local scene only) to the interior; public build passes none → labelled greybox. No local GUID in tracked files |
| Room | 8 x 8 logical cells, 1 unit/cell, PPU 64; origin SW, x east, y north; back wall 1.5 u, side posts and low front cutaway with a 2-cell door opening (cells x 3-4). Exit cells (3,0),(4,0) and spawn cells (3,1),(4,1) are reserved for every layer |
| Entry/exit | Enter: Interact at the existing house door ("Enter Home"), house position unchanged. Exit: walk out through the opening (trigger) or the HUD Exit button. Fade 0.2 s, input locked, one transition at a time + 0.6 s cooldown; game time keeps running during the fade |
| Starter furniture | Placed once per session, never added to the bag: Tropical Bed north (0,5), Wooden Table north (4,4), Wooden Stool north (5,2) (manifest proposal) |
| Item IDs | Existing `furniture_wooden_stool` reused. New: `furniture_bed`, `furniture_table`, `furniture_rug_oval`, `furniture_monstera`, `furniture_bookshelf`, `furniture_wardrobe` (non-stackable, 1 slot each). Reserve art (chair, chest, rug_rect, lantern, vase, hibiscus, palm, small plant, basket, shell, door/window variants) imported but has no item/price |
| Placement rules | Footprint from data, never PNG size; anchor front-centre (rugs: centre); two layers (Object, Floor=rug): no overlap within a layer, rug may lie under furniture; solid pieces not on the player's cells; after any solid placement every free cell must 4-connect to the exit (flood fill) so nobody can be trapped or cut off. Collider = footprint inset 0.06 |
| Atomicity | `HouseDecorService`: place consumes exactly 1 item; move/rotate keeps the instance and the old spot until a valid confirm; store only if the bag accepts (full bag → piece stays); re-entrant calls refused; one confirm per frame + 0.25 s cooldown. Cancel never changes anything |
| Rotation | Only the bed (north ↔ west, 1x2 ↔ 2x1) using the delivered west sprite; other west views stay reserve; Rotate button hidden when unsupported. No flipping/rotating of perspective art |
| Modes | Living Mode: walk, colliders, Decorate/Exit buttons. Decorating Mode = menu: blocks movement and pauses game time (like bag/market), hides hotbar/Bag/joystick/Interact/keyboard hint, bag and market cannot open on top, Exit refused |
| Camera | Adaptive orthographic: fit the room into the usable screen rect (safe area minus HUD panels, per mode) with `size = max(h/(2·usableH), w/(2·aspect·usableW))`; capped by a readability floor of 30 CSS px per cell (`Screen.dpi`-based); if the cap is hit the camera follows the player/ghost, clamped so every edge stays reachable. World, grid, sprites and colliders are never scaled |
| Prices (candidate, configurable on item assets) | Stool 25, Table 50, Tropical Rug 60, Indoor Plant 75, Bookshelf 100, Tropical Bed 150, Wooden Wardrobe 150 — not a baseline until founder acceptance. Furniture Sell Price 0 (no resale). M3.5 baseline unchanged (seed 10 / fruit 18 / fish 12, start 100 coins + 3 seeds + tools) |
| Market | Buy list = seed then furniture; category headers ("Farming", "Furniture") and a scrolling list; Sell unchanged |
| Persistence | Session only; browser reload resets house, bag, coins, clock and farm (documented). `HouseLayoutData` (versioned) prepared for M3.7, not stored |
| Bed calibration (founder 2026-11-27) | `bed_north` drawn with a uniform visual scale 1.3 (`HousingVisualSet.visualScale`, X = Y around the pivot); PNG, PPU 64, pivot, footprint 1x2 and collider unchanged. Measured from matching features (pillow, motif) against `bed_west` |
| Small-screen UI (founder 2026-11-27) | Interior HUD canvas never below 0.62 CSS px per reference px (`CanvasMinScale`); larger fonts; Living Decorate/Exit side by side under the Bag |
| Housing baseline (founder acceptance 18/18) | **Approved:** Tropical Cozy Cottage design, responsive housing (adaptive camera + safe-area HUD + `CanvasMinScale`), placement rules, bed-only rotation, Decorating pauses time. **Furniture prices baseline:** Stool 25, Table 50, Tropical Rug 60, Indoor Plant 75, Bookshelf 100, Tropical Bed 150, Wooden Wardrobe 150; no resale. Changes need founder approval and a playtest |

## M3.5 market & economy decisions — 26 November 2026 (founder approved; accepted 16/16, milestone closed)
| Topic | Working choice |
| --- | --- |
| Economy core | `MarketService` trades on the existing `Wallet` + `Inventory` (no parallel currency/bag). Atomic: full validation (listed item, quantity 1-99, coins, free space incl. partial stacks, owned count, coin cap 9,999,999, 64-bit totals) then change with rollback; re-entrant trades refused |
| Prices | Unit prices come from item assets (`BuyPrice`/`SellPrice`, single source): seed_tropical buy 10, crop_tropical_fruit sell 18, fish_reef sell 12. `MarketConfig_Rio` lists only which items are bought/sold. Unlimited stock, no fees, no opening hours, no buy-back of seeds/tools |
| Starting state | 100 coins + 3 seeds + hoe/can/rod per new session (unchanged `StarterProfile`); no save yet, reload resets the session |
| Market UX | Interact near Rio opens "Rio's Market" directly (greeting in header). Menu modal: blocks movement/world interaction and pauses game time like the bag; hides hotbar; backdrop blocks joystick. One confirm per frame + 0.25 s cooldown |
| Rio | Static NPC in front of the market stall (10.05, 1.55), foot collider 0.6 x 0.3, same pivot/PPU/sorting as the player, faces the player on interact. Maya/Kai assets kept local, not placed |
| Public/local | Same prefabs (`Npc_Rio`, `MarketPanel`) and config in both scenes; original NPC sprites, portrait and market icons bound only in the local scene |
| Economy baseline | **Approved after founder acceptance 16/16:** seed_tropical buy 10, crop_tropical_fruit sell 18, fish_reef sell 12 (item assets); start 100 coins + 3 seeds + tools; max 99 per trade; 0.25 s confirm cooldown; unlimited stock, no fees/hours. Changes need founder approval and a playtest |
| Kept as approved | Rio in front of the stall; Interact opens the market directly; greeting "Welcome, traveler!" in the header; market pauses game time like the bag |

## M3.4 fishing & environment decisions — 26 November 2026 (founder approved; accepted 15/15, milestone closed)
| Topic | Working choice |
| --- | --- |
| Terrain visuals | **Approved.** Dual-grid (pack contract): visual tilemap offset half a cell, tile per vertex with corner mask NW 1 / NE 2 / SE 4 / SW 8; logical tilemaps and colliders unchanged. Replaces the Art Bible N/E/S/W edge mask for these tiles |
| Sand | Sand = path texture (C15); beach and pond rim are path cells so grass never touches water (no grass/water art). Shore masks 5/10 avoided in level design. Shoreline assembly from the pack approved |
| Map | **Approved.** World extended south to y -15; house, farm, plaza and spawn unchanged (WorldBounds 32 x 26 at (0,-2)); beach rows y -9/-8; sea y -10..-15; 2 x 3 walkable dock at x -1..0, y -10..-12 (water collider removed under the dock) |
| Fishing | Existing `tool_fishing_rod` (never consumed) and `fish_reef` (1 per catch); no bait/cost/rarity/RNG reward/coins. Idle → Casting 0.3 s → Wait 1.2-2.0 s → Timing (zone 28 %, marker 0.75 cycles/s) → result; 8 s limit; one press decides; one award per attempt ID. **Approved:** keep zone 28 %, marker speed and bite delay as start values; all adjustable in the Inspector (`Data/Fishing/FishingConfig.asset`). Cozy rule: failure never costs coins, items or the rod |
| Fishing time | **Founder decision (supersedes the first draft):** game time and crop growth KEEP RUNNING while fishing, including the mini game. Movement lock and game-time pause are separate: `GameplayInputGate.Block(source, pausesGameTime)`; fishing blocks with `false`, bag/dialogue keep the default (pause time). Game time still stops on focus loss/hidden tab, `timeScale 0` and dev pause. The mini game keeps its own clock (max step 0.1 s, stops on focus loss) |
| Public/local | Same geometry, colliders, fishing and decoration prefabs in both scenes; original art only in local scene/assets |
| Fishing baseline | **Baseline after founder acceptance 15/15 ("difficulty feels comfortable"):** cast 0.3 s, bite delay 1.2-2.0 s, max attempt 8 s, marker 0.75 cycles/s, zone centre 0.62, zone width 0.28 (28 %), max step 0.1 s, result display 1.4 s, catch 1 `fish_reef`, rod never consumed. Stored in `Data/Fishing/FishingConfig.asset` (Inspector); changes after this need founder approval and a playtest (backlog T-50) |
| Kept as approved | World extended to y -15; dual-grid terrain/shoreline; game time and crop growth keep running while fishing |

## M3.3 farming decisions — 26 November 2026 (founder approved, milestone closed)
| Topic | Working choice |
| --- | --- |
| States | GDD stages Empty/Planted/Watered/Ready unchanged; hoe sets a separate `Tilled` flag |
| Growth time | 120 s of `IGameClock.ActivePlaySeconds` from watering (pauses with the clock; ignores dev speed and time jumps); Ready derived, no per-frame timers |
| After harvest | Plot stays tilled (`keepTilledAfterHarvest = true`); alternative (re-till) configurable |
| Actions | Selected hotbar item decides the action; any item may harvest; tools never consumed; 1 seed consumed only after validation; full bag keeps crop Ready |
| Crop | `tropical_fruit` uses existing `seed_tropical` → `crop_tropical_fruit`; pineapple is visual only; no new IDs or prices |
| Local art | Item icons by stable ID via runtime `ItemIcons` + local `ItemIconOverrides`; UI sprites via `LocalArtBindings` in the local scene only; tracked assets reference no local art; public scene uses generated placeholders |
| Layout | 6 plots (3 × 2) on the south edge of the main path, west of the starter house (centres x -12/-11/-10, y -1.5/-2.5), clear of tree canopies; soil `GroundDetail`, crops `World` with Sort Point Pivot (matches Sorting Group roots), badges `Overhead` on a cream disc |
| Crop growth visuals (founder) | Ready = 100 % sprite size; per-stage Inspector scale multiplies the sprite size: seed ≈ 12.5 %, sprout ≈ 30 %, growing ≈ 67 %, ready 100 % of the ready plant (measured visible pixels) |
| Crop visual sizes are a kept decision (founder, final) | Keep seed 0.68 / sprout 0.81 / growing 0.78 / ready 1.0 (`FarmVisualSet_Pack01`); new crops follow the same rule: measure visible pixels, ready 100 %, seed 10-15 %, sprout 25-35 %, growing 60-75 % |
| Hotbar at 0 (founder) | Slot keeps its item reference when the count reaches 0 (dimmed, shows 0, not usable) and reactivates automatically on refill unless the player replaced/cleared it; saves keep such references |

## M3.2-D deployment decisions — 26 November 2026 (founder approved)
| Topic | Working choice |
| --- | --- |
| Hosting | Existing Cloudflare Pages project `lifetopia-play` (Free, Direct Upload via Wrangler); no Git integration, no auto-deploy |
| Branches | Default deploy target `preview`; production `main` only with `-Production -SkipBuild` + typed confirmation, after founder approval |
| Artwork | Founder approved publishing original Lifetopia World artwork inside Web builds on Cloudflare Pages (preview + production). Original PNGs, masters and backups never go to GitHub. Scripts still require `-ArtworkApproved` for non-placeholder builds as a deliberate per-deploy acknowledgement |
| Build variants | `Local` (original art) for founder playtests and production; `Public` (placeholder) only to verify the public repository build — never replaces production (`-AllowPlaceholderProduction` guard) |
| Current production | Keep the current production until a specific replacement is approved. **As of 2026-12-03: `853aa120` (M3.7, build `M3-07-20261203-2232`), rollback `a063dbd4` (M3.6 + favicon)** |
| Headers | `_headers` generated per deploy from the real compression; `no-cache, no-transform` everywhere until file names are hashed |
| Version info | `version.json` written by `Build-Web.ps1`, shown by the Web template; `productName` (project identity) unchanged |
| Rollback | Cloudflare dashboard "Rollback to this deployment" or redeploy an older verified build folder; never automatic |

## M3.2 implementation decisions — 26 November 2026 (founder approved)
| Topic | Working choice |
| --- | --- |
| Clock rules | Day 1 08:00; 60 real s per game hour (GDD); periods Morning 05–08, Daytime 08–17, Sunset 17–19, Night 19–05; speed configurable in `GameClockConfig` |
| What stops time | Focus/visibility loss, open modal (bag, dialogue), `Time.timeScale = 0`, explicit `PauseClock` sources; no offline progression; max 0.5 s real time per frame |
| Time source for gameplay | `IGameClock` (`TotalMinutes`, `DayChanged`, ...) only — never real-world time for crops or rewards |
| Day/night visuals | One multiply-blended camera quad (custom `Lifetopia/DayNightMultiply` shader) on the World layer; palette authored in sRGB and converted for Linear colour space; night channels ≥ 0.55 |
| Time format | 24-hour "HH:mm" everywhere in UI |
| Save format | `GameClockData` (day, minute of day, active play seconds, version); restore rejects invalid data |

## M3.8-C Audio System decisions — 6–7 December 2026 (accepted by founder 2026-12-07: asset acceptance 5/5, in-game 22/22)
| Topic | Working choice |
| --- | --- |
| Audio identity | "Peaceful Tropical / Tropical Island Comfort"; Audio Asset Pack 01 v0.3 "Sunset Lullaby Edition" approved 5/5; **Sunset Lullaby = official main theme** (`bgm_night_v01`) |
| Music mapping / priority | Home (A Quiet Home) > Night (Sunset Lullaby) > Beach day (Ocean Lullaby) > Village day (Sunlit Village); 2 s equal-power crossfade; same track never restarts (menus, market, dialogs) |
| Ambience | Village day, beach waves, night insects, home interior; night on the beach keeps the waves as a second layer; 1.5 s crossfade |
| Zones | `AudioZoneMap` world rectangles (beach strip + shore, dock = wood) + path tilemap (dirt); beach music only after 0.75 s inside, leaves after 1.5 s beyond a 1.25-unit margin (no flicker at the border) |
| Defaults | Music 65 %, Ambience 45 %, Sound Effects 80 %, Mute off (founder values override the pack's 0.8/0.7/0.9); Reset to Default restores them |
| Preferences | Own key `lifetopia.settings.audio` (JSON, version 1, validated, corrupt → defaults + rewrite), saved 0.5 s after the last change; not part of the save schema; New Game keeps it; Mute does not move sliders |
| Mixer | `LifetopiaMixer` Master/Music/Ambience/SFX with exposed volume parameters only (no effects/snapshots: not supported on Web); AudioSource-volume fallback when the mixer is missing |
| Start / unlock | Nothing plays before the first input (Input System `onAnyButtonPress`, includes touch); music/ambience fade in over 1 s; no click-to-start screen |
| Focus | Page hidden / blur → pending prefs flushed, effects + reel loop stopped, `AudioListener.pause`; focus back → unpause, reel loop resumes only if still in the timing window; nothing queued while hidden |
| SFX | Fixed pool of 8 sources + 1 loop source (no per-sound allocation), per-cue cooldown (≥ 0.05 s), small pitch jitter; footsteps on walk contact frames with a non-repeating pitch variation; farming sounds on the pose contact frame; one sound per event (no extra coin on trades; reward chime 1.1 s after the quest fanfare); a 0.6 s startup grace ignores restore events. Sounds never change a transaction |
| Import | Music stereo, others forced mono; loops Compressed In Memory (audible in iOS silent mode as far as the browser allows), SFX/UI Decompress On Load; Unity **Normalize off** (keeps the pack's LUFS calibration) |
| Web size (measured) | Web AAC size depends only on duration × quality step (~96/128/160 kbit/s); sample rate and mono/stereo make no difference. Loops use the lowest step (quality 0.1, ~96 kbit/s): audio 6.48 MiB, Local build 16.35 MiB. The 4.3 MiB / 14.5 MiB targets cannot be met without shorter loops or lazy loading. **Founder decision 2026-12-07: 16.35 MiB accepted; temporary Local build limit 19 MiB** |
| Loop seams (measured) | Decoded AAC starts with ~10 ms of encoder priming and Unity loops the whole buffer → a ~10–20 ms dip at each loop point. A scheduled-splice workaround was tested and rejected (Unity Web ignores `time` for `PlayScheduled` and its `dspTime` maps to the browser clock with a 0.15–0.46 s error, which cut the first pass). Kept Unity's loop. **Founder decision 2026-12-07: ~10 ms dip accepted, tracked as backlog (T-83)** |
| Licensing | SFX/ambience procedural (no external samples). BGM originally rendered with TimGM6mb (rights not confirmable) → **replaced 2026-12-07 by GeneralUser GS 2.0.3 renders** (see below). Evidence per file: `Tools/AudioLicenseRegister.json`, `AUDIO-LICENSES.md` |
| Public repository | Original WAV, cue set (`Data/LocalAudio`) and Batch P PNGs are local only (`.git/info/exclude`); the public scene has the audio system without a cue set (silent, no errors); the mixer asset is public |
| Founder acceptance (2026-12-07) | All BGM, ambience, SFX, footsteps and Settings accepted; Sunset Lullaby stays the official main theme; no unnecessary audio or gameplay changes |
| BGM license follow-up (2026-12-07) | TimGM6mb render rights **cannot be confirmed** (GPL-2 without an output exception; FSF reads GPL as applying to copied audio in output; sample provenance only stated generally). Preferred alternative: **GeneralUser GS 2.0.3** (License v2.0 explicitly allows commercial music creation and profit from recordings; author notes sample origin cannot be 100 % confirmed). Re-render keeps melody, tempo, harmony, structure, instruments, duration and character; the active BGM is replaced only after founder acceptance of the new render |
| Deployment with BGM | A build may contain only audio whose licence status is CLEARED in `Tools/AudioLicenseRegister.json`, and needs `-AudioApproved <fingerprint>` in addition to `-ArtworkApproved` (artwork only). Enforced by `Deploy-Web.ps1` for Preview and production. The 4 TimGM6mb renders stay in the register as NOT_CLEARED (retired) so they are refused if they ever return |
| GeneralUser GS Audio Acceptance (2026-12-07) | Founder approved all 4 GeneralUser GS renders (version B): Sunlit Village, Ocean Lullaby, A Quiet Home, Sunset Lullaby — **4/4, no notes**. They replace the TimGM6mb BGM (same file names, cue mapping, volumes, crossfade, import settings; Normalize off; stereo). **Sunset Lullaby stays the official main theme.** TimGM6mb files backed up outside the repo |
| Audio licence status (2026-12-07) | Status CLEARED requires documented usage rights, not founder taste. BGM: GeneralUser GS License v2.0 (own music creation, private or commercial; profit from recordings allowed; author cannot be 100 % sure of every sample's origin, none from commercial sources). SFX/UI/ambience: original procedural synthesis, no external samples (pack provenance). Credit: "Instruments: GeneralUser GS by S. Christian Collins" (`AUDIO-LICENSES.md`, `version.json` `audio.credits`; no credits screen yet). The soundfont never goes to GitHub or a Web build |
| Final Founder Acceptance v0.3.8 (2026-12-07) | Founder-reported on Preview `5bffdbaa` (build `M3-08-C-20261207-1519-v`, source `cb5d046`): **38/38** (desktop core gameplay 12/12, desktop visual & audio 10/10, real Android Chrome 14/14, final 2/2), no notes. Device model and numeric load time not recorded; iOS Safari, phone silent mode and Firefox not tested |
| Production release M3.8 (2026-12-07) | **GO** (founder): release the exact Preview build to production; previous production `853aa120` (M3.7) becomes the first rollback target, `a063dbd4` (M3.6) stays the alternative; non-critical backlog stays open |
| Production release v0.3.8 (2026-12-07) | Done: production `655e0af6-78dd-4cc7-bcdc-7aba6ec97335` = build `M3-08-C-20261207-1519-v` (source `cb5d046`), identical to the accepted Preview. Founder confirmed the production prompt directly. Rollback: `853aa120` (M3.7), then `a063dbd4`. M3.8 closed; next milestone M4 Playable Vertical Slice (not started) |
