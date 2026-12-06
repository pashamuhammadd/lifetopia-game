# M3.8-B Character & Gameplay Animation — laporan (5–6 Desember 2026)

Status: **DITERIMA FOUNDER 42/42** (founder-reported, dalam dua tahap): acceptance awal **28/28**, lalu revisi final **14/14**, tanpa catatan tambahan. Commit, build terverifikasi, dan Preview penutup ada di bagian "Commit, build terverifikasi & preview penutup" di akhir laporan. Production tetap M3.7.

## Ringkasan
| Item | Nilai |
|---|---|
| Local build (Preview) | **`M3-08-B-20261205-0506`**, `Build/` 9,60 MiB (M3.8-A 8,63 MiB; +0,97 MiB / +11 %), total folder 9,75 MiB (M3.8-A 8,78) |
| Public build | **`M3-08-B-public-20261205-0511`**, `Build/` 6,82 MiB (M3.8-A 6,81; +13 KB kode), content public-placeholder |
| Preview | deployment **`a645ae89-094b-4db4-b07d-a71b182bb31e`** — https://a645ae89.lifetopia-play.pages.dev (alias https://preview.lifetopia-play.pages.dev) |
| Production | **tidak berubah**: `853aa120-590b-4905-bfd8-5e4ddd800ef3`, build `M3-07-20261203-2232` (dicek script, `wrangler`, dan version.json live) |
| Source | `112252e` + 30 file belum commit → version.json `dirty: true` (wajar; build terverifikasi dibuat ulang setelah commit, seperti M3.8-A) |
| Setting M3.8-D | tetap: Release, IL2CPP OptimizeSize, stripping High, code DiskSize, Brotli |
| Pack | `lifetopia-animation-assets-02` v0.1-calibration: 150 PNG (player 86, NPC 48, VFX 16), 37 clip |

## Fase 1 — Kalibrasi art
- **Backup** sebelum perubahan: folder saudara `lifetopia-m3-8-b-backup-20261205` (680 file: art/data/scene lokal, `Web.asset`, ProjectSettings) + `SHA256SUMS`.
- **Integritas**: 150/150 SHA-256 cocok manifest; 22 sumber cocok; idle player dan NPC Pack 01 di project identik dengan sumber pack (karakter tidak "berganti wajah").
- **Import** ke `Assets/_Lifetopia/Art/AnimationPack02/` (masuk `.git/info/exclude`): Single, Full Rect, PPU 64, pivot (0,5; 0,125) — VFX (0,5; 0,5), Bilinear, Clamp, tanpa mipmap, RGBA32 tanpa kompresi. Diverifikasi otomatis: 150/150 benar.
- **Pivot kaki**: bbox bawah semua NPC = 112 (tepat titik kaki); player 115 di semua frame kecuali hoe l/r/u (sampai 121) — itu mata cangkul yang turun di bawah kaki, bukan kaki bergeser. Tidak ada drift.
- **Skala gameplay** (Unity Play Mode, kamera 6,05): frame aksi sama tinggi dengan idle pemain; NPC sama skala dengan pemain; Y-sort benar (pagar di depan Kai, Maya di depan semak).
- **Rekonsiliasi spesifikasi** (readiness report → pack): total tetap 86 frame player, distribusinya beda: hoe 5f (usulan 6), plant 4, water 4 (usulan 6), harvest 4 (usulan 5), cast 4 (usulan 6), wait 3 loop 4 fps, reel 4 loop, catch 4, fail 3. Semua 10 fps kecuali wait; cell tetap 128x128 (usulan 192 untuk hoe/cast tidak dipakai pack). Cast diregangkan ke `castSeconds` 0,3 s (13,3 fps) agar timing fishing tidak berubah.
- **Penilaian**: tidak ada masalah visual *signifikan* (skala/pivot/arah/identitas aman), jadi aset diaktifkan. Keterbatasan (bukan pemblokir) di bagian "Masalah visual".

## Fase 2 — Farming
- Mencangkul/menanam/menyiram/memanen memainkan pose satu kali di arah hadap pemain (4 arah), lalu kembali ke idle/walk.
- **Transaksi tetap terjadi dulu** di `FarmFieldHost.Act` (aturan lama, tidak diubah). Setelah sukses, event baru `ActionSucceeded(action, plot)` → pose. Frame kontak (frame 2) **hanya** memunculkan VFX di petak itu. Tidak ada callback animasi yang memanggil aksi farm, memakai bibit, memberi hadiah atau menyimpan.
- Aksi gagal (mis. petak sudah dicangkul) → tidak ada pose. Berjalan langsung membatalkan pose (tidak mengunci gerakan; root, collider, kecepatan tidak berubah).

