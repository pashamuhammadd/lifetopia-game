# M3.8-A Visual & UI Polish — laporan (4–5 Desember 2026)

Status: **DITUTUP 05-12-2026.** Founder acceptance kalibrasi 15/15 (04-12-2026) dan final 20/20 (05-12-2026), keduanya founder-reported di Cloudflare Preview. Commit, build terverifikasi dan preview penutup: Bagian 4. Production tetap M3.7.

## Bagian 1 — Kalibrasi awal (DITERIMA founder 15/15, founder-reported, 04-12-2026)
| Item | Nilai baseline (dipertahankan) |
|---|---|
| HUD desktop | ±80 % dari M3.7 lewat `HudScale` (reference 1600x900, match 0.5) |
| HUD mobile | minimum 0,52 CSS px per reference px |
| Kamera outdoor | orthographic size 6,05 (+10 % area) |
| Touch | `TouchHitAreas` min 44 CSS px; joystick + Interact hasil generate (`TouchControlSprites`/`TouchControlsSkin`) |
| Interior | kamera adaptif tidak diubah |
| Build kalibrasi | Local `M3-8-A-20261204-1340`, Public `M3-8-A-20261204-1354` |

## Bagian 2 — Final visual & UI polish
### Build & deployment
| Item | Nilai |
|---|---|
| Local build (Preview) | **`M3-8-A-20261204-1843`**, `Build/` 8,78 MiB (kalibrasi 8,28; M3.8-D 8,12), dirty=true (belum commit) |
| Public build | **`M3-8-A-20261204-1841`**, 6,96 MiB (M3.8-D 6,47), content public-placeholder |
| Preview | deployment **`7486510f-003e-44c9-a01e-a907d206db87`** — https://7486510f.lifetopia-play.pages.dev (alias https://preview.lifetopia-play.pages.dev) |
| Production | **tidak berubah**: `853aa120-590b-4905-bfd8-5e4ddd800ef3`, build `M3-07-20261203-2232` (dicek script + version.json live) |
| Setting M3.8-D | tetap: Release, IL2CPP OptimizeSize, stripping High, code DiskSize |

### Yang dikerjakan
- **TextMeshPro** (bagian dari com.unity.ugui 2.0, tanpa package baru). Fredoka SemiBold (heading, tombol utama), Nunito Sans Regular/Bold/Italic (body). Sumber resmi, OFL 1.1, hash di `Assets/_Lifetopia/Fonts/README.md`. Atlas SDF statis 512x512, 105 glyph, 0 hilang, tanpa fallback/emoji. TMP Essentials dipangkas (tanpa LiberationSans/EmojiOne di Resources).
- **Migrasi Text → TMP**: 101 komponen di 4 prefab UI + 2 scene; 82 referensi serialized disambung ulang (0 null baru); semua kode UI pakai `TMP_Text`.
- **UI Asset Pack 02** (lokal, 56 PNG, SHA-256 cocok manifest, di `.git/info/exclude`): 9-slice sesuai manifest, PPU 100, tanpa kompresi/mipmap. PPU dunia tidak berubah. Skin `UiSkinPack02` (24 frame, 19 ikon) didaftarkan `LocalArtBindings`; file publik hanya memberi "peran" (`UiSkinPart`). Build publik tetap tampilan prosedural.
- **Panel**: HUD waktu/coin, tombol Bag, hotbar, toast, Backpack (slot, detail), Market (tab, baris, tombol +/−, Max, Purchase), Fishing (bar progres), Game Menu (tombol ikon, Resume/Controls/New Game, layar Controls read-only, ikon status save), konfirmasi New Game, quest tracker (panel, marker, chevron, progress bar visual), dialog (panel, nameplate, ikon next), prompt interaksi, keyboard hint (ikon, bisa diciutkan), housing (tombol Decorate/Exit/Done/Store/Cancel, daftar furnitur).
- **Joystick**: Batch N dibandingkan dengan joystick yang disetujui. Batch N base opak & polos (menutupi dunia) → **joystick yang disetujui dipertahankan**. Batch N tetap ter-import, bisa diaktifkan nanti.
- Tidak ditambahkan: kontrol Settings/Audio palsu (audio = M3.8-C). Ekonomi, quest, save schema, ikon item, portrait, art dunia tidak berubah.

### Masalah yang ditemukan & diperbaiki selama pengujian
1. Ikon keyboard menimpa teks hint → label diberi ruang + auto-size.
2. Tombol berskin tampak pudar (alpha bayangan placeholder 35 % terbawa) → menu & housing dibuat opak.
3. Ikon "next" dialog menimpa teks hint → hint dipersempit kanan.
4. **Angka hotbar 1–5, jumlah item ("3") dan huruf "B" hilang** (TMP *Truncate* membuang baris yang tingginya tidak muat; Text lama tetap menggambar) → label pendek memakai *Overflow*; dijaga test `ShortLabels_AreNeverHiddenByTruncate`.

