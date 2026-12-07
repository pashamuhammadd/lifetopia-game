# M3.8 Final QA & Release — Readiness

Tanggal: **7 Desember 2026**. Dokumen ini adalah **rencana** (diperbarui 07-12-2026 sore: G3 render tersedia, SAVE-4 lulus, pengaman audio deploy). Tidak ada deployment. Laporan dalam bahasa Indonesia; UI game bahasa Inggris.

## 1. Posisi saat ini
| Item | Status |
|---|---|
| M3.8-D Optimization & QA Foundation | Ditutup 04-12-2026 (16/16), commit `4a61d53` / `abcf23b` |
| M3.8-A Visual & UI Polish | Ditutup 05-12-2026 (20/20), commit `d128735` |
| M3.8-B Character & Gameplay Animation | Ditutup 06-12-2026 (42/42), commit `81bee7d` + docs `b5eb032` |
| M3.8-C Audio System | **Diterima founder 07-12-2026**: Audio Asset Acceptance v03 **5/5**, In-game **22/22**. **Belum commit/push.** Build acceptance `M3-8-C-20261207-0147` (Local, 16,35 MiB, dirty) / `M3-8-C-20261207-0139` (Public, 7,02 MiB) |
| Production | `853aa120`, build `M3-07-20261203-2232` (v0.3.7). Tidak diubah |
| Rollback target production | `a063dbd4` (M3.6 + favicon, build `M3-06-20261202-1332`, folder build masih ada) |
| Preview terakhir | `0508ace8` (M3.8-B verified, `M3-08-B-20261206-2211-v`) |
| Batas ukuran | Local `Build/` ≤ **19 MiB** (sementara, keputusan founder 07-12-2026); Cloudflare Pages: ≤ 25 MiB per file, ≤ 20.000 file |

## 2. Gerbang masuk (harus terpenuhi sebelum Final QA dimulai)
| # | Gerbang | Status 07-12-2026 |
|---|---|---|
| G1 | M3.8-C di-review founder lalu di-commit (stage eksplisit, tanpa `Web.asset`, WAV, cue set lokal, screenshot) | Menunggu izin commit |
| G2 | Verified build Local + Public dari commit bersih (`dirty:false`) | Setelah G1 |
| G3 | **Lisensi BGM (T-82)**: (a) render GeneralUser GS 2.0.3 diterima founder lalu menggantikan BGM aktif, **atau** (b) founder menerima risiko TimGM6mb secara tertulis, **atau** (c) rilis tanpa BGM (perlu keputusan + perubahan cue set) | **Selesai 07-12-2026** — founder GeneralUser GS Audio Acceptance 4/4; BGM aktif diganti render GeneralUser GS 2.0.3; 44/44 CLEARED (`AUDIO-LICENSES.md`) |
| G4 | Persetujuan deploy Preview terpisah dari founder (build spesifik, `-ArtworkApproved` hanya untuk artwork) | Belum diminta |
| G5 | Tidak ada bug P0/P1 terbuka | Tidak ada yang tercatat |

Tanpa G3, build yang berisi BGM saat ini **tidak boleh** ke Cloudflare (Preview maupun production). Sejak 07-12-2026 ini **dipaksa oleh `Deploy-Web.ps1`**: build beraudio ditolak kecuali semua file CLEARED di `Tools/AudioLicenseRegister.json` dan `-AudioApproved <fingerprint>` cocok (laporan M3.8-C §18).

## 3. Lingkungan uji
| Lingkungan | Dipakai untuk | Catatan |
|---|---|---|
| Unity Editor + MCP | EditMode (315), PlayMode (30) | Editor ditutup sebelum build |
| Build lokal + `Tools/Web/serve_build.py` | E2E Playwright, smoke | Hanya `127.0.0.1` |
| Cloudflare Preview (setelah G3/G4) | Founder: desktop + HP nyata | Satu deploy per persetujuan |
| HP nyata | Android Chrome, iOS Safari | **Hanya founder**; Claude tidak mengklaim hasil HP |
| Desktop | Chrome, Edge, Firefox, Safari macOS (bila ada) | Firefox/Safari belum pernah diuji di M3.8 |