## Fase 3 — Fishing
- Pose mengikuti state `FishingSession`: Casting → cast (diregangkan ke 0,3 s), WaitingForBite → wait (loop), Timing → reel (loop), Success → catch (ditahan sampai panel hasil tutup), Failure → fail (ditahan), Cancelled/Idle → idle seketika.
- **Rod tip dari manifest** per frame → awal tali di `FishingView` (`RodTipProvider`). Hasil: satu tali, satu bobber, tali keluar tepat dari ujung joran, joran mengarah ke bobber (anchor bobber ada di kanan dermaga, cocok dengan joran yang ke kanan). Catch tidak punya rod tip (tali memang disembunyikan saat sukses, perilaku lama).
- Cast duration, bite delay, zona, kecepatan marker, batas 8 s, hadiah: **tidak diubah**. Event baru `VisualStateChanged` dikirim setelah hadiah diproses.
- Cancel, focus loss (sesi tidak berdetak), `OnDisable` (pindah scene / New Game) → semua lewat state Cancelled/Idle → pose berhenti; diuji PlayMode.

## Fase 4 — NPC
- **Maya** di (3,6; 0,4) dekat papan INFO/spawn, menghadap bawah. **Kai** di **(-1,6; -7,9)** — usulan (-2,2; -8,6) menabrak pagar tali kiri (pagar x -3,55..-1,65 pada y -8,8..-8,5), jadi digeser ke samping pintu masuk dermaga. Grid collider diperiksa: jalur dermaga (x -0,4..0,4) tetap bebas.
- Prefab baru `Prefabs/World/Npc/Npc_Villager.prefab` (publik, placeholder "NPC (TEMP)", tanpa referensi art lokal) + komponen `TalkingNpc`. Instance Maya/Kai hanya di scene lokal `GameplayPrototype` dengan `NpcVisualSet` asli.
- Interact → NPC menoleh ke pemain → dialog M3.8-A (input gate memblokir, waktu game pause) → tutup → NPC kembali menghadap bawah. Menolak bicara saat modal lain aktif (mis. hasil fishing). Tidak memicu quest/hadiah/market (Quest hanya mendengar Market). Rio tetap membuka market langsung.
- **Portrait**: `DialogueUI` diberi portrait opsional (170 px kiri). Dengan portrait, nameplate/teks bergeser 184 px; tanpa portrait (papan INFO) layout **persis** M3.8-A (diuji).
- **Dialog** dari ANIMATION-GUIDE (bahasa Inggris, kata-kata tidak diubah) dipecah per kalimat: versi 2 kalimat per halaman terpotong ("…for your fir") karena kotak teks lebih sempit dengan portrait. Sesudah dipecah, 7/7 halaman Maya/Kai diverifikasi `isTextTruncated = false`. Ukuran font/kotak tidak diubah.
- **Idle breathing** Rio, Maya, Kai: 4 frame 4 fps per arah, fase acak per NPC (tidak bernapas serempak). **Tidak ada kedipan mata** (pack: frame 3 = frame 1). NPC tetap tidak berjalan.

## Fase 5 — VFX
- `VfxPlayer`: pool 4 SpriteRenderer dibuat sekali, tanpa particle system, tanpa alokasi per frame, nonaktif saat tidak ada efek (ramah mobile). Soil (cangkul/tanam), water, harvest di petak; reward sparkle di atas pemain saat ikan tertangkap (frame kontak catch) dan saat hadiah quest dibayar.
- Ukuran efek sesuai pack (frame 0 kecil, membesar sampai ±0,85 unit di frame 3), 12 fps, 0,33 s.

