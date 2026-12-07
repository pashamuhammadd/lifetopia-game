# M3.8 Final QA otomatis — Laporan (07-12-2026)

Status: **Final QA otomatis selesai pada verified build dari commit `cb5d046`. Semua tes yang dijalankan LULUS. Preview sudah di-deploy dan terverifikasi (07-12-2026, §14).** Production tetap M3.7 `853aa120`. Menunggu Final Founder Acceptance (desktop + HP nyata) dan persetujuan Production Release yang terpisah.
Rencana: `M3-08-final-qa-readiness.md`. Laporan audio: `M3-08-C-audio-system.md`. Lisensi: `../AUDIO-LICENSES.md`.

Aturan laporan ini: hanya yang **benar-benar dijalankan** yang ditandai LULUS. Yang tidak dijalankan ditulis "tidak diuji" beserta alasannya. Semua tes browser memakai profil Playwright terisolasi di `http://127.0.0.1:8765`. Save asli founder tidak disentuh.

## 1. Commit dan push
| | |
|---|---|
| Commit | `cb5d046` feat(m3.8-c): audio system, cleared GeneralUser GS BGM, audio deploy guard |
| Push | `b5eb032..cb5d046 main -> main`. Setelah push, HEAD = `origin/main` = `cb5d046` |
| Staging | Eksplisit, per path. Ada 76 file. `Web.asset` tidak di-stage, dan `git add -A` tidak dipakai |
| Audit sebelum commit | Hasil di bawah ini |

| Audit | Hasil |
|---|---|
| Secret scan (`Verify-WebBuild.ps1 -ScanRepo`) | 742 file dipindai, 0 temuan |
| GUID scan | 0 referensi dari file publik ke aset lokal |
| Path terlarang di staging | Tidak ada `.wav`, `.mp3`, `.ogg`, `.png`, `.sf2`, `.zip`, `.mid`, `Web.asset`, `GameplayPrototype`, `LocalAudio`, `LocalArt` atau screenshot |
| Aset lokal | `Audio/`, `Data/LocalAudio/` (AudioCueSet lokal), `GameplayPrototype.unity`, `UiSkinPack02` dan folder screenshot tetap di-exclude |

## 2. Lisensi dan sumber audio
- 44 file runtime, semuanya **CLEARED**: 0 NOT_CLEARED dan 0 tidak dikenal. SHA-256 dan path cocok dengan `Tools/AudioLicenseRegister.json`.
- **40 SFX, UI dan ambience**: sintesis prosedural asli (paket `lifetopia-audio-assets-01`, `LICENSE-SOURCE.txt`).
- **4 BGM**: render FluidSynth 2.6.3 dengan **GeneralUser GS 2.0.3** (S. Christian Collins, License v2.0). Lisensi ini mengizinkan musik komersial, dengan satu batasan: asal tiap sampel tidak bisa dijamin 100 % oleh penulisnya. Detailnya di `AUDIO-LICENSES.md`.
  - Founder menerimanya: GeneralUser GS Audio Acceptance 4/4.
  - Kredit "Instruments: GeneralUser GS by S. Christian Collins" ada di dokumen dan `version.json` (`audio.credits`).
- **BGM TimGM6mb sudah tidak dipakai.** Hash-nya tercatat NOT_CLEARED/retired, dan tidak ada di proyek maupun di build.
  - Backup ada di `../lifetopia-m3-8-c-bgm-timgm6mb-backup-20261207/`.
- **Soundfont tidak masuk GitHub maupun Web build.** Build Local hanya berisi WAV runtime (di dalam `data.br`).
- `.meta` keempat BGM identik byte-per-byte dengan sebelum penggantian, jadi GUID dan pengaturan import tidak berubah:
  - Normalize 0.
  - Stereo (forceToMono 0).
  - Compressed In Memory, quality 0,1.

## 3. Verified build
Kedua build dibuat dengan `Tools/Build-Web.ps1`, satu per satu, dengan Editor tertutup. Low-memory protection tidak di-bypass (RAM bebas sebelum build: 2,08 GB).

