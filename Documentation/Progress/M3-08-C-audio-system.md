# M3.8-C Audio System — Laporan Implementasi (DITUTUP RESMI 07-12-2026, dirilis ke production)

Tanggal: **7 Desember 2026**. Status: **diterima founder dalam tiga tahap (Audio Asset Acceptance v03 5/5, In-game Audio Acceptance 22/22, GeneralUser GS Audio Acceptance 4/4; founder-reported). BGM diganti render GeneralUser GS 2.0.3; 44/44 audio CLEARED. Commit + push dan verified build: §21. BELUM deploy.** Production tetap M3.7 (`853aa120`). Laporan dalam bahasa Indonesia; UI game bahasa Inggris.

Baseline: M3.8-B ditutup (source `81bee7d`, EditMode 279/279, PlayMode 17/17, Local `Build/` 9,81 MiB). Paket: `lifetopia-audio-assets-01` v0.3 "Sunset Lullaby Edition" (44 WAV, disetujui 5/5; **Sunset Lullaby = Main Theme**).

---

## 0. Founder acceptance (07-12-2026, founder-reported)
Tiga acceptance terpisah:

| Acceptance | Isi | Hasil |
|---|---|---|
| **Audio Asset Acceptance v03** | 5 item paket: Sunlit Village, Ocean Lullaby, A Quiet Home, Sunset Lullaby, SFX v03 | **5/5 disetujui** |
| **In-game Founder Acceptance M3.8-C** | Checklist in-game founder (22 butir) pada build lokal `M3-8-C-20261207-0147` | **22/22 lulus**, tanpa catatan tambahan; founder puas dengan seluruh pengalaman audio |
| **GeneralUser GS Audio Acceptance** (07-12-2026) | Preview A/B versi B (GeneralUser GS 2.0.3): Sunlit Village, Ocean Lullaby, A Quiet Home, Sunset Lullaby | **4/4 disetujui**, tanpa catatan; versi B menggantikan BGM TimGM6mb. Sunset Lullaby tetap Main Theme |

Catatan: checklist §12 di laporan ini (17 butir) adalah draf dari Claude; founder memakai checklist 22 butir miliknya sendiri. Hasil di atas dilaporkan founder, bukan diukur oleh Claude.

Keputusan founder (07-12-2026):
1. Seluruh BGM, ambience, SFX, footsteps, dan Settings **diterima**.
2. **Sunset Lullaby tetap Main Theme resmi** Lifetopia World.
3. Ukuran Local Build **16,35 MiB diterima** untuk milestone ini.
4. **Batas sementara Local Build: 19 MiB** (menggantikan target ±14,5 MiB).
5. Jeda loop AAC ±10 ms **diterima**, dicatat sebagai backlog (T-83).
6. Tidak ada perubahan audio atau gameplay yang tidak diperlukan.

Hak distribusi BGM: **selesai**. Setelah acceptance 4/4, keempat BGM diganti (07-12-2026):
- Backup 4 WAV TimGM6mb + `.meta` di `../lifetopia-m3-8-c-bgm-timgm6mb-backup-20261207/` (SHA-256 `0df9180b…`, `5466fcbf…`, `ccc0df6e…`, `b30c9895…`); master paket `lifetopia-audio-assets-01` tidak diubah.
- Isi file diganti dengan nama yang sama → GUID, cue mapping, volume (0,9 dst.), crossfade, dan import tetap. `.meta` keempat BGM **identik byte-per-byte** dengan sebelumnya (Normalize 0, stereo/forceToMono 0, Compressed In Memory, quality 0,1).
- SHA-256 BGM aktif = render yang disetujui: village `f7078fda…`, beach `fcd9084b…`, home `34260913…`, night `b3ccee5d…`. Seluruh 44 file runtime: **44 CLEARED, 0 NOT_CLEARED, 0 tidak dikenal**; tidak ada BGM TimGM6mb tersisa di proyek.
- SFX, ambience, footsteps, dan Settings tidak disentuh.
- Lisensi dan provenance lengkap: `Documentation/AUDIO-LICENSES.md`; register `Tools/AudioLicenseRegister.json` (48 entri: 44 CLEARED aktif + 4 TimGM6mb NOT_CLEARED/retired). Kredit: **"Instruments: GeneralUser GS by S. Christian Collins"** (doc + `version.json` `audio.credits`; game belum punya layar kredit — menambahkannya fitur baru, perlu keputusan founder).

## 1. Ringkasan
- Sistem audio lengkap: musik per konteks (Home > Night > Beach Day > Village Day, crossfade 2 s), ambience berlapis, efek suara dengan pool tetap, langkah kaki per permukaan, dan halaman **Settings** di Game Menu (Music, Ambience, Sound Effects, Mute All, Reset to Default, Back).
- Audio baru berbunyi **setelah interaksi pertama** (klik/tap/tombol). Saat tab disembunyikan atau fokus hilang, audio di-pause dan tidak menumpuk.
- Tidak ada perubahan ekonomi, quest, save schema, kamera, HUD, atau joystick. Bunyi hanya "mendengar" event yang sudah ada; transaksi tidak berubah.
- Build Public tetap jalan **tanpa audio original** (diam, 0 error).
- Ukuran build: **diterima founder** (batas sementara 19 MiB). Hak distribusi BGM: **masih belum clear** (§2), jadi BGM hanya di build lokal.

## 2. Backup, verifikasi paket, dan lisensi
| Item | Hasil |
|---|---|
| Backup sebelum perubahan | `../lifetopia-m3-8-c-backup-20261206/` (Assets lokal, Documentation, ProjectSettings, `Web.asset.local`, salinan `audio-pack-v03`, `SHA256SUMS`) |
| Versi paket | v0.3 (manifest + QC + LICENSE-SOURCE dibaca) |
| SHA-256 | **44/44 cocok** dengan manifest, 0 rusak, tidak ada file hilang/tak terdaftar, 44 hash unik, total 73,69 MiB |
| Format | 44/44 WAV PCM16 44,1 kHz; 4 BGM stereo, sisanya mono; puncak ≤ −1 dBFS |
| SFX + ambience | Prosedural (dibuat dari kode), tanpa sampel eksternal → aman |
| BGM (4 lagu) | Komposisi original, tapi **dirender dengan soundfont TimGM6mb** (lisensi GPL-2, asal sampel campuran/tidak jelas). **Hak distribusi hasil render: BELUM JELAS (NOT CLEARED).** |
| Konsekuensi | BGM hanya di build **Local** untuk diuji founder. Tidak ada deploy Cloudflare (Preview/production) dengan BGM sampai founder memutuskan. Opsi: render ulang partitur yang sama (`Tools/sunset_lullaby_score.json` di paket) dengan **GeneralUser GS v2.0**, **MuseScore_General / FluidR3 (MIT)**, atau **VSCO 2 CE (CC0)** — melodi/tempo tetap, warna instrumen sedikit berbeda dan perlu didengar ulang |
| GitHub | WAV, soundfont, backup, cue set lokal (`Data/LocalAudio`), Batch P PNG: **tidak** masuk repo (`.git/info/exclude`, diverifikasi dengan `git check-ignore`) |

