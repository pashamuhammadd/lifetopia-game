# Lifetopia World — Development Handover

Terakhir diperbarui: **7 Desember 2026** — **Lifetopia World v0.3.8 RILIS di production** (deployment `655e0af6-78dd-4cc7-bcdc-7aba6ec97335`, build `M3-08-C-20261207-1519-v`, source `cb5d046`). M3.8 ditutup resmi. M0–M3.8 selesai. Berikutnya: M4 Playable Vertical Slice (belum dimulai). Penjelasan untuk founder dalam bahasa Indonesia; UI game bahasa Inggris.

---

## 1. Status terbaru
| Item | Nilai |
|---|---|
| Milestone terakhir | **M3.7 Quest & Local Save — DITUTUP 03-12-2026** (founder acceptance 20/20 di production, termasuk HP nyata) |
| Milestone terakhir (update) | **M3.8-D Optimization & QA Foundation — DITUTUP 04-12-2026** (founder acceptance 16/16 di Preview termasuk HP). Kode `4a61d53`, docs `abcf23b`, build terverifikasi `M3-08-D-20261204-0912-v` (`dirty:false`) |
| Milestone terakhir (update) | **M3.8-A Visual & UI Polish — DITERIMA founder 05-12-2026** (kalibrasi 15/15 pada 04-12-2026, final 20/20 pada 05-12-2026 di Preview `7486510f`, termasuk HP). Kode + docs `d128735`, build terverifikasi `M3-08-A-20261205-0415-v` (`dirty:false`) di Preview `97dd0e53`. Laporan `Progress/M3-08-A-visual-ui-polish.md` |
| Milestone terakhir (update) | **M3.8-B Character & Gameplay Animation — DITERIMA founder 42/42 (06-12-2026)**: acceptance awal 28/28 di Preview `a645ae89`, revisi final 14/14 di Preview `531f36c5`, keduanya founder-reported. Pack 02 + Pack 03 disetujui (lokal saja); PPU 60 khusus Side Fishing Pack 03. Laporan `Progress/M3-08-B-character-gameplay-animation.md` |
| Milestone terakhir (update) | **M3.8-C Audio System — DITERIMA founder 07-12-2026**: Audio Asset Acceptance v03 **5/5** dan In-game Founder Acceptance **22/22** (founder-reported, tanpa catatan). Sunset Lullaby = Main Theme resmi. Ukuran Local 16,35 MiB diterima; **batas sementara Local Build 19 MiB**. Jeda loop AAC ±10 ms diterima (T-83). Build acceptance `M3-8-C-20261207-0147` (Local, dirty) / `M3-8-C-20261207-0139` (Public, 7,02 MiB). **Belum commit/push**; verified build `dirty:false` dibuat setelah commit disetujui. Laporan `Progress/M3-08-C-audio-system.md` |
| Milestone terakhir (update) | **M3.8 Final QA & Production Release — DITUTUP 07-12-2026.** Final Founder Acceptance 38/38 (founder-reported) di Preview `5bffdbaa`, lalu rilis production `655e0af6-78dd-4cc7-bcdc-7aba6ec97335` (v0.3.8). Smoke production 0 error, migrasi save M3.7 → v0.3.8 di origin production lulus. Laporan: `Progress/M3-08-production-release.md` |
| Sedang berjalan | **Tidak ada.** M3.8 selesai dan dirilis 07-12-2026. Milestone berikutnya **M4 Playable Vertical Slice** menunggu ruang lingkup dan persetujuan founder. |
| Production | **v0.3.8 (M3.8) sejak 07-12-2026.** https://play.lifetopiaworld.io = deployment **`655e0af6-78dd-4cc7-bcdc-7aba6ec97335`**, build **`M3-08-C-20261207-1519-v`** (Local, art asli + audio CLEARED, source `cb5d046`, dirty false, `Build/` 16,18 MiB, audio fingerprint `eae4614a29703c48ab94f47d13b0a91841e559b6ccf8e8fe71ecda2cccbb5f24`). Identik dengan Preview `5bffdbaa` yang diterima founder 38/38. Sebelumnya `853aa120` (M3.7) |
| Rollback target | **`853aa120-590b-4905-bfd8-5e4ddd800ef3`** (M3.7, build `M3-07-20261203-2232`, commit `6ba57a5`; save v0.3.8 → M3.7 terverifikasi lewat SAVE-4). Alternatif **`a063dbd4-223a-4ac5-a883-15e8aaeb4076`** (M3.6 + favicon, build `M3-06-20261202-1332`). Instruksi: `Progress/M3-08-production-release.md` §14 |
| Preview terakhir | **`5bffdbaa-d32b-41e0-9fbc-3fff817219d3`** (07-12-2026) verified build `M3-08-C-20261207-1519-v` dari `cb5d046` (audio GeneralUser GS, fingerprint `eae4614a…5f24`): https://5bffdbaa.lifetopia-play.pages.dev — smoke 0 error, production tetap `853aa120`. Menunggu Final Founder Acceptance (desktop + HP nyata). Sebelumnya `0508ace8` (M3.8-B) |
| Kode | `main` di GitHub; **M3.8-C: `cb5d046` (pushed 07-12-2026)**. M3.8-B: commit fitur + docs `81bee7d` (pushed 06-12-2026), lalu commit dokumentasi penutupan + readiness M3.8-C (lihat `git log`). M3.8-A: `d128735` |
| Automated tests | **M3.8 Final QA (07-12-2026, Unity batch dari `cb5d046`): EditMode 315/315, PlayMode 30/30 ×3, Deploy Guard 17/17; E2E browser pada `M3-08-C-20261207-1519-v` semua lulus (farming 4 arah, fishing sukses/gagal/batal/focus, market beli/jual, rumah masuk/keluar/taruh/putar/simpan, NPC, quest 8/8 + reward, BGM malam, Settings, New Game, SAVE-4 dua arah, responsif 6 ukuran, sentuh emulasi, Public, Edge 158; Firefox tidak diuji) — `Progress/M3-08-final-qa.md`.** Sebelumnya M3.8-C (07-12-2026, Unity Editor/MCP, belum commit): EditMode 315/315, PlayMode audio 13/13 (PlayMode lengkap 30/30 sebelum dua perubahan UI terakhir di `AudioSettingsView`)**; E2E browser build `M3-8-C-20261207-0147`: unlock, Settings (persist/mute/reset/New Game), farming, NPC, tas, pantai/dermaga, fishing (cancel/fail/focus/catch), market beli, masuk rumah, mobile emulasi, Public diam 0 error. **M3.8-B terverifikasi (06-12-2026, Unity batchmode dari `81bee7d`): EditMode 279/279, PlayMode 17/17**; E2E browser pada build `M3-08-B-20261206-2211-v`: farming 4 sisi PASS, fishing cancel/fail/catch PASS, aksi + dialog Maya PASS, mobile emulasi sentuh PASS, save M3.7/M3.8-D/M3.8-A/M3.8-B-rev → terverifikasi 4/4 PASS, New Game PASS, double-transaction (5× E cepat → 1 till, 1 benih) PASS di Preview live, responsif 5 ukuran 0 error, Public smoke 0 error; desktop 60 FPS / muat ±1,1 s lokal. Sebelumnya M3.8-B revisi (06-12-2026, Unity Editor/MCP, belum commit): **EditMode 279/279**, **PlayMode 17/17**; E2E build `M3-08-B-20261206-rev`: farming 4 sisi PASS, fishing cancel/fail/catch (+1 ikan sekali) PASS, mobile emulasi sentuh PASS, save M3.7/M3.8-D/M3.8-A/M3.8-B → revisi 4/4 PASS, New Game PASS, Public smoke 0 error. Sebelumnya M3.8-B (05-12-2026, Unity Editor/MCP, belum commit): **EditMode 276/276**, **PlayMode 15/15**; E2E: aksi + dialog (input nyata) PASS, save M3.7/M3.8-D/M3.8-A → M3.8-B PASS, New Game PASS, responsif 5 ukuran 0 error. Sebelumnya M3.8-A (05-12-2026, Unity batchmode dari `d128735`): **EditMode 263/263**, **PlayMode 12/12**; E2E browser pada build terverifikasi: New Game PASS, save M3.7 → M3.8-A PASS, save M3.8-D → M3.8-A PASS, responsif 7 ukuran 0 error |
| Public Web Build | **`M3-08-C-public-20261207-1521-v`** (dari `cb5d046`, dirty false, 7,02 MiB, tanpa audio, smoke 0 error). Sebelumnya `M3-08-B-public-20261206-2209-v` (placeholder, dari `81bee7d`, dirty false): `Build/` 6,82 MiB, verifikasi + smoke test (jalan, bag), 0 error, tanpa art lokal. Sebelumnya `M3-08-A-public-20261205-0418-v` (6,96 MiB) |
| Unity | 6000.3.29f1, 2D Built-In, Web build profile; Unity Pipeline 1.0.1. Unity CLI **1.3.0** (ter-update otomatis oleh Windows 03-12-2026; founder memutuskan dipertahankan 04-12-2026) |