| | Local | Public |
|---|---|---|
| Build ID | `M3-08-C-20261207-1519-v` | `M3-08-C-public-20261207-1521-v` |
| `version.json` | schema 2, v0.3.8, M3.8-C, `local-art`, Release, commit `cb5d046`, **dirty: false** | schema 2, `public-placeholder`, commit `cb5d046`, **dirty: false** |
| Local content fingerprint | 1168 file, `e4ac735cc181fc14378502b243d0975f982e79ad932e955249ddc94e9a316a8d` | — |
| Audio | 44 file, fingerprint di §4, credits GeneralUser GS | `present: false` |
| Profil build | IL2CPP OptimizeSize, Managed Stripping High, code DiskSize, Brotli | sama |
| Ukuran total | **16,34 MiB** | 7,02 MiB |
| `Build/` | **16,18 MiB** (batas 19 MiB) | 6,87 MiB |
| `.wasm.br` / `.data.br` | 5.484.432 / 11.377.097 byte | 5.484.432 / 1.622.335 byte |
| Lama build Unity | 2 menit 06 detik (RAM bebas terendah 0,73 GB) | sekitar 2 menit |
| `Verify-WebBuild.ps1` | LULUS | LULUS |

## 4. Fingerprint audio (Local)
`eae4614a29703c48ab94f47d13b0a91841e559b6ccf8e8fe71ecda2cccbb5f24`

Ini SHA-256 dari baris-baris `"sha256  path"` yang diurutkan, untuk 44 file. Hasil yang sama muncul dari manifest source, `version.json` build, `Test-AudioDeployGuard.ps1` dan dry-run deploy.

## 5. Tes otomatis Unity
| Tes | Cara | Hasil |
|---|---|---|
| EditMode | `unity test --mode EditMode`, batch, Editor tertutup, setelah reimport WAV baru | **315/315 lulus** |
| PlayMode | `unity test --mode PlayMode`, tiga kali berurutan | **30/30, 30/30, 30/30** (33,1 s, 30,3 s, 30,3 s). 0 gagal, tidak ada tes yang flaky |
| Deployment Guard | `Tools/Tests/Test-AudioDeployGuard.ps1 -BuildPath …` (4 build nyata) | **17/17 lulus**. Untuk build nyata tanpa persetujuan, hasilnya: Local final DITOLAK (butuh `-AudioApproved`), Public DIIZINKAN, M3.7 DIIZINKAN (sebelum ada sistem audio), `0147` DITOLAK (tidak ada catatan audio) |
| Sintaks script PowerShell | Parser untuk Build, Deploy, modul dan tes | 0 error |