## 4. Matriks Final QA
Kolom "Otomatis" = bukti yang sudah ada dan akan dijalankan ulang di verified build. "Manual founder" = cek di Preview/HP.

### 4.1 Core gameplay & sesi
| ID | Cek | Otomatis | Manual founder |
|---|---|---|---|
| CORE-1 | Game termuat, label versi benar, `version.json` schema 2 cocok dengan build | `Verify-WebBuild.ps1` | Label versi di pojok |
| CORE-2 | Gerak keyboard (WASD/panah) + joystick, kamera 6,05, batas dunia | PlayMode Bag/Market lock | Desktop + HP |
| CORE-3 | Interact (E / tombol), prompt muncul di NPC, papan, plot, pintu | E2E `new-game-flow.js`, `m38b-actions-flow.js` | Ya |
| CORE-4 | Fokus/tab tersembunyi: jam berhenti, input dilepas, audio diam | E2E fokus (fishing) | Ganti tab di HP |
| CORE-5 | Loop 5–8 menit tanpa error console | Gabungan E2E (0 error) | Main bebas 10 menit |

### 4.2 Inventory & hotbar
| ID | Cek | Otomatis | Manual |
|---|---|---|---|
| INV-1 | 12 slot, hotbar 5, pilih 1–5 / tap, drag antar slot | EditMode inventory | Drag di HP |
| INV-2 | Starter kit sekali saja; restock hotbar setelah beli | PlayMode `NewGame_GrantsStarterKitOnce…` | — |
| INV-3 | Tas penuh → pesan, tidak hilang barang | EditMode market | Ya |

### 4.3 Day/night
| ID | Cek | Otomatis | Manual |
|---|---|---|---|
| TIME-1 | 60 s nyata = 1 jam game; periode Morning/Daytime/Sunset/Night | EditMode clock | Tunggu sampai 19:00 |
| TIME-2 | Jam berhenti saat modal/tab tersembunyi | PlayMode `Bag_And_Market_LockMovementAndPauseTime…` | Ya |
| TIME-3 | Malam: palet gelap terbaca, musik Sunset Lullaby + serangga | EditMode prioritas musik | **Belum pernah E2E browser** → founder |

### 4.4 Farming
| ID | Cek | Otomatis | Manual |
|---|---|---|---|
| FARM-1 | 6 plot: cangkul → tanam → siram → tumbuh → panen | EditMode farming, PlayMode `FarmPlot_…SurvivesReload` | Ya |
| FARM-2 | Pose menghadap plot dari 4 sisi, satu transaksi per aksi | PlayMode `FarmPose_FacesThePlotWorked…`, E2E `m38b-farm-sides.js` | — |
| FARM-3 | Bunyi di frame kontak, VFX tanah/air/panen | E2E `m38c-gameplay-audio.js` (till) | Dengar 4 aksi |

### 4.5 Fishing
| ID | Cek | Otomatis | Manual |
|---|---|---|---|
| FISH-1 | Cast → bite → timing → catch/fail/cancel; ikan +1 sekali | PlayMode `Fishing_CatchPaysOnce…`, E2E `m38b-fishing-flow.js` | Ya |
| FISH-2 | Reel loop berhenti di semua jalan keluar | PlayMode `FishingReelLoop_StopsOnEveryExit`, E2E | Ganti tab saat reel |
| FISH-3 | Pose menghadap bobber (kanan), tali dari ujung joran | PlayMode `Fishing_FacesTheBobber…` | Ya |
| FISH-4 | Tes flaky `Fishing_CancelAndDisable_ReturnToIdle` (batas 2 s) | Jalankan PlayMode 3× | — |