## Fase 6 — Testing
| Test | Hasil |
|---|---|
| EditMode (Unity Editor, MCP) | **276/276** (263 + 13 baru `ActionAnimationTests`: playback/kontak sekali/loop/input buruk/cast 0,3 s, fallback arah, mapping farm & fishing, idle NPC, portrait + restore layout, TalkingNpc, tolak saat modal lain) |
| PlayMode | **15/15** (12 lama + 3 baru `ActionAnimationPlayModeTests` di scene publik dengan sprite uji: pose + VFX di kontak + aksi tidak terulang + bibit −1 saja; fishing catch ikan +1 sekali, pose mengikuti state, idle setelah tutup; cancel/disable/scene change → idle, gate lepas, rod tip dilepas) |
| Console Editor | 0 error dari kode baru (1 error "Cannot load scene" dari test New Game lama = T-69, diharapkan) |
| E2E browser, input keyboard nyata (`Tools/E2E/m38b-actions-flow.js`, build Local) | PASS: pose cangkul (arah kiri) tampil di build Release, save berisi tepat 1 petak dicangkul, E kedua tidak memicu apa-apa, dialog Maya + portrait; 0 error |
| Save M3.7 → M3.8-B | PASS (`a49b44dd` → `044a5b94`) |
| Save M3.8-D → M3.8-B | PASS (`ff09f690` → `b916babb`) |
| Save M3.8-A → M3.8-B | PASS (`50178634` → `1ba0cb10`) |
| New Game (klik nyata) | PASS |
| Responsif | 1920x1080, 1366x768, 844x390 touch, 667x375 touch, 390x844 portrait: 0 error; HUD/joystick/Interact sama dengan baseline M3.8-A |
| Public build | load, jalan, Backpack: 0 error, tampilan prosedural, tanpa art lokal |
| Preview live | load 7,4 s (jaringan), 0 error, dialog Maya tampil |
| Keamanan | GUID scan: 30 file kandidat vs 556 GUID lokal → **0** rujukan; `Verify-WebBuild -ScanRepo` 686 file bersih; `Web.asset` tidak akan di-stage |

**Tidak dijalankan:** HP nyata (G-1), gamepad, uji touch-Interact dengan jari ke NPC di browser (jalur kode sama dengan E — `InteractPerformed`), test batchmode Unity dengan Editor tertutup (dijalankan lewat Editor/MCP; batchmode akan diulang untuk build terverifikasi setelah commit).

### Performa (mesin ini)
| | M3.8-A | M3.8-B |
|---|---|---|
| Desktop load median (Chromium lokal) | 0,99 s | 1,09 s |
| Desktop FPS idle / jalan | 60 / 60 | 60 / 60,2 (frame terburuk 17,3 ms) |
| Emulasi HP (CPU 4x, ±4 Mbit/s) — **bukan HP nyata** | ±22,4 s, ±38 FPS | ±24,7 s, ±36 FPS |

Kenaikan load emulasi ±2,3 s = +1 MB data (150 sprite RGBA32 tanpa kompresi, sesuai manifest).

## Status setiap clip
| Clip | Arah | Frame / fps | Status |
|---|---|---|---|
| hoe | d l r u | 5 / 10 | **Aktif.** Arah d: mata cangkul tetap di samping kaki (tidak memukul ke depan) |
| plant | d l r u | 4 / 10 | **Aktif.** Arah u: kantong bibit di sisi kiri |
| water | d l r u | 4 / 10 | **Aktif.** Arah u: kaleng di sisi kiri |
| harvest | d l r u | 4 / 10 | **Aktif** |
| cast | d | 4 / diregang 0,3 s | **Aktif** (arah lain memakai d) |
| wait | d | 3 / 4 loop | **Aktif** |
| reel | d | 4 / 10 loop | **Aktif** |
| catch | d | 4 / 10, tahan | **Aktif** (joran hilang, ikan di tangan) |
| fail | d | 3 / 10, tahan | **Aktif** |
| rio/maya/kai idle | d l r u | 4 / 4 loop | **Aktif** (napas halus, tanpa kedipan) |
| vfx soil/water/harvest/reward | — | 4 / 12 | **Aktif** |
Tidak ada clip yang ditolak. Tidak ada clip jalan NPC atau full-body redraw di pack ini.

## Masalah visual & teknis (jujur)
1. **Bukan animasi full-body**: pack adalah cut-out prosedural (lengan/alat diputar, badan diam). Terbaca sebagai aksi pada skala game, tapi tidak sehalus animasi gambar tangan.
2. Hoe arah bawah: cangkul berayun di samping kaki, tidak "menghantam" petak di depan.
3. Fishing hanya arah bawah; joran mengarah ke kanan. Cocok untuk dermaga sekarang (bobber di kanan), tidak cocok jika nanti ada spot memancing di kiri.
4. Kedipan NPC **tidak ada**.
5. VFX kecil dan tipis (sesuai desain pack); bisa diperbesar bila founder mau.
6. Saat pose farm, pemain tidak berbalik ke petak — arah tetap arah hadap terakhir (sama seperti sebelumnya).
7. Dialog NPC dipecah per kalimat agar tidak terpotong dengan portrait.