## 6. E2E browser (build Local final, Chromium Playwright 1280×720 kecuali disebut lain)
| Area | Skrip | Hasil |
|---|---|---|
| Farming 4 arah | `m38b-farm-sides.js` | **LULUS**. 4 petak dicangkul, 1 benih ditanam, 0 error. Pose menghadap petak (diperiksa di screenshot) |
| Fishing: sukses, gagal, batal | `m38b-fishing-flow.js` | **LULUS**. Batal: 0 ikan. Sukses: +1 Reef Fish. Gagal: tidak bertambah. 0 error |
| Fishing: focus loss | `m38c-gameplay-audio.js` | **LULUS**. Reel loop berhenti. Jumlah sumber audio aktif tidak naik (3 → 2). Tidak ada cue saat fokus hilang |
| Market: beli | alur quest (§6a), `m38c-market-house-audio.js` | **LULUS**. 100 → 90 (benih) dan −25 (stool), masing-masing tepat satu `MarketBuy` |
| Market: jual | alur quest (§6a) | **LULUS**. Buah dijual +18, satu `MarketSell`. Jika tidak ada barang, tombol nonaktif dan tidak ada bunyi |
| Housing: masuk dan keluar | alur quest, `m38c-market-house-audio.js` | **LULUS**. Masuk: DoorOpen, BgmHome, AmbHomeInterior, DoorClose. Keluar: kembali ke BgmVillageDay |
| Housing: taruh | alur quest | **LULUS**. "Looks good!" → Place → `HousePlace`. Tersimpan di save |
| Housing: putar | alur quest | **LULUS**. Bed north ↔ west, dua kali `HouseRotate`. Stool dan meja menolak dengan "This item cannot be rotated yet." + `UiError`. **Ini sesuai desain** (DECISIONS: hanya bed yang bisa diputar) |
| Housing: simpan | alur quest | **LULUS**. `HouseStore`, dan stool kembali ke tas (×1 di save) |
| Dialog NPC | `m38b-actions-flow.js`, `m38c-gameplay-audio.js` | **LULUS**. Dialog Maya tampil (screenshot), cue `NpcTalk` dan `UiDialogNext` |
| Quest selesai dan reward | alur quest (§6a) | **LULUS**. 8/8 langkah, setiap langkah satu `QuestStep`. Pesan "Quest complete! +50 coins", 93 → **143**. Satu kali `Reward` dan `QuestComplete`. Save: `rewardClaimed=true` |
| Siang → malam dan BGM malam | `m38-final-night-start.js` + `m38-final-night-check.js` | **LULUS**. Game baru 08:00. Pada detik ke-662 (jam 19:00, menit 1140): `BgmNight` dan `AmbNightInsects`, masing-masing sekali. HUD menampilkan "Night". 0 error |
| Audio unlock dan loop | `m38c-audio-unlock.js` | **LULUS**. 0 sumber audio sebelum input pertama. Setelah klik: musik dan ambience mulai. Loop BGM 77,76 s stereo 48 kHz, seam 0,0012. Ambience 48,0 s seam 0 |
| Pijakan dan BGM pantai | `m38c-gameplay-audio.js` | **LULUS**. Bunyi pijakan grass, sand dan wood sesuai permukaan. Di dermaga: BgmBeachDay dan AmbBeachWaves |
| Audio Settings dan persistensi | `m38c-settings-flow.js` | **LULUS**. Music 23 % dan Mute tersimpan, tetap ada setelah reload, unmute berfungsi. Reset kembali ke 65/45/80. Ambience 17 % tetap ada setelah New Game. Escape kembali ke Menu |
| New Game | `new-game-flow.js` | **LULUS**. Save baru dengan saveCount 1, backup dihapus, reload memuat save baru |
| Kompatibilitas save dan SAVE-4 pada build final | `save4-open.js` (§7) | **LULUS dua arah** |
| UI responsif | `m38-final-responsive.js` | **LULUS** di 1920×1080, 1366×768, 1024×768, sentuh 844×390 dan 667×375. Potret 390×844 menampilkan overlay "Please rotate your device" sesuai desain. 0 error. Catatan: Escape tidak membuka Menu dari gameplay (tidak diubah), jadi screenshot "_menu" sama dengan HUD. Menu sendiri sudah diuji lewat tombolnya |
| Keyboard | Semua skrip di atas | **LULUS**. WASD, E, 1–4, B, R, Escape |
| Sentuh di HP (emulasi) | `m38b-mobile-touch.js`, 844×390 DPR 2 | **LULUS**. Joystick + Interact + Cancel memancing: 0 ikan. Joystick + cangkul: 1 petak. **Ini emulasi, bukan HP nyata** |
| Fallback Public | `m38-final-public-smoke.js` (build Public) | **LULUS**. Placeholder (tanpa art asli), `audio.present=false`, 0 buffer audio didekode, jalan dan hotbar berfungsi, 0 error, load 1,19 s |
| Edge | `m38-final-edge-smoke.js` | **LULUS**. Edge 158.0.4370.61 headless dengan profil sementara: load 2,7 s, tidak ada bunyi sebelum input, musik dan ambience mulai, pijakan, cangkul dan dialog Maya berfungsi, 0 error |
| Firefox | — | **Tidak diuji**. Firefox tidak terinstal di laptop, dan Playwright juga tidak punya browser Firefox. Menginstalnya berarti menambah dependensi, jadi tidak dilakukan |