### Test yang dijalankan
| Test | Hasil |
|---|---|
| EditMode (Unity Editor) | **263/263** (256 + 7 baru `UiSkinAndFontTests`) |
| PlayMode | **12/12** (termasuk save M3.7, New Game, quest reward sekali, rumah masuk/keluar, furnitur, farm) |
| Console Editor | 0 error, 0 warning setelah buka scene (1 error "Cannot load scene" saat PlayMode test memang diharapkan, T-69) |
| E2E New Game (browser, klik nyata, build final) | PASS (koordinat diukur ulang; assertion tidak dilemahkan) |
| Save kompatibilitas M3.7 → M3.8-A | PASS |
| Save kompatibilitas M3.8-D → M3.8-A | PASS |
| Responsif | 1920x1080, 1366x768, 1280x720, 1024x768, 844x390 (touch), 667x375 (touch), 390x844 portrait (overlay rotate): 0 error console |
| Performa desktop (mesin ini, Chromium, lokal) | load median 1,04 s, 60 FPS idle & jalan, 0 error |
| Emulasi HP (CPU 4x, ~4 Mbit/s) | load ±22,2 s (M3.8-D 20,9 s), ±41 FPS emulasi — **bukan pengukuran HP nyata** |
| Public build | load + bag + jalan, 0 error, tanpa art lokal; scan repo 660 file bersih; 0 file tracked merujuk GUID art lokal |
| Preview live | load 3,8 s, 0 error; Market beli 1 bibit (100→90 coin, bibit 3→4), quest progres 2/8 |

Tidak dijalankan: HP nyata (Android/iOS), gamepad, masuk rumah lewat browser di build final (dicakup PlayMode test + screenshot Editor sebelum perbaikan opasitas).

### Screenshot (lokal, tidak di-commit)
`Documentation/Progress/M3-08-A-screenshots-local/final/` (desktop/mobile/portrait, public, preview) dan `final/editor/` (semua panel; beberapa diberi akhiran `_before-...-fix`).

## Bagian 3 — Final Founder Acceptance (founder-reported, 05-12-2026): 20/20 LULUS
Diuji di Preview https://7486510f.lifetopia-play.pages.dev (build `M3-8-A-20261204-1843`), termasuk HP:
1. Desain HUD baru lebih menarik. 2. Ukuran HUD dan jarak kamera nyaman. 3. Font bagus dan mudah dibaca. 4. Tidak ada teks terpotong / karakter hilang. 5. Hotbar + indikator slot aktif jelas. 6. Backpack bagus dan berfungsi. 7. Rio's Market bagus, transaksi berfungsi. 8. Quest Tracker mudah dibaca. 9. Game Menu bagus. 10. Resume dan Controls berfungsi. 11. New Game punya konfirmasi dan berfungsi. 12. Fishing UI bagus dan berfungsi. 13. Housing dan Decorating UI bagus. 14. Joystick nyaman di HP. 15. Tombol/panel tidak terpotong di HP. 16. Local Save tetap berfungsi setelah reload. 17. Farming dan fishing tanpa regresi. 18. Tidak ada crash/bug mengganggu. 19. Sesuai identitas Modern Tropical Cozy. 20. Founder puas dengan kualitas visual UI.

**Baseline yang ditetapkan:** HUD desktop 0,8x; minimum mobile 0,52; kamera outdoor 6,05; reference 1600x900; touch hit area + joystick yang disetujui; Modern Tropical Cozy UI; TextMeshPro; Fredoka SemiBold + Nunito Sans; UI Asset Pack 02.

Catatan: model HP, browser, FPS dan memori tidak dicatat (G-1 tetap terbuka).

## Bagian 4 — Commit, build terverifikasi & preview penutup (05-12-2026)
| Item | Nilai |
|---|---|
| Commit (kode + docs acceptance) | `d128735` di `origin/main` (141 file, staging eksplisit; `Web.asset` lokal tidak di-stage) |
| Pemeriksaan keamanan | Scan GUID: 137 file kandidat vs 350 GUID aset lokal → 0 rujukan; semua GUID di file publik terselesaikan (0 missing reference); `Verify-WebBuild -ScanRepo` 661 file bersih; tidak ada PNG/screenshot/backup/build/LocalArt/UIPack02/GameplayPrototype di commit; font TTF lewat LFS (OID = SHA-256 di README), lisensi OFL ikut |
| Local build terverifikasi | **`M3-08-A-20261205-0415-v`**, `Build/` 8,78 MiB (data 3.514.217 B, wasm 5.434.264 B), version.json schema 2: commit `d128735`, **dirty false**, `localOverrides` = `Web.asset` (disengaja), local art 648 file fingerprint `93c8a687…`, Release / IL2CPP OptimizeSize / stripping High / DiskSize |
| Public build terverifikasi | **`M3-08-A-public-20261205-0418-v`**, `Build/` 6,96 MiB, commit `d128735`, dirty false, content public-placeholder |
| Tes (Unity batchmode, Editor tertutup) | EditMode **263/263**, PlayMode **12/12** |
| E2E (build terverifikasi) | New Game PASS; save M3.7 → M3.8-A PASS (`174aee8c` → `5b3de49c`); save M3.8-D → M3.8-A PASS (`46241b46` → `40f7f15d`); responsif 1920x1080, 1366x768, 1280x720, 1024x768, 844x390 + 667x375 (touch), 390x844 portrait: 0 error; TextMeshPro tampil benar di Release + stripping High |
| Performa | Desktop (mesin ini): load median 0,99 s, 60 FPS idle/jalan. Emulasi HP (bukan HP nyata): load ±22,4 s, ±38 FPS emulasi |
| Public smoke | load, bag, menu: 0 error, tampilan prosedural, tanpa art lokal |
| Preview | **`97dd0e53-ad23-4861-8174-19a891755181`** — https://97dd0e53.lifetopia-play.pages.dev (alias preview); smoke live: load 3,8 s, 0 error, Market terbuka |
| Production | tidak berubah: `853aa120` / `M3-07-20261203-2232` |

Screenshot build terverifikasi (lokal): `M3-08-A-screenshots-local/verified/`.

### Batasan & backlog
T-73 (bagian Pack 02 belum dipakai, Batch N tidak aktif), T-74 (label buatan kode masih Truncate), T-75 (focus ring), T-76 (glyph hanya ASCII). G-1 HP nyata tetap terbuka.