## 2. Milestone selesai
| Gate | Isi | Laporan |
|---|---|---|
| M0 | Fondasi repo, docs, Web smoke | `Progress/M0-foundation.md` |
| M1 | FirstPlayable greybox: gerak, kamera, batas, keyboard + sentuh, interaksi | `Progress/M1-first-playable.md` |
| M2 | Kalibrasi art (avatar, tile, rumah, HUD), ditutup sebagai kalibrasi | `Progress/M2-*.md` |
| M3.1 | Item, inventory 12 slot, hotbar 5, wallet | `Progress/M3-01-inventory-hotbar.md` |
| M3.2 | Jam game, siang/malam, HUD waktu | `Progress/M3-02-game-time.md` |
| M3.2-D | Build/verify/deploy Cloudflare Pages | `Progress/M3-02-D-cloudflare-deployment.md`, `WEB-DEPLOYMENT.md` |
| M3.3 | Farming 6 plot | `Progress/M3-03-farming.md` |
| M3.4 | Fishing, dual-grid terrain, pantai + dermaga | `Progress/M3-04-fishing.md` |
| M3.5 | Rio + Rio's Market, ekonomi atomik | `Progress/M3-05-market.md` |
| M3.6 | Housing: interior, Decorating, furnitur di market, responsive housing | `Progress/M3-06-housing.md` |
| M3.7 | Local save di browser (main + backup, validasi, auto-save, New Game), quest tutorial Island Starter (8 langkah, 50 coin sekali), quest tracker + Menu | `Progress/M3-07-quest-save.md` |
| M3.8-D | Optimasi build Web, version.json schema 2, PlayMode + E2E browser | `Progress/M3-08-D-optimization.md` |
| M3.8-A | TextMeshPro (Fredoka/Nunito Sans), UI Asset Pack 02 (lokal) + fallback publik, HUD 0,8x, kamera 6,05, Game Menu + Controls | `Progress/M3-08-A-visual-ui-polish.md` |
| M3.8-B (acceptance) | Pose aksi farming 4 arah + fishing (Animation Pack 02, lokal), rod tip → tali, VFX ringan, Maya + Kai (`TalkingNpc`, portrait dialog), idle breathing NPC | `Progress/M3-08-B-character-gameplay-animation.md` |
| M3.8-C | Sistem audio (BGM GeneralUser GS, ambience, SFX, footsteps, Settings), pengaman lisensi audio saat deploy | `Progress/M3-08-C-audio-system.md` |
| M3.8 Final QA & Release | Final QA otomatis, Final Founder Acceptance 38/38, rilis production v0.3.8 `655e0af6` (07-12-2026) | `Progress/M3-08-final-qa.md`, `Progress/M3-08-production-release.md` |

