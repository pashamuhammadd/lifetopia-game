# Laporan M3.8-D — Optimization & QA Foundation (Lifetopia World)

Tanggal: 4 Desember 2026
Status: **sudah diimplementasikan, diuji, dan di-deploy ke Cloudflare Preview; menunggu founder acceptance.**
Belum ada commit maupun push. Production tidak disentuh.

Laporan teknis lengkap (bahasa Inggris): `Documentation/Progress/M3-08-D-optimization.md`.

---

## Untuk acceptance test founder
- **Preview:** https://925d945c.lifetopia-play.pages.dev (alias: https://preview.lifetopia-play.pages.dev)
- **Deployment ID:** `925d945c-bce5-4ade-b52e-e645f14ce0b3`
- **Build ID:** `M3-08-D-20261204-0122` (v0.3.8, art asli, source `5c21887` dengan perubahan lokal yang belum di-commit)
- **Production tetap** `853aa120` (M3.7, build `M3-07-20261203-2232`). Ini dicek dua kali: oleh script deploy dan lewat `version.json`.

---

## 1. Perubahan teknis

Pengaturan yang diubah hanya ada di build profile Web (`Web.asset`, file lokal):

| Pengaturan | Sebelum | Sesudah |
|---|---|---|
| IL2CPP code generation | Optimize Speed | **Optimize Size** |
| Managed stripping | Minimal | **High** |
| Code optimization | Runtime Speed | **Disk Size** (tanpa LTO) |
| Logo splash Unity | tetap ikut terbawa 2,7 MB | dihapus |

- **IL2CPP** mengubah kode C# menjadi WebAssembly. Mode "Optimize Size" menghasilkan file `.wasm` yang lebih kecil.
- **Managed stripping High** membuang kode C# yang tidak pernah dipakai game.
- Splash Unity sebenarnya sudah dimatikan, tetapi gambar logonya masih ikut masuk build. Sekarang tidak lagi.

Sengaja tidak diubah: exception support (ExplicitlyThrown), wasm2023 (off), pengaturan memori, quality.

### Tekstur (190 PNG) tidak diubah, berdasarkan pengukuran

| Format | Ukuran (Brotli) | Error warna RGB (median / maks) | Error alpha maks |
|---|---|---|---|
| RGBA32 (sekarang) | 2,03 MiB | 0 / 0 | 0 |
| DXT5 | 0,57 MiB | 7,9 / 19 | 18 |
| ASTC 4×4 | 0,90 MiB | 3,8 / 10,5 | 130 |
| ASTC 6×6 | 0,46 MiB | 8,5 / 21 | 218 |
| ETC2 | 0,62 MiB | 7,2 / 17 | 25 |

- **Kompresi tekstur:** paling banyak hanya menghemat ~1,5 MiB. Tepi lembut dan transparansi gambar chibi jadi rusak, dan satu format saja membuat platform lain (desktop atau HP) harus mendekompresi secara software. Opsi build ganda DXT+ASTC dicatat untuk nanti (T-67).
- **Sprite Atlas:** memakai ±18 MiB memori GPU dibanding ±7,9 MiB tanpa atlas, padahal hanya mengurangi 3 batch (33 → 30). Atlas sudah dihapus lagi.
- PPU, pivot, Y-sorting, collider, sambungan tile, animasi, gameplay, ekonomi, dan scene semuanya tidak diubah.

### Traceability
- `version.json` sekarang memakai **schema 2**. Isinya:
  - SHA lengkap dan branch;
  - status `dirty` yang jujur, beserta daftar file yang belum di-commit;
  - sidik jari Web.asset lokal dan art lokal, dicatat terpisah;
  - pengaturan build.
- Snapshot ini diambil sebelum Unity mulai build. Jika source berubah selama build, `dirty` otomatis menjadi true.
- Catatan deploy (Cloudflare dan `deploy-history.csv`) sekarang memakai commit dan status dirty dari build itu sendiri.
- Label di pojok kanan bawah sekarang tertulis "Playtest Build v0.3.8 · M3.8-D · … · 5c21887+local". Sebelumnya selalu tertulis "Development Build", walaupun build-nya Release.
- **Temuan audit:** `version.json` production M3.7 mencatat commit `6ba57a5` dirty. Kode di dalamnya sama dengan `e1ef1e1`, karena build dibuat sebelum commit. Masalah ini sudah diperbaiki untuk build berikutnya.

---

## 2. Ukuran build, sebelum dan sesudah (folder `Build/`)

| | Sebelum | Sesudah | Selisih |
|---|---|---|---|
| **Local** (art asli) | 10,49 MiB | **8,12 MiB** | −22,5 % |
| — wasm | 7,37 MB | 5,33 MB | −27,6 % |
| — data | 3,53 MB | 3,08 MB | −12,6 % |
| **Public** (placeholder) | 8,83 MiB (build M3.6) | **6,47 MiB** | −26,7 % |

Target 8–9 MiB tercapai.

---