### 2a. Pemeriksaan lisensi lanjutan (Phase 2 penutupan, 07-12-2026)
**TimGM6mb (soundfont BGM aktif) — status: TIDAK DAPAT DIPASTIKAN untuk distribusi komersial (NOT CLEARED).**

| Fakta | Sumber primer |
|---|---|
| Lisensi soundfont: GPL-2 (Tim Brechbill 2004, David Bolton 2010) | Debian copyright file yang disalin di `LICENSE-SOURCE.txt` paket; sumber `musescore/musescore-old` commit `90c33ef` |
| Asal sampel: pembuat menulis "I created some of the samples myself and all others are either public domain or fall under the terms of the GNU General Public License" — tanpa daftar per sampel | Komentar MuseScore 2009 (musescore.org/en/node/1463#comment-9168), dikutip di file yang sama |
| GPL tidak punya pengecualian khusus untuk hasil render soundfont | Tidak ada "font/output exception" di teks lisensi paket |
| FSF: output program umumnya tidak tercakup GPL, **kecuali** output berisi bagian karya yang dilisensikan; "Programs that output audio … If the art/music is under the GPL, then the GPL applies when you copy it" | GNU GPL FAQ `#GPLOutput`, `#WhatCaseIsOutputGPL` (gnu.org/licenses/gpl-faq.html, dibaca 07-12-2026) |

Kesimpulan: hasil render memuat salinan sampel audio dari soundfont. Menurut cara FSF membaca GPL, bagian itu bisa ikut terikat GPL, dan asal sebagian sampel tidak terdokumentasi. Hak distribusi komersial **tidak dapat dipastikan**. Ini bukan nasihat hukum; untuk kepastian penuh perlu pendapat ahli hukum.

**GeneralUser GS (alternatif) — status: IZIN EKSPLISIT untuk musik komersial, dengan satu catatan.**

| Item | Nilai |
|---|---|
| Versi | **GeneralUser GS 2.0.3** (rilis 23-02-2026, "w/ documentation rev. 6") dari halaman resmi https://www.schristiancollins.com/generaluser. Zip resmi SHA-256 `afc96a8f…61b4`; `GeneralUser-GS.sf2` SHA-256 `9575028c…8cfe` (identik byte-per-byte dengan file di GitHub penulis, `mrbumpy409/GeneralUser-GS`; label internal SF2: "2.0.3 BETA", dibuat 15-10-2024) |
| Lisensi | `LICENSE.txt` "License v2.0" (SHA-256 `7b32efef…05be`): "You may use GeneralUser GS without restriction for your own music creation, private or commercial." Sampel: "all of which allow full use in music production, including the ability to make profit from musical recordings created with GeneralUser GS." |
| Catatan penulis | Penulis tidak 100 % yakin asal semua sampel, tapi tahu tidak ada yang berasal dari soundfont komersial atau sample CD, dan belum pernah menerima keluhan sejak 2000 |
| Batasan | Jangan hotlink file unduhan penulis dari situs kita. Soundfont tidak perlu dan **tidak boleh** dimasukkan ke repo/build; hanya WAV hasil render yang dipakai |
| Atribusi | Tidak diwajibkan; disarankan kredit "Instruments: GeneralUser GS by S. Christian Collins" |

Perbandingan risiko: GeneralUser GS memberi **izin tertulis** untuk rekaman musik komersial, sedangkan TimGM6mb hanya GPL tanpa pengecualian output. Karena itu GeneralUser GS adalah jalur yang direkomendasikan.

**Render alternatif — status: SELESAI 07-12-2026, menunggu founder acceptance. BGM aktif TIDAK diganti.**
- Lokasi (di luar repo): `../lifetopia-audio-license-calibration/` — `render/bgm_{village_day,beach_day,home,night}_gugs_v01.wav` (+ `.mid`, `SHA256SUMS.txt`, `render-report.json`, `musical-comparison.json`), preview A/B di `preview/`, sumber + hash + lisensi di `source/`, metode di `README.txt`. Folder lama `../lifetopia-audio-rerender-01/` diberi catatan "superseded".
- Alat: FluidSynth 2.6.3 (LGPL-2.1, hanya alat render) dengan izin founder; GeneralUser GS 2.0.3 (hash di atas).
- **Skrip render asli paket v03 tidak ditemukan** (paket, Downloads, folder proyek). Melodi, akor, birama 6/8, dan tempo diambil **tanpa perubahan** dari `Tools/sunset_lullaby_score.json`; tidak ada nada yang ditebak atau dikarang ulang. Bagian yang tidak ada di partitur (instrumen, pola iringan, velocity) **diukur** dari WAV v03 yang sudah diterima: kandidat aransemen dirender dengan TimGM6mb lalu dibandingkan dengan v03 (korelasi spektrogram per semiton; batas atas 0,987 = pass 1 vs pass 2 v03 sendiri; musik tak terkait ≈ 0,69). Hasilnya sama untuk keempat lagu: melodi GM 89 *Warm Pad* (sedikit mendahului ketukan, ½ seperdelapan), iringan GM 24 *Nylon Guitar* arpeggio pola 1-2-3-4-3-2 per birama, bass GM 32 *Acoustic Bass* tiap ketukan pertama, reverb 40. Rekonstruksi TimGM6mb vs v03 (durasi penuh): village 0,953, beach 0,956, home 0,948, night 0,952 → aransemen terkonfirmasi.
- MIDI yang sama dirender dengan GeneralUser GS; hanya keseimbangan volume per instrumen dikalibrasi ulang (instrumen GeneralUser punya kekerasan berbeda), dengan target kemiripan spektrum + harmoni per birama + energi bass terhadap v03.

| Lagu | Panjang (sampel, = v03) | LUFS | Peak dBFS | Lompatan titik loop | Kemiripan vs v03 | Harmoni per birama (baseline birama lain) |
|---|---|---|---|---|---|---|
| village_day | 3.429.216 (77,76 s) | −18,0 | −5,35 | 0,0047 | 0,826 | 0,84 (0,69) |
| beach_day | 3.640.896 (82,56 s) | −18,0 | −5,20 | 0,0066 | 0,823 | 0,88 (0,71) |
| home | 3.767.904 (85,44 s) | −18,0 | −4,71 | 0,0006 | 0,822 | 0,76 (0,64) |
| night | 3.852.576 (87,36 s) | −18,0 | −5,62 | 0,0063 | 0,827 | 0,81 (0,67) |

Format: WAV stereo 44.100 Hz PCM 16-bit; 2 × 16 birama; ekor reverb dilipat ke awal (loop mulus; lompatan di titik loop lebih kecil dari langkah sampel normal terbesar ≈ 0,07, jadi tidak diharapkan ada klik). Tempo identik (seperdelapan 0,405 / 0,43 / 0,445 / 0,455 s).

**Perbedaan yang terdengar (jujur):** melodi, akor, tempo, durasi, struktur, dan aransemen sama. Warna suara berbeda karena sampel instrumennya lain: energi 600–2.500 Hz lebih rendah (±5 % vs ±20 % di v03), sehingga B terdengar lebih bulat/lembut di mid-atas dan A lebih "maju". Angka tidak bisa memutuskan "terasa sama"; **founder memutuskan dengan mendengar**.

**Preview A/B (192 kbps MP3, keduanya −18 LUFS):** `../lifetopia-audio-license-calibration/preview/<lagu>_A_timgm6mb_v03.mp3` (BGM aktif sekarang), `<lagu>_B_generaluser_gs.mp3` (alternatif), `<lagu>_AB_alternating.mp3` (A birama 1–8 | B 1–8 | A 9–16 | B 9–16, jeda 1 s).
- SFX dan ambience tidak disentuh. BGM aktif dan cue set tidak diubah.

## 3. Arsitektur (penjelasan untuk founder)
Semua kode di namespace `Lifetopia`, folder `Assets/_Lifetopia/Scripts/Audio/`.

| Kelas | Tugas | Penjelasan sederhana |
|---|---|---|
| `AudioCue` | Daftar nama bunyi (enum) | "Kamus" nama bunyi, misalnya `FarmTill`, `BgmNight` |
| `AudioCueSet` (ScriptableObject) | Klip + volume + jitter + cooldown per cue | **ScriptableObject** = file data di Project (bukan di scene). Versi lokal `AudioCueSet_Local` berisi 44 klip; build Public tidak punya file ini → diam |
| `AudioSettingsData` | Preferensi Music/Ambience/SFX/Mute | Disimpan sebagai JSON di key `lifetopia.settings.audio`, terpisah dari save game |
| `AudioRules` | Aturan murni (prioritas musik, dB, cooldown, hysteresis) | Tanpa Unity → mudah dites |
| `AudioManager` | Pusat: mixer, unlock, fokus, simpan preferensi | Satu per scene (bukan singleton global) |
| `MusicPlayer` / `AmbiencePlayer` | Musik & ambience dengan crossfade | Memakai `CrossfadeChannel` (2 AudioSource bergantian, equal-power) |
| `SfxPool` | 8 sumber efek + 1 sumber loop | **Pool** = sumber suara dipakai ulang, tidak membuat objek baru tiap bunyi |
| `GameAudioEvents` | Menghubungkan event game → bunyi | Hanya **subscribe** ke event (farming, fishing, market, quest, rumah, UI) |
| `AudioContextDirector` / `AudioZoneMap` | Menentukan konteks (rumah/malam/pantai/desa) | Zona pantai pakai hysteresis: masuk setelah 0,75 s, keluar setelah 1,5 s melewati margin 1,25 unit → tidak berkedip di perbatasan |
| `FootstepPlayer` | Langkah kaki | Bunyi di frame kontak animasi jalan; permukaan: rumput/tanah, pasir, kayu |
| `AudioSettingsView` (UI) | Halaman Settings | Dibangun dari kode memakai skin Batch P |
| `LifetopiaMixer` (AudioMixer) | Master / Music / Ambience / SFX | **AudioMixer** = "meja mixer"; slider mengubah volume grup lewat parameter yang di-expose |
| `Editor/AudioSetupTool` | Import WAV + membuat cue set | Mengatur kompresi, mono, Normalize off |

Hook kecil di kode lama (hanya memanggil event/bunyi, tanpa mengubah logika): `SpriteCharacterView` (frame langkah), `PlayerActionAnimator` (frame kontak farming), `FarmFieldHost`, `HomeTransitionController`, `DecoratingController`, `DialogueUI`, `InventoryPanelUI`, `GameMenuUI` (tombol Settings), `UiSkin` (sprite Batch P).

### Scene
`GameSystems/Audio` di **GameplayPrototype** (lokal, dengan cue set) dan **FirstPlayable** (publik, tanpa cue set): `AudioManager` + anak `Music`, `Ambience`, `Sfx` (tersambung ke grup mixer), `AudioZoneMap` (Beach Rect(−16,−15,32,8) pasir prioritas 1; Dock Rect(−1,−12,2,3) kayu prioritas 2; tilemap Path = tanah), `GameAudioEvents`, `AudioContextDirector`, `FootstepPlayer`. Satu `AudioListener` per scene. FirstPlayable: 0 referensi GUID audio/art lokal.

## 4. Mapping musik & ambience
| Konteks (prioritas) | Musik | Ambience |
|---|---|---|
| 1. Di dalam rumah | A Quiet Home (`bgm_home`) | Home interior |
| 2. Malam di luar | **Sunset Lullaby** (`bgm_night`, Main Theme) | Night insects (+ ombak bila di pantai) |
| 3. Pantai/dermaga siang | Ocean Lullaby (`bgm_beach_day`) | Beach waves |
| 4. Desa siang (default) | Sunlit Village (`bgm_village_day`) | Village day |

- Crossfade musik 2 s (equal-power), ambience 1,5 s. Lagu yang sama **tidak di-restart** saat membuka menu, tas, market, atau dialog.
- Pindah scene/New Game: player lama berhenti saat objeknya hancur → tidak ada audio dobel (dites PlayMode).

## 5. Status per cue (44)
Volume = gain per cue di cue set (di atas kalibrasi LUFS paket); jitter = variasi pitch acak; ukuran = hasil kompresi Web (AAC) dari build report `M3-8-C-20261207-0147`.

| # | File | Cue | Kapan berbunyi | Vol | Jitter | Cooldown s | Ukuran Web | Bukti |
|---|---|---|---|---|---|---|---|---|
| 1 | `bgm_village_day` | BgmVillageDay | Desa siang (default) | 0.90 | 0 | 0 | 925.6 kb | E2E browser + unit |
| 2 | `bgm_beach_day` | BgmBeachDay | Pantai/dermaga siang | 0.90 | 0 | 0 | 982.7 kb | E2E browser + unit |
| 3 | `bgm_home` | BgmHome | Di dalam rumah (prioritas 1) | 0.90 | 0 | 0 | 1017.0 kb | E2E browser + unit |
| 4 | `bgm_night` | BgmNight | Malam di luar (prioritas 2) — Main Theme | 0.90 | 0 | 0 | 1.0 mb | unit/PlayMode |
| 5 | `amb_village_day` | AmbVillageDay | Desa siang | 0.85 | 0 | 0 | 571.7 kb | E2E browser + unit |
| 6 | `amb_beach_waves` | AmbBeachWaves | Pantai (lapis ke-2 saat malam di pantai) | 0.80 | 0 | 0 | 571.7 kb | E2E browser + unit |
| 7 | `amb_night_insects` | AmbNightInsects | Malam di luar | 0.75 | 0 | 0 | 571.7 kb | unit/PlayMode |
| 8 | `amb_home_interior` | AmbHomeInterior | Di dalam rumah | 1.00 | 0 | 0 | 571.7 kb | E2E browser + unit |
| 9 | `sfx_farm_till` | FarmTill | Frame kontak cangkul | 0.70 | 0.04 | 0.10 | 9.6 kb | E2E browser + unit |
| 10 | `sfx_farm_plant` | FarmPlant | Frame kontak tanam | 0.65 | 0.04 | 0.10 | 9.0 kb | unit/PlayMode |
| 11 | `sfx_farm_water` | FarmWater | Frame kontak siram | 0.65 | 0.03 | 0.10 | 17.8 kb | unit/PlayMode |
| 12 | `sfx_farm_harvest` | FarmHarvest | Frame kontak panen | 0.70 | 0.03 | 0.10 | 14.1 kb | unit/PlayMode |
| 13 | `sfx_fish_cast` | FishCast | Casting | 0.65 | 0.02 | 0.10 | 12.7 kb | E2E browser + unit |
| 14 | `sfx_fish_splash` | FishSplash | Umpan masuk air | 0.65 | 0.03 | 0.10 | 9.1 kb | E2E browser + unit |
| 15 | `sfx_fish_bite` | FishBite | Ikan menggigit | 0.75 | 0 | 0.10 | 6.8 kb | E2E browser + unit |
| 16 | `sfx_fish_reel_loop` | FishReelLoop | Loop selama timing; berhenti saat sukses/gagal/batal/fokus hilang/scene | 0.40 | 0 | 0 | 30.5 kb | E2E browser + unit |
| 17 | `sfx_fish_catch` | FishCatch | Ikan tertangkap | 0.75 | 0 | 0.30 | 23.3 kb | E2E browser + unit |
| 18 | `sfx_fish_fail` | FishFail | Gagal | 0.65 | 0 | 0.30 | 14.6 kb | E2E browser + unit |
| 19 | `sfx_fish_cancel` | FishCancel | Dibatalkan | 0.60 | 0 | 0.20 | 10.9 kb | E2E browser + unit |
| 20 | `sfx_market_buy` | MarketBuy | Beli sukses | 0.70 | 0 | 0.08 | 9.5 kb | E2E browser + unit |
| 21 | `sfx_market_sell` | MarketSell | Jual sukses | 0.70 | 0 | 0.08 | 10.4 kb | unit/PlayMode |
| 22 | `sfx_coin` | Coin | Sengaja tidak dipakai (hindari bunyi dobel) | 0.70 | 0.03 | 0.08 | 10.5 kb | unit (tidak dipakai) |
| 23 | `sfx_door_open` | DoorOpen | Mulai masuk/keluar rumah | 0.60 | 0 | 0.30 | 12.7 kb | E2E browser + unit |
| 24 | `sfx_door_close` | DoorClose | Selesai pindah dalam/luar | 0.60 | 0 | 0.30 | 12.7 kb | E2E browser + unit |
| 25 | `sfx_house_place` | HousePlace | Furnitur ditaruh/dipindah | 0.65 | 0.03 | 0.10 | 9.0 kb | unit/PlayMode |
| 26 | `sfx_house_rotate` | HouseRotate | Furnitur diputar | 0.60 | 0.03 | 0.10 | 8.1 kb | unit/PlayMode |
| 27 | `sfx_house_store` | HouseStore | Furnitur disimpan | 0.60 | 0.03 | 0.10 | 9.9 kb | unit/PlayMode |
| 28 | `sfx_npc_talk` | NpcTalk | Dialog NPC dibuka (pitch per NPC) | 0.55 | 0.02 | 0.15 | 2.7 kb | E2E browser + unit |
| 29 | `sfx_quest_step` | QuestStep | Langkah quest maju | 0.70 | 0 | 0.30 | 12.7 kb | E2E browser + unit |
| 30 | `sfx_quest_complete` | QuestComplete | Quest selesai | 0.80 | 0 | 0.50 | 27.8 kb | unit/PlayMode |
| 31 | `sfx_reward` | Reward | Hadiah (1,1 s setelah fanfare) | 0.70 | 0 | 0.50 | 20.9 kb | unit/PlayMode |
| 32 | `sfx_day_start` | DayStart | Hari baru | 0.60 | 0 | 2.00 | 24.7 kb | unit/PlayMode |
| 33 | `sfx_step_grass` | StepGrass | Langkah di rumput/tanah | 0.30 | 0 | 0.12 | 5.0 kb | E2E browser + unit |
| 34 | `sfx_step_sand` | StepSand | Langkah di pasir | 0.32 | 0 | 0.12 | 5.5 kb | E2E browser + unit |
| 35 | `sfx_step_wood` | StepWood | Langkah di dermaga/lantai rumah | 0.30 | 0 | 0.12 | 4.6 kb | E2E browser + unit |
| 36 | `sfx_ui_click` | UiClick | Klik menu / preview slider SFX | 0.50 | 0.02 | 0.10 | 4.1 kb | E2E browser + unit |
| 37 | `sfx_ui_select` | UiSelect | Ganti slot hotbar | 0.45 | 0.02 | 0.08 | 4.1 kb | unit/PlayMode |
| 38 | `sfx_ui_open` | UiOpen | Panel dibuka | 0.50 | 0 | 0.15 | 6.7 kb | E2E browser + unit |
| 39 | `sfx_ui_close` | UiClose | Panel ditutup | 0.50 | 0 | 0.15 | 5.9 kb | E2E browser + unit |
| 40 | `sfx_ui_pickup` | UiPickup | Ambil item (drag) | 0.50 | 0.02 | 0.08 | 4.1 kb | unit/PlayMode |
| 41 | `sfx_ui_drop` | UiDrop | Lepas item | 0.50 | 0.02 | 0.08 | 4.6 kb | unit/PlayMode |
| 42 | `sfx_ui_error` | UiError | Aksi ditolak | 0.50 | 0 | 0.40 | 6.8 kb | unit/PlayMode |
| 43 | `sfx_ui_toggle` | UiToggle | Mute All | 0.50 | 0 | 0.10 | 4.1 kb | E2E browser + unit |
| 44 | `sfx_ui_dialog_next` | UiDialogNext | Baris dialog berikut | 0.45 | 0 | 0.10 | 3.6 kb | E2E browser + unit |

Catatan: `sfx_coin` diimpor tetapi sengaja tidak dipakai, supaya beli/jual/hadiah tidak berbunyi dua kali (satu event = satu bunyi).

## 6. Settings (Game Menu → Settings)
| Kontrol | Perilaku |
|---|---|
| Music / Ambience / Sound Effects | Slider 0–100 %, angka persen di kanan. Default **65 / 45 / 80 %**. Slider SFX memutar klik pratinjau, paling banyak satu per langkah 10 % dan tidak lebih cepat dari 0,2 s (drag cepat 80 % → 1 % = 6 klik, bukan satu per frame) |
| Mute All | Membisukan semua bunyi lewat Master; **posisi slider tidak berubah**; unmute mengembalikan volume sebelumnya |
| Reset to Default | Kembali ke 65 / 45 / 80 %, Mute off |
| Back | Kembali ke Menu (juga dengan Escape) |
| Penyimpanan | Key `lifetopia.settings.audio` (JSON versi 1), disimpan 0,5 s setelah perubahan terakhir dan langsung saat tab disembunyikan. Data rusak → kembali ke default dan ditulis ulang. **New Game tidak menghapus preferensi audio.** Bukan bagian dari save schema |
| Layout | Reference 1600×900. Baris 86 ref px; di 844×390 (emulasi) jarak baris terukur ≈0,52 CSS px/ref → baris ≈45 CSS px (≥ 44). Persen di dalam baris (diperbaiki setelah screenshot pertama: angka sempat keluar dari tepi baris) |

Screenshot (lokal, tidak di-push, `Documentation/Progress/M3-08-C-screenshots-local/`): `settings_final_desktop.png`, `settings_final_desktop_after_drag.png`, `settings_final_mobile_844x390.png`, `settings_01…06`, `mobile_01_after_first_tap`, `mobile_02_menu`, `mobile_03_settings_844x390`, `mobile_04_settings_touch_edit`, `explore_market`, `market_buy_sound`, `market_sell_sound`, `house_door`, `house_inside`, `gameplay_bag_open`, `gameplay_dock_after_fishing`, `public_menu`.

## 7. Unlock audio, fokus, dan tab tersembunyi
- Browser melarang audio sebelum interaksi pengguna. Game menunggu input pertama (Input System `onAnyButtonPress`, termasuk sentuhan) lalu menaikkan musik + ambience dalam 1 s. Tidak ada layar "click to start".
- **Diuji di browser (build lokal):** sebelum klik: 0 sumber Web Audio, 0 cue; setelah klik: `BgmVillageDay` + `AmbVillageDay` (2 sumber hidup). Mobile emulasi 844×390: tap pertama → musik + ambience.
- Fokus hilang (blur/tab tersembunyi): preferensi tertunda disimpan, efek + reel loop dihentikan, `AudioListener.pause`. Diuji saat fishing: **0 cue selama blur**, reel loop hanya lanjut bila masih dalam jendela timing, jumlah sumber hidup 3 → 2 (tidak menumpuk).
- **Tidak diklaim:** terdengar di HP nyata, iOS Silent Mode, lock screen. Itu checklist founder (§12).

## 8. Ukuran build (terukur) — diterima founder 07-12-2026 (batas sementara 19 MiB)
| Build | Variant | `Build/` | Audio | Catatan |
|---|---|---|---|---|
| `M3-8-C-20261207-0147` | Local (art + audio asli) | **16,35 MiB** | 6,5 MB (Sounds 20,8 % aset) | target awal ≈14,5 MiB; **diterima founder, batas baru 19 MiB** |
| `M3-8-C-20261207-0139` | Public (placeholder) | **7,02 MiB** | 0 | tanpa audio original |
| `M3-08-B-20261206-2211-v` | baseline Local M3.8-B | 9,81 MiB | 0 | — |

Komposisi audio (terukur di Unity, target Web): BGM 3,87 MiB, ambience 2,23 MiB, SFX + UI 0,38 MiB = **6,48 MiB** (target ≈4,3 MiB).

Temuan pengukuran kompresi Web (AAC Unity):
- Ukuran hanya tergantung **durasi × tingkat kualitas** (±96 / 128 / 160 kbit/s). Mono/stereo dan sample rate **tidak** mengubah ukuran (diuji; override sample rate diabaikan).
- Loop sudah memakai tingkat terendah (quality 0,1 ≈ 96 kbit/s); SFX pendek quality 0,6. Menurunkan lebih jauh tidak mungkin lewat setting Unity.
- **Normalize Unity dimatikan** (`m_Normalize`), karena kalau menyala, kalibrasi LUFS paket hilang. Sudah diverifikasi 0/44 klip normalize.

Opsi yang tadinya diajukan (tidak dipakai sekarang, founder menerima ukuran; disimpan untuk referensi):
1. **Ambience lebih pendek** (render ulang paket 48 s → 24 s): hemat ±1,1 MiB → ±15,2 MiB.
2. **Musik dimuat setelah game mulai** (asset bundle/Addressables): `Build/` awal turun ±4 MiB, tapi itu sistem baru → perlu persetujuan.
3. **Terima ukuran** 16,35 MiB.

## 9. Kualitas loop (temuan teknis)
- AAC di browser menambah ±10 ms hening (encoder priming) di awal buffer, dan Unity Web me-loop seluruh buffer → **jeda sangat kecil (±10–20 ms) di setiap titik loop** (ambience tiap 48 s, musik tiap ±78–87 s). Founder perlu mendengar apakah terasa.
- Percobaan perbaikan (penjadwalan sambungan dengan `PlayScheduled`) **ditolak dan dikembalikan**: di Web, Unity mengabaikan offset waktu dan jamnya meleset 0,15–0,46 s, sehingga awal lagu terpotong. Kode dikembalikan persis ke versi `AudioSource` biasa.
- Opsi bila terdengar: loop lewat `.jslib` (Web Audio `loopStart/loopEnd`) atau loop lebih panjang (backlog T-83).

## 10. Pengujian
### Unity (Editor + MCP test runner)
| Suite | Hasil | Catatan |
|---|---|---|
| EditMode | **315/315** | 279 lama + 36 audio (termasuk tes baru pratinjau slider SFX); dijalankan setelah perubahan terakhir |
| PlayMode audio | **13/13** | Dijalankan setelah perubahan terakhir |
| PlayMode lengkap | **30/30** (17 lama + 13 audio) | Dijalankan sebelum dua perubahan UI terakhir (posisi label persen, pembatas klik pratinjau). Perubahan itu hanya di `AudioSettingsView`; PlayMode lengkap **belum** diulang setelahnya |
| Console | 0 error (selain error yang memang diharapkan oleh tes New Game, `LogAssert.Expect`) | — |

Tes `Fishing_CancelAndDisable_ReturnToIdle` (lama, batas 2 s, durasi ±2,0 s) pernah gagal sekali karena waktu, lalu lulus saat diulang. Ini flaky dari sebelumnya, bukan karena audio.

Cakupan tes audio: default, JSON round-trip, data rusak (termasuk `"music":"loud"`), clamp, mute tidak mengubah slider, konversi dB; New Game tidak menghapus key audio; SaveData tanpa field audio; prioritas musik (8 kombinasi), lapisan ambience, cooldown, crossfade equal-power, hysteresis zona, permukaan langkah, frame kontak, validasi cue set (44 entri, load type, channel), touch minimum; PlayMode: unlock, Public diam, simpan + reload, mute, crossfade berakhir dengan 1 track, lagu sama tidak restart, pool tetap + cooldown, reel loop berhenti di semua jalan keluar (sukses/gagal/batal/idle/fokus/disable/destroy), satu cue per event, startup grace, langkah per permukaan, Settings (slider/mute/reset/back).

### Browser E2E (Playwright, build Local, input nyata)
| Skenario | Hasil |
|---|---|
| Unlock (desktop + mobile emulasi) | PASS: 0 sumber sebelum input; musik + ambience setelah input |
| Settings | PASS: Music 31 % + Mute tersimpan; reload mempertahankan (Mute on → musik mulai diam); unmute mengembalikan slider; Reset → 65/45/80; Ambience 16 % bertahan setelah New Game; Escape → Menu; edit lewat sentuhan di 844×390 tersimpan |
| Farming | PASS: 8 langkah rumput ke kebun, `FarmTill` ×1 di frame kontak |
| NPC | PASS: `NpcTalk` + 2× `UiDialogNext` (Maya) |
| Tas | PASS: `UiOpen` / `UiClose` |
| Pantai + dermaga | PASS: langkah rumput 4 / pasir 2 / kayu 2; `BgmBeachDay` + `AmbBeachWaves` |
| Fishing | PASS: batal → loop stop + `FishCancel`; gagal → loop stop + `FishFail`; blur → 0 cue, fokus kembali → loop lanjut, lalu tangkap → loop stop + `FishCatch` |
| Market (Rio) | PASS: buka → `UiOpen` (+ `QuestStep` "Talk to Rio"); beli ×1 → **satu** `MarketBuy`, coin 100 → 90; tutup → `UiClose`. Jual: tidak ada barang untuk dijual di game baru (tombol non-aktif, tanpa bunyi = benar); bunyi jual diuji di PlayMode |
| Rumah | PASS: masuk → `DoorOpen`, A Quiet Home + interior ambience, `DoorClose` |
| Public build | PASS: 0 error, 0 cue, 0 sumber Web Audio |
| Console | 0 error di semua sesi |

**Belum diuji di browser** (sudah dicakup unit/PlayMode): jual, dekorasi (taruh/putar/simpan), quest selesai + hadiah, hari baru, keluar rumah, musik malam. Skrip: `Tools/E2E/m38c-audio-unlock.js`, `m38c-settings-flow.js`, `m38c-gameplay-audio.js`, `m38c-market-house-audio.js`, `m38c-loop-splice.js` (analisis loop).

### Performa (terukur, lokal, Playwright headless di laptop 8 GB)
| Build | Load | FPS rata-rata (5 s, jalan) | Frame terburuk |
|---|---|---|---|
| M3.8-B `M3-08-B-20261206-2211-v` (baseline) | 7,1 / 6,7 s | 25,7 / 26,1 | 67 / 51 ms |
| M3.8-C `M3-8-C-20261207-0147` | 7,5 / 7,1 s | 25,8 / 25,0 | 83 / 67 ms |

Dengan alat ukur yang sama, **tidak ada perbedaan berarti** antara M3.8-B dan M3.8-C. Angka absolutnya rendah karena browser tes headless dan laptop sedang sibuk (RAM bebas ±2 GB setelah build), jadi **tidak mewakili** FPS asli. JS heap ±25 MiB. Performa di HP nyata belum diukur.

## 11. Build & verifikasi
| | Local | Public |
|---|---|---|
| Build ID | `M3-8-C-20261207-0147` | `M3-8-C-20261207-0139` |
| `version.json` | schema 2, v0.3.8, M3.8-C, `local-art`, commit `b5eb032`, **dirty: true** (50 file belum commit), `sourceChangedDuringBuild: false`, dirtyFingerprint `9cc3a2c0…b0fe`, localContent 1168 file `c2853394…60b7` | schema 2, `public-placeholder`, dirty: true |
| `Verify-WebBuild.ps1 -ScanRepo` | PASS (Brotli header OK, 735 file dipindai, 0 pola rahasia) | PASS |
| Ukuran `Build/` | 16,35 MiB | 7,02 MiB |

Karena dirty, ini build untuk acceptance, bukan rilis terverifikasi. Setelah founder setuju dan commit, build ulang dari commit bersih (`dirty:false`).

Build lama `M3-8-C-20261207-0000/0106/0114/0124` dan Public `…2355` sudah digantikan (tidak dihapus).

### Cara mencoba lokal (founder)
1. Tutup Unity Editor.
2. PowerShell di folder repo: `python -I Tools/Web/serve_build.py Builds/Web/M3-8-C-20261207-0147 8765`
3. Buka `http://127.0.0.1:8765/` di Chrome. Klik sekali di game untuk menyalakan audio.
4. Opsional `http://127.0.0.1:8765/?audiodebug=1`: setiap bunyi dicatat di console (F12).
5. Untuk HP di jaringan Wi-Fi yang sama perlu server yang mendengarkan alamat LAN. Script ini hanya `127.0.0.1`, jadi HP nyata paling mudah diuji lewat Preview **setelah** keputusan lisensi BGM dan persetujuan deploy.

## 12. Draf checklist acceptance (Claude) — founder memakai checklist 22 butir sendiri, hasil 22/22 (§0)
| # | Cek | Hasil founder |
|---|---|---|
| 1 | Klik pertama → Sunlit Village + ambience desa masuk lembut, tidak kaget | |
| 2 | Jalan ke pantai/dermaga → Ocean Lullaby + ombak; bolak-balik di perbatasan tidak berkedip | |
| 3 | Masuk rumah → pintu, A Quiet Home, ambience interior; keluar → kembali ke desa | |
| 4 | Malam (19:00) di luar → **Sunset Lullaby** + serangga; malam di pantai → + ombak | |
| 5 | Buka Menu/Tas/Market/Dialog → musik **tidak** mulai ulang | |
| 6 | Langkah kaki: rumput, pasir, kayu dermaga terdengar berbeda dan pas dengan kaki | |
| 7 | Farming: cangkul/tanam/siram/panen pas dengan gerakan | |
| 8 | Fishing: cast, splash, bite, reel loop; loop berhenti saat tangkap/gagal/batal/pindah tab | |
| 9 | Market: beli/jual satu bunyi; coin tetap benar | |
| 10 | NPC/quest/hadiah/hari baru: bunyi pas, tidak dobel | |
| 11 | Settings: slider, Mute All, Reset to Default, Back; nilai bertahan setelah reload dan New Game | |
| 12 | Loop musik/ambience: apakah jeda kecil di titik loop terdengar? (ambience tiap 48 s) | |
| 13 | Level: musik vs ambience vs efek seimbang di default 65/45/80 | |
| 14 | Ganti tab / minimize → hening; kembali → lanjut tanpa menumpuk | |
| 15 | HP nyata (setelah ada Preview): Android Chrome + iOS Safari, termasuk **iOS Silent Mode** | |
| 16 | Keputusan: ukuran build (opsi §8) | diterima 16,35 MiB, batas 19 MiB |
| 17 | Keputusan: lisensi BGM (terima risiko / render ulang soundfont bebas) | founder meminta pemeriksaan + render ulang GeneralUser GS (Phase 2, berjalan) |

## 13. File berubah (belum commit)
**Baru (publik, aman untuk repo setelah review):** `Scripts/Audio/*.cs` (13 file), `Scripts/UI/AudioSettingsView.cs`, `Editor/AudioSetupTool.cs`, `Settings/Audio/LifetopiaMixer.mixer`, `Tests/EditMode/AudioTests.cs`, `Tests/PlayMode/AudioPlayModeTests.cs`, `Tools/E2E/m38c-*.js` (5), beserta `.meta`.
**Diubah:** `Editor/Lifetopia.Editor.asmdef`, `Scenes/FirstPlayable.unity`, `Scripts/AssemblyInfo.cs`, `FarmFieldHost.cs`, `DecoratingController.cs`, `HomeTransitionController.cs`, `PlayerActionAnimator.cs`, `SpriteCharacterView.cs`, `DialogueUI.cs`, `GameMenuUI.cs`, `InventoryPanelUI.cs`, `UiSkin.cs`; docs `HANDOVER.md`, `DECISIONS.md`, `DEVELOPMENT-ROADMAP.md`, `BACKLOG.md`, laporan ini.
**Lokal saja (di-exclude):** `Assets/_Lifetopia/Audio/` (44 WAV), `Data/LocalAudio/AudioCueSet_Local.asset`, Batch P di `Data/LocalArt/UiSkinPack02.asset`, `Scenes/GameplayPrototype.unity`, screenshot, backup.
**Jangan di-stage:** `Settings/BuildProfiles/Web.asset` (berisi GameplayPrototype).

**Tambahan penutupan 07-12-2026 (belum commit):** `Tools/LifetopiaWeb.psm1` (fungsi pengaman audio), `Tools/Build-Web.ps1` (catatan `audio` di `version.json`), `Tools/Deploy-Web.ps1` (gerbang audio + `-AudioApproved`), `Tools/WebDeploy.config.psd1` (3 kunci audio), **baru** `Tools/AudioLicenseRegister.json`, `Tools/Tests/Test-AudioDeployGuard.ps1`, `Tools/E2E/save4-read.js`, `Tools/E2E/save4-open.js`; docs. Tidak ada perubahan C#, scene, aset, cue set, ekonomi, quest, save schema, HUD, kamera, atau joystick.

## 14. Kendala & backlog
T-81 ukuran audio/build, T-82 hak BGM, T-83 jeda loop AAC, T-84 HP nyata, T-85 skenario E2E yang belum dijangkau, T-86 kenyamanan sentuh Settings di HP (detail di `BACKLOG.md`).

## 15. Rekomendasi berikutnya
1. ~~Founder mendengarkan build lokal~~ → selesai, 22/22.
2. Lisensi BGM: render alternatif GeneralUser GS 2.0.3 untuk dibandingkan founder; BGM aktif **tidak** diganti sebelum founder acceptance.
3. ~~Keputusan ukuran~~ → diterima, batas 19 MiB.
4. Setelah itu: commit (setelah review), build terverifikasi `dirty:false`, Preview **hanya** setelah persetujuan deploy terpisah, lalu M3.8 Final QA. M4 belum dimulai.

## 16. Audit penutupan teknis (07-12-2026, setelah founder acceptance)
| Pemeriksaan | Hasil |
|---|---|
| EditMode | **315/315** (Unity Editor + MCP, dijalankan ulang) |
| PlayMode lengkap | **30/30** (dijalankan ulang, termasuk tes flaky fishing yang kali ini lulus); console: 1 error yang memang diharapkan tes New Game (`LogAssert.Expect`), 0 error kompilasi |
| Browser E2E di build acceptance `0147` | `m38c-gameplay-audio.js` (langkah, farming, Maya, tas, dermaga, fishing cancel/fail/focus/catch), `m38c-settings-flow.js` (persist, mute, reload, reset, New Game), `m38c-market-house-audio.js` (beli 1 bunyi, rumah): semua sesuai, 0 error console |
| Audio Normalize | 44/44 **off** |
| Kompresi | Loop (8): Compressed In Memory, quality 0,10; SFX/UI (36): Decompress On Load, quality 0,60; BGM stereo, lainnya mono (0 selisih). Build Web meng-encode AAC (terukur sebelumnya) |
| Persistensi preferensi | E2E: tersimpan di `lifetopia.settings.audio`, bertahan setelah reload dan New Game; mute tidak mengubah slider |
| Public-safe fallback | Build Public `0139`: 0 error, 0 cue, 0 sumber Web Audio; FirstPlayable tanpa referensi audio lokal |
| GUID scan | 742 file publik (tracked + untracked yang tidak di-ignore) vs 647 aset lokal ber-GUID: **0 referensi** |
| Secret scan | `Verify-WebBuild.ps1 -ScanRepo`: 736 file, 0 pola rahasia; verifikasi build `0147` PASS |
| Data pribadi / path lokal | Tidak ada di file yang berubah (selain `Web.asset`, yang memang tidak boleh di-stage) |
| Source traceability | Fingerprint source saat ini `9cc3a2c0…b0fe` **sama** dengan `version.json` build `0147`; local content 1168 file `c2853394…60b7` **sama**. Build acceptance = source saat ini (perubahan sesudahnya hanya dokumentasi) |
| Git | 0 file di-stage. Tidak ada WAV/PNG/soundfont/backup/screenshot/cue set lokal di daftar file publik; `Data/LocalAudio/`, `Audio/`, screenshot, `GameplayPrototype.unity`, `UiSkinPack02.asset` di-exclude (dicek `git check-ignore`). `Web.asset` berubah (berisi GameplayPrototype) → **jangan di-stage**. Beberapa file kode/docs ber-LF di working copy; Git menormalkan ke CRLF saat commit (peringatan saja) |
| Folder di luar repo | `../lifetopia-audio-license-calibration/` (render alternatif, preview A/B, sumber + lisensi), `../lifetopia-audio-rerender-01/` (lama, superseded), `../lifetopia-m3-8-c-backup-20261206/` |

## 17. SAVE-4 — kompatibilitas rollback (07-12-2026): **LULUS dua arah**
Lingkungan: build lokal di `http://127.0.0.1:8765` (satu origin → IndexedDB yang sama), browser milik Playwright (profil uji terisolasi). **Save asli founder tidak disentuh**; save schema tidak diubah. Build M3.7 dan M3.6 tidak dihapus. Bukti lokal (tidak di Git): `Builds/Web/_save4/` (README + screenshot). Skrip: `Tools/E2E/save4-read.js`, `Tools/E2E/save4-open.js`.

| Langkah | Build | Hasil |
|---|---|---|
| A. Bermain nyata | M3.8-C `0147` (storage uji dikosongkan dulu) | Bicara + beli benih di Rio, cangkul/tanam/siram 2 petak, 2 Reef Fish, panen, jual buah (+18), beli Wooden Stool (−25), Decorate → taruh stool → **quest selesai +50**. Save #24 checksum `a316ca63`: koin **133** (100−10+18−25+50), inventory hoe/can/rod/benih ×2/Reef Fish ×2, petak 0 siap panen + petak 2 dicangkul, rumah 4 furnitur (stool baru di 7,6), quest `tutorial_island_starter` step 8/8 `rewardClaimed=true`, hari 1 menit 716,99 |
| B. Rollback | M3.7 `M3-07-20261203-2232` | Log `Save loaded (write #25)`, 0 error. Semua field sama; koin tetap 133 (**reward tidak dibayar ulang**); jam berlanjut. M3.7 menulis save sendiri (#26–#28, gameplay: cangkul petak 3), checksum terakhir `256ca484` |
| C. Maju lagi | M3.8-C `0147` | Log `Save loaded (write #28)`, 0 error. Semua field sama termasuk perubahan dari M3.7; koin 133; `rewardClaimed=true`; menulis #29–#30 (`4d8df7f7`) |

Checksum valid di setiap arah (build menolak save dengan checksum salah; kedua build memuatnya tanpa peringatan "rejected"/"No usable save"). Batasan: satu skenario, desktop Chromium; belum diuji di HP.

## 18. Pengaman distribusi audio di deploy (07-12-2026)
- `Build-Web.ps1` sekarang mencatat `audio {present, files[path, sha256], fingerprint}` di `version.json` (Local: semua file audio di `Assets/_Lifetopia/Audio`; Public: tidak ada audio).
- `Tools/AudioLicenseRegister.json`: status lisensi per SHA-256 untuk 44 file (40 **CLEARED**: SFX/UI/ambience hasil sintesis prosedural; 4 **NOT_CLEARED**: BGM TimGM6mb). Hanya dibaca script; tidak ada script yang menulisnya.
- `Deploy-Web.ps1` (Preview **dan** Production), sebelum Wrangler disentuh: build beraudio ditolak kecuali **semua** file CLEARED **dan** `-AudioApproved <fingerprint>` sama persis dengan fingerprint build. NOT_CLEARED selalu ditolak, juga dengan persetujuan founder. Build tanpa catatan audio yang dibuat setelah 06-12-2026 16:00 UTC ditolak (isi audio tidak diketahui). `-ArtworkApproved` tetap hanya untuk artwork. Build Public dan build sebelum sistem audio (M3.7, M3.6 untuk rollback) tetap lolos.
- Tes: `Tools/Tests/Test-AudioDeployGuard.ps1` **17/17 lulus** (13 kasus sintetis, register tidak berubah setelah persetujuan, validitas register, manifest Local 44 file audio semua terdaftar, manifest Public kosong). Build nyata: `0147` DITOLAK (tanpa catatan audio), `0139` Public DIIZINKAN, M3.7/M3.6 DIIZINKAN. Tes ini menemukan bug nyata dan sudah diperbaiki: di Windows PowerShell 5.1 `-Include` diabaikan bersama `-LiteralPath`, sehingga file `.meta` sempat terhitung (92, bukan 44).
- Dry-run `Deploy-Web.ps1 -DryRun` (tidak ada upload): salinan build `0147` di scratchpad dengan catatan audio 44 file → **Preview DITOLAK** dan **Production DITOLAK** walau `-ArtworkApproved -AudioApproved <fingerprint tepat>` (4 BGM NOT CLEARED); build `0147` asli → DITOLAK; tanpa `-ArtworkApproved` → ditolak di cek artwork. Semua berhenti sebelum Wrangler: "DEPLOYMENT ABORTED - nothing was uploaded".
- Bila founder menerima BGM GeneralUser: WAV baru masuk proyek, register diperbarui lewat keputusan tercatat (commit terpisah), build baru, lalu deploy dengan `-AudioApproved <fingerprint>`.

## 19. Rekonsiliasi spesifikasi readiness vs aset yang dipakai
Spesifikasi `M3-08-C-audio-readiness.md` §12 merencanakan **53** file: 41 non-langkah + 12 langkah (`sfx_step_{grass,dirt,sand,wood}_{a,b,c}`). Paket v03 yang diterima berisi **44** file: **41 non-langkah sama persis** dengan rencana (4 BGM, 4 ambience, 24 SFX gameplay, 9 UI) + **3 langkah**: `sfx_step_grass_v01`, `sfx_step_sand_v01`, `sfx_step_wood_v01`.
Footstep yang benar-benar ada: rumput dan **jalan tanah memakai `sfx_step_grass`** (tidak ada file dirt); pantai `sfx_step_sand`; dermaga dan lantai rumah `sfx_step_wood`. Variasi tidak dari 3 file per permukaan tetapi dari 5 langkah pitch (1,00 / 0,96 / 1,04 / 0,98 / 1,02; tidak pernah sama dua kali berturut-turut) + volume acak ± kecil. Ini sudah diterima founder (22/22). **Tidak ada aset baru yang ditambahkan.** Bila kelak ingin dirt/variasi terpisah, itu pekerjaan baru yang perlu keputusan founder.

## 20. Gerbang Final QA yang masih terbuka
*(Diperbarui 07-12-2026, lihat §21.)* G1 commit: **selesai** (`cb5d046`, pushed). G2 verified build `dirty:false`: **selesai**. G3 lisensi BGM: **selesai** (GeneralUser GS 4/4, 44/44 CLEARED). SAVE-4: **lulus** (juga pada build final). Masih terbuka: G4 persetujuan deploy Preview terpisah; HP nyata (T-84 / G-1).

## 21. Penutupan teknis M3.8-C (07-12-2026)
- **Commit + push:** `cb5d046` ke `origin/main` (`b5eb032..cb5d046`). Staging eksplisit 76 file. `Web.asset` tidak di-stage dan `git add -A` tidak dipakai. Audit lulus: secret scan 742 file 0 temuan, GUID scan 0, tidak ada WAV/PNG/soundfont/backup/screenshot/cue set lokal.
- **Verified build** dari `cb5d046` (dirty: false), keduanya lulus `Verify-WebBuild.ps1`:
  - Local `M3-08-C-20261207-1519-v`: 16,34 MiB, `Build/` 16,18 MiB (batas 19 MiB), audio 44 file + credits.
  - Public `M3-08-C-public-20261207-1521-v`: 7,02 MiB, tanpa audio.
- **Fingerprint audio:** `eae4614a29703c48ab94f47d13b0a91841e559b6ccf8e8fe71ecda2cccbb5f24`.
- **Tes:** EditMode 315/315. PlayMode 30/30 ×3. Guard 17/17. E2E browser lengkap pada build final, SAVE-4 dua arah, Edge smoke dan dry-run deploy, semuanya lulus (rinciannya di `M3-08-final-qa.md`). Firefox tidak diuji karena tidak terinstal.
- **Status: M3.8-C DITUTUP secara teknis.** Deploy Preview menunggu persetujuan founder. Production M3.7 `853aa120` tidak berubah.
- **Final Founder Acceptance v0.3.8 di Preview `5bffdbaa` (07-12-2026, founder-reported): 38/38 lulus**, termasuk audio desktop dan Android Chrome nyata. Keputusan: GO for Production Release (`M3-08-final-qa.md` §15).
- **Ditutup resmi 07-12-2026:** dirilis ke production `655e0af6-78dd-4cc7-bcdc-7aba6ec97335` (v0.3.8). Laporan rilis: `M3-08-production-release.md`.