## 3. Arsitektur & sistem gameplay
- **Scene:** `GameplayPrototype` (lokal, art asli, scene utama build Local) dan `FirstPlayable` (publik, greybox). `HomeInterior` (tracked, tanpa art) dimuat **additive** di offset (200, 0) saat masuk rumah. Scene desa tetap hidup, jadi hanya ada satu instance tiap service.
- **Host di scene desa (GameSystems/Housing):** `GameplayInputGate` (lock gerak + pause jam per sumber), `PlayerProfileHost` (inventory/hotbar/wallet), `GameClockHost` (jam; `ActivePlaySeconds`), `FarmFieldHost`, `FishingController`, `MarketPanelUI`, `HousingSessionHost` (layout rumah per sesi), `HomeTransitionController`.
- **Pola:** data authored = ScriptableObject (item, crop, market, furniture), state runtime = C# murni (`Inventory`, `Wallet`, `FarmField`, `HouseLayout`…), logika murni dites EditMode, MonoBehaviour tipis. Art lokal tidak dirujuk file publik: `LocalArtBindings`, `ItemIconOverrides`, visual set (`Farm/Fishing/Npc/HousingVisualSet`) hanya di scene lokal.
- **Housing (M3.6):** `HouseLayout` (grid 8×8, layer objek/rug, sel pintu+spawn tercadang, flood fill ke pintu), `HouseDecorService` (place/move/store atomik pada inventory yang sama), `DecorateSession`, `HouseInteriorController`, `HouseRoomView`, `FurnitureView`, `DecoratingController`, `HousingHud` + `CanvasMinScale`, `InteriorCameraFramer` (+ `InteriorCameraMath`). `HouseLayoutData` v1 siap untuk save.
- **Waktu:** bag, dialog, market, Decorating = menu (jam pause). Fishing dan transisi rumah = gerak dikunci, jam tetap jalan. Jam pause saat fokus/tab hilang.