## File berubah (tracked, belum commit)
- Kode baru: `Scripts/Player/{CharacterAction, ActionPlayback, CharacterActionSet, PlayerActionAnimator}.cs`, `Scripts/Vfx/{VfxKind, VfxSet, VfxPlayer}.cs`, `Scripts/Npc/TalkingNpc.cs`.
- Kode diubah: `SpriteCharacterView` (override aksi), `FarmFieldHost` (event `ActionSucceeded`, `PlotPosition`), `FishingController` (event `VisualStateChanged`, `View`, `Settings`), `FishingView` (`RodTipProvider`), `NpcView`/`NpcVisualSet` (idle loop), `DialogueUI` (portrait opsional).
- Prefab baru: `Prefabs/World/Npc/Npc_Villager.prefab`.
- Test: `Tests/EditMode/ActionAnimationTests.cs`, `Tests/PlayMode/ActionAnimationPlayModeTests.cs`. Tool: `Tools/E2E/m38b-actions-flow.js`.
- Lokal saja (tidak ke GitHub): `Art/AnimationPack02/` (150 PNG), `Data/LocalArt/{CharacterActionSet_PlayerMale, VfxSet_Pack02}.asset`, idle frame di `NpcVisualSet_{Rio,Maya,Kai}`, scene `GameplayPrototype` (komponen `PlayerActionAnimator` di Player_A0, objek `ActionVfx`, `Portrait` di DialoguePanel, `Npc_Maya`, `Npc_Kai`).

## Struktur scene (GameplayPrototype, lokal)
- `Player_A0` + `PlayerActionAnimator` (view = `Sprite_A0`, facing, actions, farm, fishing, quests, vfx).
- `ActionVfx` (VfxPlayer, set `VfxSet_Pack02`).
- `GameplayUI/…/DialoguePanel/Portrait` (Image, nonaktif default).
- `NPCs/Npc_Rio` (lama), `NPCs/Npc_Maya`, `NPCs/Npc_Kai` (instance `Npc_Villager`).

## Langkah Inspector (untuk belajar)
Pilih `Player_A0` → komponen **Player Action Animator**: field *Actions* = `CharacterActionSet_PlayerMale` (kosongkan = pose mati, game tetap jalan). Pilih `Npc_Maya` → **Talking Npc**: *Speaker Name*, *Prompt Text*, *Lines* (satu elemen = satu halaman dialog). **Npc View** → *Visuals* = `NpcVisualSet_Maya`, *Resting Facing*.

Penjelasan singkat: **ScriptableObject** (`CharacterActionSet`) adalah "data resep" yang disimpan sebagai file aset — berisi daftar frame per arah, tidak berubah saat main. **Event** (`ActionSucceeded`) adalah "pengumuman": sistem farm mengumumkan aksi sudah sukses, dan animator hanya mendengarkan; animator tidak bisa menyuruh farm melakukan apa-apa, sehingga hadiah/transaksi tidak mungkin dobel.

## Langkah reproduksi untuk founder (Preview)
1. Buka https://a645ae89.lifetopia-play.pages.dev. 2. Pilih Hoe (1), jalan ke petak, E → pose mencangkul + debu tanah. 3. Bibit (4) → menanam; Watering Can (2) → menyiram + cipratan; tunggu panen → memanen + kilau. 4. Fishing Rod (3) di ujung dermaga → cast, menunggu, reel, catch/fail. 5. Bicara dengan Maya (dekat papan INFO) dan Kai (dekat dermaga). 6. Perhatikan Rio/Maya/Kai bernapas pelan.

## Rekomendasi berikutnya
Founder acceptance M3.8-B di Preview. Setelah diterima: commit + push aman (eksplisit, tanpa `Web.asset`), build terverifikasi dari commit, batchmode test, preview penutup. Lalu M3.8-C Audio (hanya atas instruksi founder).

---

## Founder Acceptance tahap 1 (founder-reported, 6 Desember 2026): 28/28 LULUS
Founder menguji Preview `a645ae89` (build `M3-08-B-20261205-0506`): **28/28 lulus**. Ada dua permintaan revisi arah animasi sebelum M3.8-B ditutup (di bawah).

## Revisi founder (6 Desember 2026) — arah animasi