### 6a. Alur quest penuh (satu sesi, input nyata, build final)
Urutannya: bicara ke Rio → cangkul → tanam → siram → tunggu 124 s → panen → jual buah → beli Wooden Stool → pulang → Decorate → pilih stool → taruh → **Quest complete +50**. Setelah itu: putar (stool dan meja ditolak, bed bisa), simpan stool, Done, Exit.

Hasil di save: koin 143, `tutorial_island_starter` step 8 `rewardClaimed=true`, stool ×1 di tas, rumah berisi bed, meja dan stool starter. 0 error. Screenshot ada di `M3-08-final-qa-screenshots-local/q*.png` (lokal).

## 7. SAVE-4 pada build final
Semua langkah memakai profil Playwright yang sama di origin uji (IndexedDB yang sama). Save di profil ini adalah save uji SAVE-4 sebelumnya (#30, dibuat oleh `0147`).

| Langkah | Build | Hasil |
|---|---|---|
| 1 | Final `M3-08-C-20261207-1519-v` | `Save loaded (write #30)`. Semua field sama (133 koin, quest `rewardClaimed`, 4 furnitur, farm, inventory). Menulis #32 `339a2837`. 0 error |
| 2. Rollback | M3.7 `M3-07-20261203-2232` (= production) | `Save loaded (write #32)`. Semua field sama, reward tidak dibayar ulang. Menulis #34 `bdb628e0`. 0 error |
| 3. Maju lagi | Final | `Save loaded (write #34)`. Isi save identik di luar jam dan saveCount. Menulis #35 `2fbc50a2`. 0 error |

Screenshot ada di `Builds/Web/_save4/` (lokal).

## 8. Performa dan memori (lokal, laptop 8 GB, bukan HP nyata)
| Pengukuran | Hasil |
|---|---|
| Desktop Chromium 1280×720, 3 kali cold load (`perf-load-fps.js`) | Load 1,46 / 1,45 / 1,43 s (median **1,45 s**). FPS diam 60,0–60,1, FPS jalan 60,1–60,2. Frame terburuk 16,9–17,6 ms. Transfer build 16,96 MB. GPU Intel UHD (ANGLE D3D11). 0 error |
| Emulasi mobile (`perf-mobile-emulation.js`): CPU 4×, sekitar 4 Mbit/s, 844×390 DPR 3 | Load 40,9 / 43,2 s, FPS diam 23,9 / 26,1. **Emulasi, bukan HP nyata**. Load lambat terutama karena unduhan 17 MB pada 4 Mbit/s |
| Memori | JS heap sekitar 25,5 MiB (stabil setelah 30 s bermain). WASM heap **66,5 MiB** (tidak tumbuh selama sesi) |

Performa di HP nyata (Android Chrome dan iOS Safari) **belum diukur** (G-1 di BACKLOG).

## 9. Scan rahasia dan GUID
- Repo: 742 file, 0 pola rahasia. 0 referensi GUID aset lokal dari file publik.
- Folder build dan staging dry-run hanya berisi favicon template, tanpa WAV, soundfont atau art master.
- File Playwright E2E baru tidak berisi path pengguna, token atau data pribadi.

## 10. Dry-run deploy (build Local final, tidak ada upload)
| Skenario | Hasil |
|---|---|
| Preview, `-ArtworkApproved`, tanpa `-AudioApproved` | **DITOLAK**: "distribution of this exact audio set needs founder approval" |
| Preview, `-ArtworkApproved`, fingerprint salah | **DITOLAK** |
| Preview, `-AudioApproved` benar, tanpa `-ArtworkApproved` | **DITOLAK**: "content is 'local-art'" |
| Preview, `-ArtworkApproved -AudioApproved eae4614a…` | **Lolos semua pengaman**. "Dry run: nothing uploaded" |
| Production dry-run, kedua persetujuan | **Lolos pengaman**. "nothing uploaded" (production sungguhan tetap perlu konfirmasi nama proyek) |
| Build lama `0147` (TimGM6mb, tanpa catatan audio) | **DITOLAK** |
| Public, tanpa flag | Lolos ("Build contains no audio") |

Production saat dry-run: `853aa120-590b-4905-bfd8-5e4ddd800ef3`, tidak berubah. Folder staging tetap lokal di `Builds/Web/_deploy/`.

## 11. Bug yang tersisa
Tidak ada bug baru yang ditemukan di Final QA otomatis. Hal-hal yang masih ada di backlog (tidak diperbaiki karena tanpa persetujuan founder):
- **G-1**: tes HP nyata.
- **T-58**: kalibrasi `table_west` sebelum rotasi tambahan.
- **T-77**: pose aksi masih cut-out.
- **T-85**: diperbarui oleh QA ini. Jual, dekorasi, quest, keluar rumah dan musik malam sekarang sudah dicakup E2E browser. Yang belum: hari baru (tidur/pergantian hari) di browser.
- Game belum punya layar kredit. Kredit GeneralUser GS baru ada di dokumen dan `version.json`. Menambahkan layar kredit adalah fitur baru dan perlu keputusan founder.
- Escape tidak membuka Menu dari gameplay. Ini hanya pengamatan, tidak diubah.

## 12. Checklist Founder Acceptance (Preview)
1. Buka URL Preview di PC (Chrome/Edge): game termuat, label kanan bawah "Playtest Build v0.3.8 · M3.8-C · 2026-12-07 · cb5d046".
2. Klik pertama: Sunlit Village (versi GeneralUser GS) dan ambience desa terdengar.
3. Pantai/dermaga: Ocean Lullaby. Rumah: A Quiet Home. Malam (19:00): Sunset Lullaby.
4. Farming, fishing, market (beli/jual), rumah (taruh/putar bed/simpan), dialog Maya: bunyi pas dan tidak dobel.
5. Settings: Music/Ambience/SFX/Mute/Reset, tetap ada setelah reload.
6. Save lama dari production M3.7 terbuka di Preview tanpa kehilangan data (jika memakai browser yang sama dengan production, gunakan profil uji).
7. HP nyata (Android/iOS) landscape: joystick, Interact, audio mulai setelah sentuhan pertama, FPS terasa lancar.
8. Tidak ada error yang terlihat. Ukuran unduhan sekitar 17 MB.

## 13. Perintah deploy Preview yang direkomendasikan (JANGAN dijalankan tanpa persetujuan founder)
```powershell
.\Tools\Deploy-Web.ps1 -SkipBuild -BuildPath Builds/Web/M3-08-C-20261207-1519-v -ArtworkApproved -AudioApproved eae4614a29703c48ab94f47d13b0a91841e559b6ccf8e8fe71ecda2cccbb5f24
```
Tanpa `-Production`, jadi yang dibuat adalah branch `preview`. Setelah deploy, periksa bahwa production masih `853aa120`, lalu laporkan URL Preview.

## 14. Preview Cloudflare (07-12-2026, disetujui founder untuk build ini)
- Sebelum deploy, build `M3-08-C-20261207-1519-v` diaudit:
  - Source `cb5d046`, dirty: false.
  - Sesudah build, commit `a44917c` hanya mengubah dokumen dan skrip E2E, bukan runtime. Karena itu build **tidak dibuat ulang**.
  - Fingerprint dihitung ulang dan cocok. 44/44 CLEARED. 0 hash TimGM6mb. Keempat BGM sama dengan render GeneralUser GS yang disetujui. File audio di source masih identik dengan build.
  - Lisensi GeneralUser GS v2.0 tidak mewajibkan atribusi. Kredit yang disarankan sudah ada di dokumen dan `version.json`, jadi tidak ada kewajiban lisensi yang tertunda.
- Dry-run dengan parameter yang persis sama lolos. Lalu dijalankan:
  `Deploy-Web.ps1 -SkipBuild -BuildPath Builds/Web/M3-08-C-20261207-1519-v -ArtworkApproved -AudioApproved eae4614a29703c48ab94f47d13b0a91841e559b6ccf8e8fe71ecda2cccbb5f24`

| | |
|---|---|
| Deployment ID | `5bffdbaa-d32b-41e0-9fbc-3fff817219d3` (branch `preview`, commit `cb5d046`) |
| URL | https://5bffdbaa.lifetopia-play.pages.dev (alias https://preview.lifetopia-play.pages.dev) |
| `version.json` live | `M3-08-C-20261207-1519-v`, M3.8-C, commit `cb5d046`, dirty false, `local-art`, audio 44 file, fingerprint `eae4614a…5f24`, credits GeneralUser GS. Sama di URL deployment dan di alias |
| Pemeriksaan otomatis script | `/` 200, empat file `Build/` 200 dengan Content-Type dan `Content-Encoding: br` yang benar, path yang tidak ada → 404 |
| Smoke browser (Chromium, profil baru, 1280×720) | Load 6,2 s lewat jaringan. Sebelum input: 0 cue dan 0 sumber audio. Setelah klik pertama: BgmVillageDay dan AmbVillageDay. Jalan (StepGrass), cangkul (FarmTill), Maya (NpcTalk, UiDialogNext). Settings tampil 65/45/80, Mute on/off tersimpan dan nilai tidak berubah. **0 error** |
| Production | Tetap `853aa120-590b-4905-bfd8-5e4ddd800ef3`, yaitu M3.7 `M3-07-20261203-2232` (commit `6ba57a5`), tanpa audio. Dicek oleh script **dan** lewat `version.json` di play.lifetopiaworld.io |

Catatan: Wrangler memperingatkan "working directory has uncommitted changes" karena `Web.asset` lokal, yang memang sengaja tidak di-commit. Commit yang dicatat untuk deployment adalah source build (`cb5d046`, `--commit-dirty=false`), dan source build itu sendiri bersih.

**Tes HP nyata: PENDING**, menunggu hasil dari founder.

## 15. Final Founder Acceptance dan keputusan rilis (07-12-2026)
**Final Founder Acceptance v0.3.8 (07-12-2026, founder-reported, di Cloudflare Preview `5bffdbaa`): 38/38 lulus**. Rinciannya: Desktop Core Gameplay 12/12, Desktop Visual & Audio 10/10, Real Mobile Android Chrome 14/14, Final Acceptance 2/2. Tidak ada catatan tambahan. Menurut founder tidak ada crash, bug atau lag yang mengganggu. Model HP dan waktu muat numerik **tidak dicatat**. **iOS Safari, Silent Mode (HP) dan Firefox belum diuji.** Keputusan founder: **GO for Production Release** untuk build yang sama persis dengan Preview.

Android Chrome nyata: **lulus secara kualitatif** (14/14). Tidak ada angka FPS, memori, waktu muat atau model perangkat, karena founder tidak mencatatnya; laporan ini tidak mengarangnya.

Audit rilis sebelum production:
- File yang dilayani Preview identik byte-per-byte dengan build dan folder upload (11 file).
- Schema 2, source `cb5d0466ceb26b71e79f985f089a08599ba0c34b`, dirty false, `sourceChangedDuringBuild` false. Commit ini ada di `origin/main`.
- Fingerprint audio cocok. 44/44 CLEARED, 0 TimGM6mb.
- `Build/` 16,18 MiB, di bawah batas 19 MiB.
- Tidak ada bug P0. Item P1 yang masih terbuka di BACKLOG adalah peningkatan art, fitur dan tooling, bukan cacat yang memblokir rilis.

Hasil production: `M3-08-production-release.md`.

## 16. Hasil rilis
Production `655e0af6-78dd-4cc7-bcdc-7aba6ec97335` (07-12-2026), identik dengan Preview `5bffdbaa`. Smoke production 0 error. Detail: `M3-08-production-release.md`.