## 4. Keputusan desain penting (detail: `DECISIONS.md`)
- Ekonomi baseline: bibit beli 10, buah jual 18, ikan jual 12; modal 100 coin + 3 bibit + cangkul/penyiram/joran; maks 99 per transaksi.
- Furnitur baseline: Stool 25, Table 50, Tropical Rug 60, Indoor Plant 75, Bookshelf 100, Tropical Bed 150, Wooden Wardrobe 150; tidak dijual kembali.
- Fishing baseline (zona 28 %, marker 0,75 siklus/s, bite 1,2–2,0 s, batas 8 s); jam tetap jalan saat fishing.
- Farming: tumbuh 120 s `ActivePlaySeconds`; ukuran visual tahap 0,68/0,81/0,78/1,0; slot hotbar bernilai 0 tetap tersimpan.
- Housing: Tropical Cozy Cottage 8×8, masuk via Interact di pintu, keluar lewat bukaan pintu/tombol Exit, furnitur awal bed/table/stool sekali per sesi, rotasi hanya bed (sprite west asli), bed_north skala visual seragam 1,3, Decorating pause jam, kamera adaptif 30 CSS px per sel, HUD interior min 0,62 CSS px per reference px.
- Art: boleh dipublikasikan di Web build Cloudflare; PNG/master/backup tidak pernah ke GitHub.
- Save (M3.7): lokal per browser/perangkat (PlayerPrefs → IndexedDB) di balik `ISaveStore`; tidak ada Supabase. Cloud save ikut Lifetopia Account di M5, dan save lokal tidak pernah dipromosikan ke ekonomi online. Posisi pemain tidak disimpan; tidak ada progres saat game ditutup.
- Quest tutorial: hadiah 50 coin sekali; flag klaim disimpan bersama coin.