### Revisi 1 — Farming menghadap petak: SELESAI (Editor + test)
- Arah pose ditentukan dari posisi kaki pemain ke titik tengah petak yang benar-benar dikerjakan (sumbu terbesar menang). Arah hadap terakhir tidak dipakai lagi.
- Pemain ikut berbalik ke petak (`PlayerFacing.Face`), sehingga idle setelah pose tetap menghadap petak. Langkah berikutnya mengikuti input lagi seperti biasa.
- Berlaku untuk hoe, plant, water, dan harvest; sprite l/r/u/d dari Pack 02 dipakai sesuai arah.
- Bila pemain berdiri hampir di atas petak (jarak < 0,4 unit), arah hadap sekarang dipertahankan supaya pose tidak berkedip.
- Facing hanya untuk tampilan. Target interaksi tetap petak terdekat, dan root, collider, kecepatan, jangkauan, serta aturan tidak berubah. Satu aksi tetap satu transaksi (diuji).
- Hasil di Unity (scene lokal, art asli):
  - kanan petak → Left (hoe, water);
  - kiri petak → Right (hoe, harvest);
  - atas petak → Down (hoe);
  - bawah petak → Up (plant).
- Alat mengarah ke petak pada frame kontak. Pengecualian: hoe Down tetap berayun di samping kaki (batas art Pack 02).
- Transaksi: bibit 3→2, +1 Tropical Fruit sekali, quest 3/8→6/8 satu langkah per aksi.

### Revisi 2 — Fishing menyamping: SELESAI dengan Animation Pack 03 (Preview `531f36c5`)
Founder memilih opsi 1 (aset baru). ChatGPT menyediakan **Animation Pack 03 — Side Fishing**: 18 PNG arah kanan (cast 4, wait 3, reel 4, catch 4, fail 3).

**Kalibrasi art (lokal, tidak di GitHub)**
- Backup sebelum impor (136 file + SHA256SUMS, di luar repo).
- SHA-256: 18/18 cocok dengan manifest. Impor: Single, FullRect, pivot (0,5; 0,125), Bilinear, Clamp, tanpa mipmap, RGBA32. Path `Art/AnimationPack03/BatchR/Player/<action>/r/` (di-exclude lewat `.git/info/exclude`).
- **PPU 60, bukan 64 (deviasi dari permintaan founder, dengan alasan terukur).**
  - Idle kanan: tinggi 104 px, lebar kepala 52 px.
  - Pack 03: tinggi 93–98 px, kepala ±48 px, yaitu sekitar 7 % lebih kecil.
  - Dengan PPU 64, pemain tampak menyusut saat mulai memancing. Dengan PPU 60, tinggi efektif ±103,5 px dan kepala sama besar dengan idle (diverifikasi dengan close-up berdampingan). Kaki tetap di pivot.
  - Bila founder lebih suka PPU 64, cukup ubah PPU di import setting dan rumus rod tip. Kode tidak perlu diubah.
- Rod tip per frame diukur visual (manifest hanya titik awal), lalu diisi ke `rodTipsRight` dengan rumus (px−64)/60, (112−py)/60. Catch tidak memakai rod tip karena ikan dipegang tanpa joran.
- QC piksel:
  - tidak ada tali, bobber, atau efek air yang tergambar;
  - piksel samar hanya halo anti-aliasing 1 px dan bintik alpha-1 yang tidak terlihat;
  - tidak ada frame yang ditolak.

**Integrasi**
- `CharacterActionSet_PlayerMale` (lokal) kini punya frame `right` untuk cast, wait, reel, catch, dan fail. Arah ke bobber dermaga = Right, jadi pose kanan otomatis dipakai.
- Timing tidak diubah: cast 0,3 s, bite delay, kecepatan marker, zona, batas waktu, dan reward sama.
- Catch menampilkan ikan karang tanpa joran; tali disembunyikan; +1 Reef Fish satu kali.
- **Perbaikan kecil:** pada state *Cancelled*, tali, bobber, dan ripple kini ikut hilang. Sebelumnya tali bisa menggantung dari sprite idle selama panel "Cancelled" masih terbuka; masalah ini sudah ada sejak M3.8-B awal. Ada test baru untuk ini.
- Setelah selesai atau batal, pemain kembali idle ke arah hadap semula. Fishing tidak mengubah facing.

**Perbedaan Pack 03 dari spesifikasi (dicatat, tidak diblok)**
- Path BatchR, bukan BatchU.
- `cast_r_00` tanpa ancang-ancang di belakang kepala.
- Posisi rod tip berbeda dari target spec, tetapi sudah diukur ulang.
- `catch_r_00` berupa pose berdiri polos.
- Pack 03 adalah gambar ulang, bukan piksel identik dengan idle. Wajah dan rambut sedikit berbeda, tetapi skala dan palet cocok.

