# M3.8 Production Release — Lifetopia World v0.3.8 (7 Desember 2026)

Status: **RILIS ke production pada 7 Desember 2026 dan sudah terverifikasi.** M3.8-C dan M3.8 Final QA & Production Release **ditutup resmi**. M0 sampai M3.8 selesai. Milestone berikutnya: **M4 Playable Vertical Slice** (belum dimulai; menunggu keputusan founder).

## 1–8. Identitas rilis
| # | Item | Nilai |
|---|---|---|
| 1 | Production URL | https://play.lifetopiaworld.io (juga https://lifetopia-play.pages.dev) |
| 2 | Production deployment ID | **`655e0af6-78dd-4cc7-bcdc-7aba6ec97335`** (https://655e0af6.lifetopia-play.pages.dev), branch `main`, 07-12-2026 |
| 3 | Production sebelumnya | `853aa120-590b-4905-bfd8-5e4ddd800ef3` (M3.7, build `M3-07-20261203-2232`, commit `6ba57a5`). Ini rollback target pertama. Alternatifnya `a063dbd4-223a-4ac5-a883-15e8aaeb4076` (M3.6 + favicon, build `M3-06-20261202-1332`, commit `88630c0`) |
| 4 | Build ID | `M3-08-C-20261207-1519-v` (varian Local, art asli, v0.3.8, milestone M3.8-C, channel Release) |
| 5 | Source commit | `cb5d0466ceb26b71e79f985f089a08599ba0c34b` (`cb5d046`), dirty false, tidak berubah selama build |
| 6 | Commit dokumentasi | Sebelum rilis: `a44917c` (Final QA) dan `ac22582` (Preview + acceptance 38/38). Laporan ini ada di commit dokumentasi rilis berikutnya (lihat `git log`) |
| 7 | Audio fingerprint | `eae4614a29703c48ab94f47d13b0a91841e559b6ccf8e8fe71ecda2cccbb5f24` (44 file) |
| 8 | Ukuran build | Local 16,34 MiB total. `Build/` 16,18 MiB (batas sementara 19 MiB). `.wasm.br` 5.484.432 B, `.data.br` 11.377.097 B. Public (verifikasi repo, tidak dirilis): `M3-08-C-public-20261207-1521-v`, 7,02 MiB |

**Identik dengan Preview yang diterima founder.**
- Sebelum rilis: semua file yang dilayani Preview `5bffdbaa` sama byte-per-byte dengan build dan folder upload (11/11).
- Saat deploy production, Wrangler melaporkan "Uploaded 0 files (11 already uploaded)", artinya isinya sama dengan yang sudah ada di Cloudflare dari Preview.
- Setelah rilis: file live di play.lifetopiaworld.io identik dengan folder upload (7/7 dibandingkan: `index`, `version.json`, favicon, `loader`, `framework`, `wasm`, `data`).

## 9. Final Founder Acceptance (founder-reported, 07-12-2026, Preview `5bffdbaa`)
| Bagian | Hasil |
|---|---|
| Desktop Core Gameplay | 12/12 |
| Desktop Visual & Audio | 10/10 |
| Real Mobile Android Chrome | 14/14 (lulus secara kualitatif) |
| Final Acceptance | 2/2 |
| **Total** | **38/38**, tanpa catatan tambahan |

Founder: tidak ada crash, bug atau lag yang mengganggu.
- Model HP dan waktu muat numerik **tidak dicatat**, dan tidak dikarang di sini.
- **iOS Safari, Silent Mode HP dan Firefox belum diuji.**
- Acceptance sebelumnya untuk M3.8-C: Audio Asset v03 5/5, In-game Audio 22/22, GeneralUser GS 4/4.

## 10. Tes otomatis (verified build, `M3-08-final-qa.md`)
**Tes Unity**
- EditMode 315/315.
- PlayMode 30/30, tiga kali berturut-turut.
- Deployment Guard 17/17.

**E2E browser, semua lulus**
- Farming 4 arah.
- Fishing: sukses, gagal, batal dan focus loss.
- Market: beli dan jual.
- Rumah: masuk, keluar, taruh, putar (bed) dan simpan.
- Dialog NPC.
- Quest 8/8 dengan reward +50.
- BGM malam pada 19:00.
- Audio unlock dan loop.
- Settings dan persistensinya.
- New Game.
- SAVE-4 dua arah.
- Responsif di 6 ukuran layar.
- Sentuh (emulasi).
- Fallback Public.
- Edge 158.

Firefox tidak diuji. Performa lokal: desktop sekitar 1,45 s dan 60 FPS; JS heap sekitar 25 MiB; WASM heap 66,5 MiB.

**Dry-run deploy**
- Ditolak bila tanpa persetujuan audio, fingerprint salah, atau tanpa persetujuan artwork.
- Lolos hanya bila kedua persetujuan diberikan.

## 11. Smoke test production (07-12-2026, Chromium Playwright, profil terisolasi baru, 1280×720)
| Cek | Hasil |
|---|---|
| `Verify-WebBuild.ps1 -Url https://play.lifetopiaworld.io` | LULUS. `/` 200. Empat file `Build/` 200, Content-Type benar, `Content-Encoding: br`. Path yang tidak ada → 404 |
| Header | `Cache-Control: no-cache, no-transform`, `X-Content-Type-Options: nosniff`, `X-Robots-Tag: noindex`, `Referrer-Policy: strict-origin-when-cross-origin` |
| `version.json` live | `M3-08-C-20261207-1519-v`, **v0.3.8**, M3.8-C, schema 2, commit `cb5d046` (source `cb5d0466ceb2…`), dirty false, audio 44 file, fingerprint `eae4614a…5f24`, credits GeneralUser GS |
| Muat game | Berhasil. Label "Playtest Build v0.3.8 · M3.8-C · 2026-12-07 · cb5d046". Waktu muat sekitar 4,6 s lewat internet dari laptop ini |
| Audio | 0 cue dan 0 sumber audio sebelum input. Setelah klik pertama: BgmVillageDay dan AmbVillageDay |
| Gameplay | Jalan (StepGrass), pilih alat (UiSelect), siram petak (FarmWater, tersimpan di save), dialog Maya (NpcTalk, UiDialogNext) |
| Settings | Music diubah ke sekitar 41 % dan Mute on/off. Tersimpan di `lifetopia.settings.audio` dan tetap sama setelah reload |
| Console | **0 error** |

## 12. Kompatibilitas save
- **Migrasi di production sungguhan.** Dalam profil uji terisolasi, request ke origin play.lifetopiaworld.io sementara dijawab oleh build M3.7 lokal (`M3-07-20261203-2232`, sama dengan production lama). Ini hanya routing Playwright di profil uji itu, tidak menyentuh server atau pemain.
  - M3.7 menulis save #2 (`0e66b0e4`): 100 koin, benih 2, satu petak dicangkul dan ditanam.
  - Routing dilepas, lalu **production v0.3.8 yang live** memuatnya: "Save loaded (write #2)", semua field sama.
  - Siram → tersimpan. Reload → "Save loaded (write #4)". Tidak ada "rejected" atau "No usable save". 0 error.
- **SAVE-4 pada verified build** (lokal): final → M3.7 → final (#30 → #35) LULUS dua arah, reward tidak dibayar ulang.
- Save schema tidak diubah (`SaveData.CurrentVersion = 1`). Tidak ada save pemain yang dihapus atau diubah.

## 13. Status lisensi audio
- 44/44 **CLEARED** (`Tools/AudioLicenseRegister.json`, `Documentation/AUDIO-LICENSES.md`):
  - 40 SFX, UI dan ambience: sintesis prosedural asli.
  - 4 BGM: komposisi asli Sunset Lullaby yang dirender dengan GeneralUser GS 2.0.3 (License v2.0). Lisensi ini mengizinkan musik komersial dan **tidak mewajibkan atribusi**.
- Kredit yang disarankan, "Instruments: GeneralUser GS by S. Christian Collins", ada di dokumen dan `version.json`.
- Batasan dari penulis: asal tiap sampel tidak bisa dijamin 100 %.
- BGM TimGM6mb tidak ada di build (0 hash). Soundfont tidak ada di GitHub maupun build.

## 14. Instruksi rollback (hanya dengan persetujuan founder)
1. **Dashboard (instan, disarankan):** Cloudflare Dashboard → Workers & Pages → `lifetopia-play` → Deployments → deployment Production **`853aa120`** (M3.7) → `⋯` → *Rollback to this deployment*. Alternatif lebih lama: `a063dbd4` (M3.6).
2. **Deploy ulang build lama:** `.\Tools\Deploy-Web.ps1 -Production -SkipBuild -BuildPath "Builds/Web/M3-07-20261203-2232" -ArtworkApproved`.
   - Build ini dibuat sebelum sistem audio, jadi audio guard mengizinkannya.
   - Konfirmasi nama proyek tetap diminta.
3. Setelah rollback, jalankan `.\Tools\Verify-WebBuild.ps1 -Url https://play.lifetopiaworld.io` dan periksa `version.json`.
4. **Save aman dua arah.** M3.7 memuat save yang ditulis v0.3.8 tanpa kehilangan data (SAVE-4). Pemain cukup menutup lalu membuka ulang tab.

Folder build rollback tetap disimpan dan **jangan dihapus**: `Builds/Web/M3-07-20261203-2232`, `Builds/Web/M3-06-20261202-1332`, dan juga `Builds/Web/M3-08-C-20261207-1519-v`.

## 15. Backlog tersisa (nonkritis, tetap terbuka)
- **G-1**: iOS Safari, Silent Mode HP, Firefox, dan pengukuran perangkat numerik (model, FPS, memori, waktu muat).
- **T-85**: hari baru belum diuji di browser.
- **T-58**: kalibrasi `table_west`.
- **T-77**: pose aksi masih cut-out.
- **T-2**: `Web.asset` berubah di setiap build.
- Layar Credits di dalam game (fitur baru; tidak diwajibkan lisensi).
- Escape tidak membuka Menu (hanya pengamatan).
- Item art P1 (A-1 … A-6) dan item teknis P1 lain di `BACKLOG.md`. Semuanya peningkatan, bukan bug yang memblokir rilis.
- Tidak ada bug P0.

## 16. Status milestone
| Milestone | Status |
|---|---|
| M0 – M3.7 | Selesai (lihat `DEVELOPMENT-ROADMAP.md`) |
| M3.8-D, M3.8-A, M3.8-B | Ditutup 04, 05 dan 06-12-2026 |
| M3.8-C Audio System | **Ditutup resmi 07-12-2026** |
| M3.8 Final QA & Production Release | **Ditutup resmi 07-12-2026**: rilis production `655e0af6` |
| **M0 – M3.8** | **Selesai** |

## 17. Milestone berikutnya
**M4 Playable Vertical Slice**: loop 5–8 menit di desa tropis, dibuktikan dengan tes browser end-to-end (`DEVELOPMENT-ROADMAP.md`). **Belum dimulai.** Implementasi menunggu ruang lingkup dan persetujuan founder.