## 5. Repository publik & artwork lokal
- Repo GitHub publik (bukan berarti open source; lisensi belum diputuskan, G-3).
- File lokal (tidak pernah di-commit) diatur lewat `.git/info/exclude`: `Assets/_Lifetopia/Art/**` (A0, GameplayPack01, NpcPack01, HousingPack01, dll.), `Assets/_Lifetopia/Data/LocalArt/**`, `Data/Characters/`, `Prefabs/A0/`, `Tilemaps/A0/`, `Scenes/GameplayPrototype.unity`, `Scenes/ArtCalibration.unity`, `Documentation/reference/`, `Documentation/Progress/*-screenshots*/`, `.playwright-mcp/`. `Builds/` di-ignore lewat `.gitignore`.
- **`Assets/_Lifetopia/Settings/BuildProfiles/Web.asset`:** versi lokal (ada GameplayPrototype + `preloadedAssets` yang berubah-ubah, T-2) **tidak pernah di-stage**. Versi publik di Git = FirstPlayable, FoundationSmoke, HomeInterior. Bila perlu memperbarui versi publik: buat blob dari `git show HEAD:<path>` + perubahan, `git hash-object -w`, lalu `git update-index --cacheinfo` (cara yang dipakai di M3.6).
- Sebelum setiap commit: stage eksplisit (tanpa `git add -A`), scan GUID (file publik tidak boleh merujuk GUID asset lokal; terakhir 466 file → 0), `.\Tools\Verify-WebBuild.ps1 -ScanRepo` (terakhir 505 file → bersih).

### Lokasi aset lokal (relatif terhadap folder induk repo)
| Isi | Lokasi |
|---|---|
| Paket aset asli dari founder | folder saudara repo: `lifetopia-m2-a0-static`, `lifetopia-m2-a0-02-animation`, `lifetopia-gameplay-assets-01-ab`, `lifetopia-gameplay-assets-01-cde`, `lifetopia-npc-assets-01`, `lifetopia-housing-assets-01`, `lifetopia-artwork` |
| Backup | `lifetopia-m2-local-art-backup`, `lifetopia-m3-3-scene-backup-20261126-1600`, `lifetopia-m3-4-backup-20261126-1823`, **`lifetopia-m3-8-d-backup-20261204`** (535 file lokal + `Web.asset` lokal + ProjectSettings + SHA256SUMS, 04-12-2026), `lifetopia-m3-6-local-backup-20261127` (semua file lokal yang di-exclude + `Web.asset` lokal, 830 file, hash HousingPack01 identik) |
| Build Web | `Builds/Web/<BuildName>/` di dalam repo (di-ignore) |

## 6. Prosedur
Semua dari root repo, Windows PowerShell. Detail: `WEB-DEPLOYMENT.md`.
- **RAM 8 GB:** Unity Editor **ditutup** sebelum batch build; satu Unity pada satu waktu. Jalankan build sebagai proses Windows terpisah agar tidak dihentikan pembersih background Claude Code:
  `Start-Process powershell -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-Command',"cd <repo>; .\Tools\Build-Web.ps1 -Variant Local *> <log>" -WindowStyle Hidden` lalu pantau log. Skrip tetap menolak bila RAM bebas < 1,5 GB. Local ±9 menit, Public ±12 menit.