## 3. Hasil tes (semua benar-benar dijalankan)
- **EditMode:** 246/246, sebelum dan sesudah perubahan.
- **PlayMode (assembly baru `Lifetopia.Tests.PlayMode`):** 12/12. Cakupannya:
  - save/restore, pemulihan dari backup, dan save rusak;
  - koin dan inventory, persistensi farm, transisi rumah, persistensi furnitur;
  - quest lengkap dengan hadiah 50 koin yang hanya dibayar sekali;
  - New Game dan input lock;
  - file save asli M3.7.
- **E2E di browser:**
  - **Kompatibilitas save M3.7 → M3.8-D:** lolos. Save M3.7 dimuat, hotbar dan koin tetap, lalu ditulis ulang dengan benar. Tes ini memakai browser terpisah di origin uji, bukan save founder.
  - **New Game lewat klik nyata (Menu → New Game → Delete & Restart):** lolos. Setelah reload halaman, save baru juga dimuat dengan benar.
- **Build Public:** tidak ada art lokal di dalamnya, dan smoke test berjalan dengan 0 error.
- **Belum dites:** HP nyata (Android/iOS), gamepad, Safari, Firefox.

---

## 4. Performa yang diukur
Diukur di laptop ini: Chromium, Intel UHD, localhost, 1280×720, rata-rata 3 run.

| | Sebelum (M3.7) | Sesudah (M3.8-D) |
|---|---|---|
| Waktu load (median) | 1140 ms | **984 ms** |
| FPS diam / berjalan | 60 / 60 | **60 / 60** |
| Error | 0 | 0 |

Lewat internet: production 5,1 s dan preview 4,3 s, keduanya 60 FPS.

**Emulasi HP (bukan HP sungguhan):** pengaturannya CPU ×4, ±4 Mbit/s, 844×390. Hasilnya load 26,8 s → 20,9 s, ±40 FPS. FPS dan memori di HP nyata serta iOS **belum diukur**.

---

## 5. Perbandingan visual
Screenshot production M3.7 dan preview M3.8-D di viewport dan titik spawn yang sama terlihat identik; yang berbeda hanya label build. Semua screenshot ada di `Documentation/Progress/M3-08-D-screenshots-local/`. Folder ini hanya lokal dan tidak ikut ke Git.

---

## 6. Yang perlu founder ketahui
- **Unity CLI sekarang versi 1.3.0.** Paket Windows-nya ter-update otomatis pada 03-12-2026 pukul 22:11, bukan oleh Claude. Founder minta tetap di 1.2.0, jadi perlu keputusan: biarkan, atau di-rollback dan auto-update Windows dimatikan (T-71).
- Semua build di milestone ini berstatus `dirty` karena belum di-commit. Build final harus dibuat ulang dari commit yang sudah disetujui.
- Saat commit nanti, versi publik `Web.asset` harus diberi 4 baris optimasi lewat metode hash-object. File lokalnya tidak boleh di-stage.
- **Risiko stripping High:** fitur baru yang memakai reflection bisa rusak. Karena itu tes E2E save dan UI perlu dijalankan ulang setiap milestone (T-70).
- Posisi klik di tes E2E terikat pada layout menu 1280×720. Perlu diperbarui setelah perubahan UI di M3.8-A (T-72).

---

## 7. File yang berubah (belum di-commit)
- **Diubah:** `index.html` (template Web), `Tools/Build-Web.ps1`, `Tools/Deploy-Web.ps1`, `Tools/LifetopiaWeb.psm1`, `Tools/WebDeploy.config.psd1`, dan dokumentasi (roadmap, backlog, decisions, handover).
- **Baru:**
  - `Assets/_Lifetopia/Tests/PlayMode/` (4 file C#/asmdef + fixture save M3.7);
  - `Tools/E2E/` (5 script Playwright);
  - `Tools/Web/serve_build.py` (server uji lokal);
  - `CHANGELOG.md` dan laporan M3.8-D.
- **Hanya lokal (tidak pernah ke GitHub):** `Web.asset`, screenshot, dan backup di `../lifetopia-m3-8-d-backup-20261204/`.
- **Scan keamanan:** 559 file, tidak ada secret. Tidak ada file publik yang merujuk GUID aset lokal (0 referensi).

---

## 8. Struktur resmi M3.8
1. **M3.8-D Optimization & QA Foundation** (selesai, menunggu acceptance)
2. **M3.8-A Visual & UI Polish** (TextMeshPro disetujui)
3. **M3.8-B Character & Gameplay Animation** (termasuk Maya dan Kai)
4. **M3.8-C Audio System**
5. **M3.8 Final QA & Release** (setelah A, B, C)

## Rekomendasi berikutnya
1. Founder melakukan acceptance test di Preview.
2. Claude menyiapkan commit untuk direview: stage eksplisit, tanpa PNG, screenshot, atau build.
3. Setelah commit disetujui, build Local dibuat ulang dari commit tersebut.
4. M3.8-A baru dimulai atas instruksi founder.

M3.8-A, B, C, dan M4 belum dimulai.