### File revisi
- `PlayerActionAnimator` (`DirectionToTarget`, arah petak/bobber, `CurrentDirection`, `faceDeadZone` 0,4).
- `PlayerFacing.Face`, `CharacterActionSet.ActionClip.rodTipsLeft/Right/Up` + `RodTipsFor`.
- `FishingView.Anchor`, `LineVisible`, `BobberVisible`, dan state Cancelled yang menyembunyikan tali/bobber.
- Test baru:
  - EditMode: `DirectionToTarget_FromFourSides…`, `RodTips_BelongToTheDirectionOfTheFrames`, `PlayerFacing_Face…`;
  - PlayMode: `FarmPose_FacesThePlotWorked_FromFourSides_OneTransactionEach`, `Fishing_FacesTheBobber_WhenSideArtExists_ElseDown_FacingUntouched`; test cancel kini juga memeriksa tali/bobber hilang.
- E2E baru: `Tools/E2E/m38b-farm-sides.js`, `m38b-fishing-flow.js`, `m38b-mobile-touch.js`.
- Lokal saja: Pack 03 (18 PNG) dan `CharacterActionSet_PlayerMale.asset`.
- Tidak ada perubahan pada:
  - scene, prefab, dan save schema;
  - ekonomi, quest, UI/HUD, kamera, dan joystick;
  - NPC (posisi Maya/Kai, dialog, idle) dan VFX.

### Test revisi
**Unity**
- EditMode **279/279**, PlayMode **17/17**.
- Console Editor hanya berisi entri yang diharapkan (T-69, warning save rusak dari test).

**Browser E2E pada build Local `M3-08-B-20261206-rev` (input nyata, server lokal)**
- Farming 4 sisi (`m38b-farm-sides.js`): PASS.
  - Kanan petak → Left (hoe, plant, water); atas → Down; bawah → Up; kiri → Right.
  - Tilled 0→4 dan bibit 3→2: satu transaksi per aksi. 0 error.
- Fishing (`m38b-fishing-flow.js`): PASS.
  - Cancel tidak meninggalkan tali/bobber.
  - Percobaan 1 meleset ("Too late"): 0 ikan.
  - Percobaan 2 catch: Reef Fish 0→1 tepat sekali.
  - Fail berikutnya: tetap 1.
  - 0 error.
- Mobile landscape emulasi 844×390, sentuh (`m38b-mobile-touch.js`): PASS.
  - Joystick menggerakkan pemain ke dermaga; Interact melempar kail dengan pose kanan.
  - Cancel lewat tombol, lalu hoe lewat Interact: tilled +1, 0 ikan, 0 error.
- Save compatibility (M3.7, M3.8-D, M3.8-A, M3.8-B lama → build baru): 4/4 PASS. "Save loaded", koin tetap, tanpa penolakan.
- New Game flow: PASS.
- Public build `M3-08-B-public-20261206-rev`: smoke test placeholder 0 error.
- `Verify-WebBuild` kedua build: OK (warning dirty diharapkan).
- `-ScanRepo`: 0 secret. GUID art lokal di file tracked: 0.
- Preview live `531f36c5`: muat ±15 s (desktop, jaringan rumah), fishing kanan + farming kiri benar, 0 error.

### Build dan Preview
| Build | Variant | Total | `Build/` | Catatan |
|---|---|---|---|---|
| `M3-08-B-20261206-rev` | Local | 9,96 MiB | 9,81 MiB | +0,21 MiB vs `M3-08-B-20261205-0506` (Pack 03); data.br 4.735.121 B, wasm.br 5.445.675 B |
| `M3-08-B-public-20261206-rev` | Public | 6,97 MiB | 6,82 MiB | placeholder, tanpa art lokal |

- **Preview `531f36c5-c4bd-4fb1-bda0-90e7225e955c`**: https://531f36c5.lifetopia-play.pages.dev (alias https://preview.lifetopia-play.pages.dev).
- Deploy memakai `-ArtworkApproved`, atas persetujuan founder.
- Source `112252e` dirty (belum commit).
- Production tetap `853aa120` / `M3-07-20261203-2232`, dicek lewat wrangler dan `version.json` live.