- **Build:** `.\Tools\Build-Web.ps1 -Variant Local` (art asli) / `-Variant Public` (placeholder, termasuk `PublicExtraScenes`). Verifikasi: `.\Tools\Verify-WebBuild.ps1 -BuildPath Builds/Web/<Name>`.
- **Preview** (perlu persetujuan founder per deploy): `.\Tools\Deploy-Web.ps1 -SkipBuild -BuildPath Builds/Web/<Name> -ArtworkApproved` → cek production ID tidak berubah.
- **Production** (perlu persetujuan founder, build yang sama dengan preview yang diuji): bandingkan MD5 file build vs preview (`curl -H "Accept-Encoding: br"`), lalu `.\Tools\Deploy-Web.ps1 -Production -SkipBuild -BuildPath Builds/Web/<Name> -ArtworkApproved -ConfirmProduction lifetopia-play`, lalu `Verify-WebBuild -Url https://play.lifetopiaworld.io` + `version.json`.
- **Rollback** (hanya dengan persetujuan): dashboard Cloudflare → deployment `94abb7f9` → "Rollback to this deployment", atau deploy ulang folder build M3.5 (`WEB-DEPLOYMENT.md` §8).
- **Uji lokal build:** `python -I Tools/Web/serve_build.py Builds/Web/<Name> 8765` (127.0.0.1, `Content-Encoding: br`); jangan `file://`. E2E di `Tools/E2E/` dijalankan lewat Playwright MCP (`browser_run_code_unsafe` dengan `filename`), selalu di origin uji / preview, tidak pernah di save pemain.
- **PlayMode tests:** Editor terbuka, `unity test run` mode PlayMode (±3 menit); test mem-backup dan mengembalikan key `lifetopia.save.*` di Editor.
- **Unity Editor + MCP:** buka Editor dengan `Unity.exe -projectPath <repo>`; MCP siap ±40 s. Injeksi keyboard di Play Mode perlu `editorInputBehaviorInPlayMode = AllDeviceInputAlwaysGoesToGameView` (kembalikan setelahnya) dan jendela Unity fokus; jam berhenti saat Editor tidak fokus (T-31). Uji keyboard/waktu paling andal di browser (Playwright).

## 7. Kendala & backlog (lengkap: `BACKLOG.md`)
- **G-1:** HP nyata sudah dicoba founder per milestone (M3.7: 20/20), tapi model/browser/FPS/memori/load time belum diukur; Safari iOS belum.
- **Baseline UI (M3.8-A, jangan diubah tanpa founder):** HUD desktop 0,8x, minimum mobile 0,52, kamera outdoor 6,05, reference 1600x900, touch hit area + joystick yang disetujui, TextMeshPro Fredoka SemiBold + Nunito Sans, UI Asset Pack 02 (lokal; build publik = fallback prosedural). **Jangan memperkecil HUD lagi.**
- **T-73 / T-74 / T-75 / T-76:** bagian Pack 02 yang belum dipakai, label kode masih Truncate, focus ring, glyph hanya ASCII.
- **V-3 / T-47 / T-55 / T-64:** gamepad belum diuji.
- **T-58 / T-59 / T-60:** `table_west` terlalu kecil; varian west lain dan dekor cadangan belum aktif/berharga.
- **T-62:** bed dekoratif (belum ada tidur/skip hari).
- **T-1 / T-23 / T-43:** dievaluasi di M3.8-D: atlas ditolak, kompresi tidak dipakai (diukur), optimasi kode dipakai → Local 8,12 MiB. Opsi lanjutan: build ganda DXT+ASTC (T-67).
- **T-2:** `Web.asset` `preloadedAssets` berubah tiap build (alasan versi lokal tidak di-commit).
- **T-18 / T-65:** PlayMode test assembly ada sejak M3.8-D. **T-70:** stripping High → jalankan ulang E2E save/UI tiap milestone.
- **M3.8-C audio (T-81 … T-86):** ukuran 16,35 MiB diterima (batas sementara **19 MiB**); hak BGM **clear** sejak BGM diganti render GeneralUser GS 2.0.3 (T-82 ditutup 07-12-2026; kredit "Instruments: GeneralUser GS by S. Christian Collins", soundfont tidak pernah ke GitHub/build); jeda ±10 ms di titik loop AAC diterima (T-83); HP nyata dicek founder dalam acceptance 22/22, belum diukur Claude.
- **T-45 / T-54 / T-63:** SFX (selesai di M3.8-C, diterima 07-12-2026); **T-42 / T-46 / T-53:** animasi aksi/NPC.