### 4.6 Market & ekonomi
| ID | Cek | Otomatis | Manual |
|---|---|---|---|
| ECO-1 | Beli/jual atomik: coin dan barang berubah sekali; ditolak bila coin kurang / tas penuh | EditMode market (atomik), E2E `m38c-market-house-audio.js` (beli 100 → 90) | Ya |
| ECO-2 | Burst/double submit (5× cepat) = 1 transaksi | E2E M3.8-B (5× E → 1) | Tap cepat di HP |
| ECO-3 | Harga dan reward tidak berubah dari M3.7 (tanpa perubahan ekonomi) | Diff data market vs `b5eb032` | — |
| ECO-4 | Jual di browser (butuh barang) | Belum E2E browser (T-85) | Founder: panen/ikan lalu jual |

### 4.7 Housing
| ID | Cek | Otomatis | Manual |
|---|---|---|---|
| HOME-1 | Masuk/keluar rumah (additive), input terbuka lagi | PlayMode `House_EnterAndExit…`, E2E masuk rumah | Keluar rumah di browser (T-85) |
| HOME-2 | Decorating: taruh/putar/simpan, tersimpan setelah reload | PlayMode `FurniturePlacement_PersistsAfterReload` | Ya (belum E2E browser) |
| HOME-3 | Kamera interior adaptif di 5 ukuran | E2E responsif M3.8-B | HP |

### 4.8 NPC & dialog
| ID | Cek | Otomatis | Manual |
|---|---|---|---|
| NPC-1 | Rio (market), Maya, Kai: dialog + portrait, idle breathing | E2E `m38b-actions-flow.js`, `m38c-gameplay-audio.js` (Maya) | Kai di dermaga |
| NPC-2 | Pitch suara per NPC, `UiDialogNext` per baris | EditMode pitch | Dengar |

### 4.9 Quest
| ID | Cek | Otomatis | Manual |
|---|---|---|---|
| QUEST-1 | Island Starter 8 langkah, reward 50 coin **sekali**, tidak dibayar ulang setelah reload | PlayMode `TutorialQuest_RealSystems_PaysRewardOnce…` | Selesaikan quest penuh |
| QUEST-2 | Tracker, collapse, progress bar; bunyi step/complete/reward tidak dobel | PlayMode `Events_OneCuePerEvent…` | Ya |

### 4.10 Local save & migrasi
| ID | Cek | Otomatis | Manual |
|---|---|---|---|
| SAVE-1 | Auto-save, main + backup, backup dipakai bila main rusak, save tak terbaca → game baru + salinan rusak | PlayMode Save* (6 tes) | — |
| SAVE-2 | **Migrasi**: save M3.7 (production) → M3.8 terbaca, checksum valid, ditulis ulang | PlayMode `M37BrowserSave_*`, E2E `save-compat-1-capture.js` → `save-compat-2-load.js` | Founder: main di production dulu, lalu buka Preview di browser yang sama |
| SAVE-3 | Save M3.8-D / A / B → M3.8 final | E2E save-compat (pernah 4/4 di M3.8-B) | — |
| SAVE-4 | **Rollback compatibility**: save yang ditulis M3.8 dibuka lagi oleh M3.7 (bila production di-rollback) | **LULUS 07-12-2026** dua arah (M3.8-C → M3.7 → M3.8-C): semua field sama, checksum valid, reward quest tidak dibayar ulang, 0 error (laporan M3.8-C §17; `Tools/E2E/save4-*.js`). Ulangi pada build final | — |
| SAVE-5 | Save schema tetap `version 1`; preferensi audio terpisah (`lifetopia.settings.audio`), New Game tidak menghapusnya | EditMode audio + PlayMode | — |

### 4.11 Animation & VFX
| ID | Cek | Otomatis | Manual |
|---|---|---|---|
| ANIM-1 | Walk/idle 4 arah, pose aksi, VFX pooled | PlayMode ActionAnimation (5 tes) | Lihat di HP (FPS) |
| ANIM-2 | Y-sort pemain vs NPC/props | Screenshot E2E | Ya |