### Screenshot (lokal, `M3-08-B-screenshots-local/revision/`)
- Farming Editor: `before_hoe_right_of_plot.png`, `after_*`.
- Farming browser: `e2e_farm_A_hoe_left.png`, `e2e_farm_A_plant_left.png`, `e2e_farm_A_water_left.png`, `e2e_farm_B_hoe_down.png`, `e2e_farm_C_hoe_up.png`, `e2e_farm_D_hoe_right.png`.
- Fishing close-up Editor: `fish_r_cast_closeup.png`, `fish_r_wait_closeup.png`, `fish_r_reel_closeup.png`, `fish_r_catch_closeup.png`, `fish_r_fail_closeup.png`, `fish_r_cancel_no_line.png`.
- Fishing browser: `browser_wait.png`, `e2e_2_reel.png`, `e2e_2_result_1.png` (catch), `e2e_2_result_0.png` (too late), `browser_cancel.png`.
- Mobile: `mobile_fish_panel.png`, `mobile_fish_cancel.png`, `mobile_farm_hoe.png`.
- Preview live: `preview_live_fish_wait.png`, `preview_live_farm_hoe.png`.

### Sisa masalah / batasan
- PPU 60 untuk Pack 03 (lihat di atas); perlu konfirmasi founder.
- Cast tanpa ancang-ancang; `catch_r_00` pose polos; gambar ulang tidak identik piksel dengan idle.
- Fishing samping hanya arah kanan. Arah lain memakai fallback Down sampai ada art.
- Hoe Down berayun di samping kaki (batas Pack 02).
- Bila pemain berdiri di tepi petak, arah dihitung ke titik tengah petak. Contoh: di tepi bawah petak, pemain menghadap Up.
- Belum ada full-body animation dan kedipan NPC (backlog).
- Prompt "Needs water: select Watering Can" membungkus 2 baris di Game view Editor. Ini detail UI lama dan tidak diubah.
- Belum diuji di HP nyata; mobile hanya emulasi desktop.
- Belum commit/push, menunggu founder acceptance.

## Founder Acceptance tahap 2 — revisi final (founder-reported, 6 Desember 2026): 14/14 LULUS
Founder menguji Preview `531f36c5` (build `M3-08-B-20261206-rev`): **14/14 lulus**, tanpa catatan tambahan. Total M3.8-B: **42/42** (28 + 14).

### Keputusan founder (6 Desember 2026)
1. Animation Pack 02 dan Animation Pack 03 disetujui. Keduanya tetap lokal dan tidak masuk GitHub.
2. **PPU 60 disetujui khusus sprite Side Fishing Pack 03.** Ukuran karakter terlihat konsisten saat playtest. Artwork dunia dan karakter lain tetap PPU 64.
3. Farming otomatis menghadap petak target disetujui.
4. Fishing menghadap kanan di dermaga sekarang disetujui.
5. Posisi, dialog, portrait, dan idle animation Rio, Maya, dan Kai disetujui.
6. Seluruh gameplay VFX disetujui.
7. Perbedaan kecil wajah dan rambut pada sprite fishing diterima.
8. Tetap di backlog: full-body animation, kedipan NPC, fishing arah tambahan, dan penyempurnaan hoe arah bawah.
9. Tidak ada revisi visual tambahan pada M3.8-B.

### Hasil kalibrasi Side Fishing (Pack 03) — final
| Ukuran | Idle kanan (Pack 01) | Pack 03 | Hasil di game |
|---|---|---|---|
| Tinggi badan (px) | 104 | 93–98 (cast ±97) | PPU 60 → ±103,5 px setara PPU 64 |
| Lebar kepala (px) | 52 | ±48 | sama besar dengan idle di close-up |
| Pivot kaki | (64, 112) → (0,5; 0,125) | sama | kaki tidak bergeser saat masuk/keluar fishing |

Rod tip kanan diukur visual per frame (rumus (px−64)/60, (112−py)/60). Catch tanpa joran. SHA-256 18/18 cocok. Tidak ada frame yang ditolak.


## Commit, build terverifikasi & preview penutup (06-12-2026)

**Commit dan push** (disetujui founder setelah semua pemeriksaan lulus): `81bee7d` "feat(m3.8-b): character & gameplay animation - action poses, VFX, Maya and Kai" → `origin/main` (112252e..81bee7d).
- 46 file di-stage satu per satu (tanpa `git add -A`): 8 script yang diubah, 13 file baru beserta `.meta` (prefab `Npc_Villager`, `TalkingNpc`, `ActionPlayback`, `CharacterAction`, `CharacterActionSet`, `PlayerActionAnimator`, `Vfx/*`), 2 file tes, 4 skrip E2E, dan dokumen.
- Pemeriksaan sebelum commit:
  - GUID scan: 0 referensi ke aset lokal. Prefab hanya merujuk script, `tmp_circle_64.png` yang memang ter-track, dan GUID builtin.
  - Secret scan (`Verify-WebBuild -ScanRepo`): 691 file, bersih.
  - Tidak ada PNG untracked yang ikut di-stage.