## 8. Rekomendasi milestone berikutnya (usulan, menunggu founder)
**Update 07-12-2026 (rilis):** v0.3.8 live di production `655e0af6-78dd-4cc7-bcdc-7aba6ec97335`. M3.8 ditutup resmi, M0–M3.8 selesai. Berikutnya **M4 Playable Vertical Slice** (belum dimulai). Usulan pembuka M4: pengukuran perangkat numerik + iOS Safari (G-1), lalu ruang lingkup loop 5–8 menit dari founder. Backlog nonkritis tetap terbuka.

**Update 07-12-2026:** M3.8-C diterima (5/5, 22/22, GeneralUser GS 4/4), BGM diganti, commit + push M3.8-C (lihat `git log`), verified build, Final QA otomatis (`Progress/M3-08-final-qa.md`). Berikutnya: persetujuan founder untuk deploy **Preview** build final, lalu Final Founder Acceptance di Preview (desktop + HP). M4 belum dimulai.

**Update 05-12-2026:** founder menetapkan M3.8 (D → A → B → C → Final QA) sebelum M4. M3.8-D dan M3.8-A sudah ditutup (commit, push, build terverifikasi, preview). Berikutnya **M3.8-B Character & Gameplay Animation** (aksi mencangkul/menyiram/memanen/casting/reeling, idle NPC, Maya dan Kai), hanya atas instruksi founder setelah Animation Asset Pack siap; kebutuhan aset di `Progress/M3-08-B-readiness.md`. Production tetap M3.7 sampai seluruh M3.8 selesai.

Semua butir gameplay M3 di roadmap (farming, fishing, inventory, market, quest tutorial, local save) sudah selesai. Gate berikutnya di `DEVELOPMENT-ROADMAP.md` adalah **M4 Vertical slice**: loop 5–8 menit di desa tropis, dengan bukti berupa tes browser end-to-end, target 5 playtester independen, dan log defect serta data perangkat nyata.
Usulan urutan (founder yang memutuskan):
1. **Pengukuran perangkat dulu (G-1):** catat model HP, browser, waktu load, FPS, dan memori di Android Chrome dan iOS Safari. Ini syarat bukti M4, dan ukuran build 10,6 MiB bisa jadi masalah di HP.
2. **Optimasi ringan bila diperlukan:** atlas + kompresi tekstur (T-1/T-23/T-43).
3. **Rasa loop:** SFX (T-45/T-54/T-63) dan animasi aksi (T-42/T-46/T-53). Untuk ini perlu paket aset/audio baru dari founder.
4. **PlayMode test assembly (T-18/T-65)** untuk tes end-to-end yang bisa diulang.
5. Tetap di luar scope: cloud save/akun (M5), multiplayer (M6), Web3 (M7), dan ekonomi baru tanpa persetujuan.

## 9. Cara melanjutkan (sesi Claude Code baru)
1. Baca `CLAUDE.md`, **file ini**, lalu `DECISIONS.md`, `DEVELOPMENT-ROADMAP.md`, `BACKLOG.md`, laporan milestone terakhir (`Progress/M3-08-C-audio-system.md`), lalu rencana `Progress/M3-08-final-qa-readiness.md`, `WEB-DEPLOYMENT.md`.
2. Jalankan `git status`, `git log --oneline -5`; bila ada perubahan, hanya `Web.asset` lokal yang boleh berubah (memang lokal).
3. Cek Unity (Editor tertutup bila tidak dipakai) dan RAM.
4. Konfirmasi production masih `M3-07-20261203-2232` (`https://play.lifetopiaworld.io/version.json`) sampai founder menyetujui pengganti.
5. **Jangan mulai milestone berikutnya** sebelum founder memberi instruksi dan (bila ada) paket aset/prompt baru. Sampaikan rencana singkat + milestone saat mulai.
6. Aturan tetap: tidak commit/push/deploy tanpa persetujuan eksplisit; tidak mengubah `lifetopia-platform`, database produksi, Web3, atau multiplayer; artwork original tidak ke GitHub.