### 4.12 Audio & Settings
| ID | Cek | Otomatis | Manual |
|---|---|---|---|
| AUD-1 | Unlock setelah input pertama, 0 bunyi sebelumnya | E2E `m38c-audio-unlock.js` | HP: tap pertama |
| AUD-2 | Prioritas musik + crossfade, tanpa restart di menu | PlayMode + E2E | Termasuk malam |
| AUD-3 | Settings: slider, Mute, Reset, Back, persist, New Game | E2E `m38c-settings-flow.js` | HP sentuh |
| AUD-4 | Normalize off 44/44, kualitas loop 0,1 / SFX 0,6, BGM stereo / lain mono | Audit Editor (script) | — |
| AUD-5 | **iOS Silent Mode**, lock screen, Bluetooth headset | — | **Founder HP nyata** |
| AUD-6 | BGM final sesuai G3 (TimGM6mb vs GeneralUser) | SHA-256 WAV vs paket yang diterima | Dengar A/B |
| AUD-7 | Jeda loop AAC ±10 ms (diterima, T-83) | — | Tidak diblokir |

### 4.13 Desktop & mobile compatibility
| ID | Cek | Otomatis | Manual |
|---|---|---|---|
| COMP-1 | Ukuran viewport seperti M3.8-B (1280×720, 1920×1080, 1366×768, 844×390 sentuh, 667×375 sentuh, 390×844 portrait): UI tidak terpotong, 0 error | E2E responsif (M3.8-B) | — |
| COMP-2 | Touch target ≥ 44 CSS px, safe area/notch, overlay rotate portrait | EditMode touch, emulasi | HP |
| COMP-3 | Chrome Android, Safari iOS (rilis terbaru) | — | Founder |
| COMP-4 | Firefox + Edge desktop | Belum pernah | Smoke 5 menit |

### 4.14 Performa, memori, loading
| ID | Cek | Metode | Catatan |
|---|---|---|---|
| PERF-1 | Ukuran `Build/` Local ≤ 19 MiB, Public dicatat | Output `Build-Web.ps1` | Acceptance M3.8-C: 16,35 / 7,02 MiB |
| PERF-2 | Waktu load (cold, cache kosong) | `perf-load-fps.js` di laptop yang sama, M3.8-B vs M3.8 final, dua kali bergantian | Headless di laptop ini tidak mewakili angka absolut (07-12-2026: ±7 s / ±26 FPS untuk **kedua** build) → bandingkan relatif saja |
| PERF-3 | FPS + frame terburuk saat jalan, fishing, malam | `perf-load-fps.js`, `perf-mobile-emulation.js` | Relatif terhadap M3.8-B |
| PERF-4 | Memori: JS heap (±25 MiB terukur), heap WASM | Playwright `performance.memory` + Unity memory | HP nyata: founder catat model + kesan lag |
| PERF-5 | HP nyata: load time, FPS terasa, panas/baterai 10 menit | — | Founder-reported, ditulis apa adanya |

### 4.15 Keamanan & repo publik
| ID | Cek | Metode |
|---|---|---|
| SEC-1 | Scan rahasia repo | `Verify-WebBuild.ps1 -ScanRepo` |
| SEC-2 | GUID scan: file publik tidak merujuk aset lokal | Skrip scan GUID (07-12-2026: 0 dari 742 file vs 647 aset lokal) |
| SEC-3 | Tidak ada PNG/WAV/soundfont/backup/screenshot/cue set lokal/`Web.asset` di stage | `git diff --cached --name-only`, `git check-ignore` |
| SEC-4 | Header `_headers` (Brotli, cache, keamanan) di build | `Verify-WebBuild.ps1` |
| SEC-5 | Build Public: tanpa art/audio asli, jalan diam tanpa error | Smoke Public |
| SEC-6 | Lisensi: font OFL 1.1, audio (G3), art original | Laporan lisensi |
| SEC-7 | Pengaman audio deploy: build final punya catatan `audio` di `version.json`; `Deploy-Web.ps1 -DryRun` menolak audio NOT_CLEARED dan meloloskan hanya fingerprint yang disetujui | `Tools/Tests/Test-AudioDeployGuard.ps1 -BuildPath <build>` (17/17 per 07-12-2026) + dry-run |