- `Web.asset` lokal **tidak** di-stage. Pack 02/03, screenshot, backup, ScriptableObject lokal, scene privat, dan artefak build tidak masuk GitHub.

**Build terverifikasi** (dibuat satu per satu dengan Editor tertutup):

| Build | Varian | Source | `Build/` | Total | Catatan |
|---|---|---|---|---|---|
| `M3-08-B-20261206-2211-v` | Local | `81bee7d`, dirty false | 9,81 MiB | 9,95 MiB | localContent 1055 file, fingerprint `d6ca6b1e…1122`; localOverrides = `Web.asset` |
| `M3-08-B-public-20261206-2209-v` | Public | `81bee7d`, dirty false | 6,82 MiB | 6,97 MiB | `contentMode` public-placeholder, tanpa art lokal |

Keduanya memakai: version.json schema 2, Release, IL2CPP OptimizeSize, Stripping High, Disk Size, Brotli, dan baseline HUD/kamera/joystick/TMP M3.8-A.

**Tes yang benar-benar dijalankan:**
- Unity batchmode dari `81bee7d`: **EditMode 279/279**, **PlayMode 17/17**, exit 0.
- E2E browser pada build Local terverifikasi (server lokal):
  - farming 4 sisi PASS (tilled 0→4, benih 3→2);
  - fishing cancel/catch/fail PASS (+1 ikan sekali, cancel/fail tidak menambah);
  - aksi + dialog Maya PASS;
  - mobile emulasi sentuh 844×390 PASS (cancel → 0 ikan, cangkul → +1 tilled);
  - New Game PASS;
  - save compat M3.7, M3.8-D, M3.8-A, dan M3.8-B-rev → terverifikasi: **4/4 PASS** (rantai `M3-08-B-20261205-0506` → terverifikasi tidak dijalankan; format save-nya identik dengan rev);
  - responsif 1280×720, 1920×1080, 1366×768, 844×390, 667×375: 0 error, canvas penuh.
- Double-transaction di Preview live: 5× E cepat dengan cangkul → 1 tilled; 5× E dengan benih → benih −1 saja. PASS, 0 error. Selain itu ada tes EditMode `SameAttempt_NeverPaysTwice`, `SpamPresses_OneAward`, dan `Harvest_Twice_GivesOnlyOneCrop`.
- Public terverifikasi: smoke test (jalan, bag) 0 error.

**Performa** (mesin dev, Intel UHD, Chromium Playwright):
- Desktop 1280×720: muat ±1,1 s (lokal, tanpa throttling), **60 FPS** idle/jalan, frame terburuk ±17 ms.
  - Run pertama hanya ±34 FPS karena tab lain masih menjalankan game. Setelah tab dikosongkan, hasilnya 60 FPS.
- **Emulasi** mobile (CPU 4×, ±4 Mbit/s, 844×390 DPR3): muat ±25 s, ±36 FPS. Ini **bukan** pengukuran HP nyata.

**Preview penutup:**
- **`0508ace8-27de-41aa-9542-0771d9b2fffe`**, build `M3-08-B-20261206-2211-v`: https://0508ace8.lifetopia-play.pages.dev (alias https://preview.lifetopia-play.pages.dev).
- Pemeriksaan pasca-deploy sempat melaporkan 404 sementara pada `framework.js.br` sesaat setelah upload. Dicek ulang ±1 menit kemudian: keempat file 200 dengan `Content-Encoding: br`.
- Smoke test live: muat ±4,3 s, fishing dan farming berjalan, `version.json` commit `81bee7d` dirty false `local-art`, 0 error.
- **Production tidak berubah:** `853aa120-590b-4905-bfd8-5e4ddd800ef3`, dicek lewat wrangler dan `version.json` live `M3-07-20261203-2232`.

**Status: M3.8-B DITUTUP.** Sisa backlog: T-77 (full-body animation, polish hoe Down), T-78 (fishing kiri/atas), T-79 (NPC blink). M3.8-C belum dimulai; readiness ada di `M3-08-C-audio-readiness.md`.