## 5. Rencana rilis production (hanya dengan persetujuan founder per langkah)
1. G1–G5 terpenuhi.
2. Build verified Local dari commit bersih (Editor tertutup, satu build) → `Verify-WebBuild.ps1` → E2E lokal penuh (§4).
3. **Preview** (persetujuan terpisah): `Deploy-Web.ps1 -SkipBuild -BuildPath Builds/Web/<build> -ArtworkApproved -AudioApproved <fingerprint audio build itu>` (hanya bila founder menyetujui deploy itu dan G3 selesai; script tetap menolak bila ada audio NOT_CLEARED). Cek production ID tetap `853aa120`.
4. Founder Final QA di Preview (desktop + HP), hasil dicatat apa adanya.
5. **Production** (persetujuan terpisah, build yang sama persis dengan Preview yang diterima): `Deploy-Web.ps1 -Production -SkipBuild -BuildPath …` dengan konfirmasi yang diketik founder. Tidak ada `-ConfirmProduction` atas inisiatif Claude.
6. Setelah deploy: `Verify-WebBuild.ps1 -Url https://play.lifetopiaworld.io`, `version.json` = build baru, smoke 0 error, simpan ID production lama sebagai target rollback.

## 6. Rencana rollback
| Situasi | Tindakan (persetujuan founder) |
|---|---|
| Production M3.8 bermasalah | Dashboard Cloudflare → `lifetopia-play` → Deployments → production `853aa120` (M3.7) → *Rollback to this deployment*. Alternatif: deploy ulang folder `Builds/Web/M3-07-20261203-2232` |
| M3.7 juga bermasalah | Rollback ke `a063dbd4` (build `M3-06-20261202-1332`) |
| Save pemain | Schema tetap `version 1`. SAVE-4 **lulus** 07-12-2026 (save M3.8-C dibuka M3.7 tanpa kehilangan progres dan tanpa reward ganda, lalu kembali ke M3.8-C). Ulangi dengan build final sebelum rilis |
| Setelah rollback | `Verify-WebBuild.ps1 -Url …`, cek `version.json`, minta pemain menutup/membuka tab |

Folder build `M3-07-20261203-2232`, `M3-06-20261202-1332`, `M3-08-B-20261206-2211-v` masih ada di `Builds/Web/` (dicek 07-12-2026); jangan dihapus.

## 7. Risiko yang diketahui
| Risiko | Dampak | Mitigasi |
|---|---|---|
| Hak BGM (T-82) | Rilis tertahan | Render GeneralUser GS 2.0.3 **selesai**; founder memilih setelah A/B. Deploy beraudio NOT_CLEARED diblokir script |
| SAVE-4 baru diuji satu skenario desktop | Kasus lain (mis. save di tengah fishing/dekorasi) belum dicakup | Ulangi `save4-*.js` di build final; kasus tambahan bila founder minta |
| HP nyata belum diukur Claude (G-1, T-84) | Lag/memori di HP murah tidak diketahui | Founder catat model/browser/kesan |
| Tes flaky fishing (2 s) | False fail | Jalankan ulang; jangan ubah tanpa izin |
| Firefox/Safari desktop belum diuji | Bug browser | Smoke COMP-4 |
| `Web.asset` lokal berubah tiap build (T-2) | Bisa tak sengaja ter-stage | Stage eksplisit |
| 3 baris lama di `ASSET-REGISTER.csv` punya jumlah kolom tidak sama (A0-02 ×2: 14, HOUSE01-FURN: 12) | Hanya kerapian data | Rapikan saat commit docs berikutnya bila founder setuju |

## 8. Estimasi urutan kerja Final QA (setelah gerbang)
1. Commit M3.8-C → verified build (±25 menit build + verifikasi).
2. Jalankan ulang otomatis: EditMode, PlayMode (3×), semua E2E di `Tools/E2E/` termasuk SAVE-4 (`save4-*.js`), dan `Tools/Tests/Test-AudioDeployGuard.ps1`.
3. Preview → founder QA desktop + HP (checklist §4 kolom Manual).
4. Laporan `Progress/M3-08-final-qa.md` + keputusan rilis production.

**Tidak termasuk:** fitur baru, redesign, perubahan ekonomi/quest/save schema/kamera/HUD/joystick, M4, `lifetopia-platform`.
