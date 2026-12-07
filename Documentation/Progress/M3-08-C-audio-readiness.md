# M3.8-C Audio — Readiness (BELUM diimplementasikan)

Status: **readiness saja** (06-12-2026, ditulis saat penutupan M3.8-B). Belum ada kode audio, AudioMixer, aset audio, atau UI Settings yang dibuat.
Implementasi menunggu **dua hal**: (1) Audio Asset Pack 01 diterima, dan (2) instruksi founder untuk mulai M3.8-C.
Dasar teknis: Unity 6000.3 manual "Audio in Web" (docs.unity3d.com/6000.3/Documentation/Manual/webgl-audio.html), diperiksa 06-12-2026, dan audit kode di commit `81bee7d`.

## Keputusan founder untuk persiapan M3.8-C (disetujui 06-12-2026)

| # | Keputusan | Akibatnya pada rencana |
|---|---|---|
| 1 | **Hormati Silent Mode iPhone** sejauh didukung Unity Web dan browser | SFX dan UI memakai `DecompressOnLoad`, jadi diam saat Silent Mode. BGM dan ambience: lihat §6 (perlu diukur di iPhone sungguhan). |
| 2 | **BGM khusus pantai + ambience ombak** | `bgm_beach_day` + `amb_beach_waves` diputar di zona pantai/dermaga (trigger zona baru, §3–§4). |
| 3 | **Langkah kaki diimplementasikan di M3.8-C** | Footstep bukan opsional lagi (§5, §12). |
| 4 | **Footstep menyesuaikan permukaan** rumput, tanah, pasir, kayu, jika bisa tanpa perubahan besar | 4 permukaan × 3 variasi. Cara mendeteksi permukaan ada di §8. |
| 5 | **Crossfade lembut** antar-BGM dan antar-ambience | Crossfade BGM 2 s, ambience 1,5 s (§3, §8). |
| 6 | **Target total audio terkompresi di Web Build ≈ 4,3 MiB** | Batas di §7 tetap; diukur setelah import. |
| 7 | **Preferensi audio terpisah** di `lifetopia.settings.audio` | §11. Save schema gameplay tidak berubah. |
| 8 | **New Game tidak menghapus preferensi audio** | §11 dan tes di §14. |
| 9 | **Aset Batch P UI Asset Pack 02 untuk Settings** | §10 dan §13. |
| 10 | **Audio original hanya disimpan lokal**, boleh masuk Web Build, **tidak** ke GitHub | §7. `.git/info/exclude` diperluas ke folder audio saat implementasi. Build Public tanpa audio dan tanpa error. |

Implementasi, build, dan deploy **belum** dimulai. M3.8-C dimulai setelah Audio Asset Pack 01 dan master prompt dari ChatGPT diterima, dan founder memberi instruksi.

---

## 1. Arsitektur audio saat ini

| Bagian | Kondisi sekarang (commit `81bee7d`) |
|---|---|
| Kode audio | **Tidak ada.** Tidak ada `AudioSource`, `AudioClip`, `AudioMixer`, atau pemanggilan audio di `Assets/_Lifetopia/Scripts`. |
| Scene | Hanya ada satu `AudioListener`, di Main Camera (`GameplayPrototype`, `FirstPlayable`). `AudioSource` tidak ada. |
| Project Settings → Audio | Default: Volume 1, speaker Stereo, DSP buffer 1024, 32 real voices, 512 virtual voices, audio tidak dinonaktifkan. |
| Player Settings | `runInBackground: 0`. Di Web, game (dan audio Unity) berhenti saat tab tidak aktif. |
| Save | `lifetopia-save-1` (PlayerPrefs `lifetopia.save.main` / `.backup`) belum menyimpan apa pun tentang audio. **Tidak boleh diubah** untuk audio (lihat §11). |
| UI | Menu HUD berisi Resume / Controls / New Game. Panel Settings belum ada. Aset UI Pack 02 Batch P sudah tersedia tetapi belum dipakai (BACKLOG T-73). |

Batas Unity Web (dari manual Unity 6000.3):
- Audio dimainkan oleh Web Audio API milik browser, bukan FMOD.
- `AudioMixer`: hanya **volume per group** yang didukung, termasuk lewat `SetFloat` pada parameter yang di-expose. Efek mixer (reverb, low-pass, duck/send) **tidak didukung** di Web.
- `AudioClip`: Unity mengonversi klip ke **AAC** untuk Web. Streaming tidak didukung. Untuk loop yang mulus, sumbernya sebaiknya **WAV**, karena encoder AAC dapat mengubah sekitar 1024 sampel pertama dan menimbulkan bunyi "klik" di titik loop. Jika masih terdengar klik, sumber perlu diberi jeda hening di awal.
- Load type:
  - `CompressedInMemory` hemat memori dan cocok untuk BGM dan ambience. Di iOS, klip ini **tetap terdengar** meskipun HP dalam Silent Mode.
  - `DecompressOnLoad` punya latensi rendah dan cocok untuk SFX. Di iOS, klip ini **tidak terdengar** saat Silent Mode.
- Autoplay: browser baru mengizinkan audio setelah klik, tap, atau tombol pertama dari pemain (lihat §9).
- Pitch hanya boleh bernilai positif. Microphone dan Scriptable Audio Pipeline tidak didukung.

## 2. Event gameplay yang bisa memicu SFX (sudah ada, tanpa mengubah logika)

Audio cukup **berlangganan event yang sudah ada**. Ekonomi, quest, dan save tidak perlu diubah.

| Area | Event yang ada | Cue audio |
|---|---|---|
| Farming | `FarmFieldHost.ActionSucceeded(FarmAction, plot)`: `Till`, `Plant`, `Water`, `Harvest` | `sfx_farm_till`, `sfx_farm_plant`, `sfx_farm_water`, `sfx_farm_harvest` |
| Farming (sinkron pose) | `SpriteCharacterView.ActionContact` (frame kontak pose M3.8-B) | Bunyi tepat saat cangkul menyentuh tanah. VFX M3.8-B sudah memakai titik yang sama. |
| Farming gagal | `FarmFieldHost.ActionPerformed` tanpa hasil sukses, atau `PlayerProfileHost.Notification` | `sfx_ui_error` (lembut) |
| Fishing | `FishingController.VisualStateChanged(FishingState)`: `Casting`, `WaitingForBite`, `Timing` (gigitan), `Success`, `Failure`, `Cancelled` | `sfx_fish_cast`, `sfx_fish_splash`, `sfx_fish_bite`, `sfx_fish_reel_loop`, `sfx_fish_catch`, `sfx_fish_fail`, `sfx_fish_cancel` |
| Market | `MarketService.Traded(TradeRecord)` (beli/jual), `MarketPanelUI.Opened/Closed`, `Wallet.Changed` | `sfx_market_buy`, `sfx_market_sell`, `sfx_coin`, `sfx_ui_panel_open/close` |
| Housing | `HomeTransitionController.InsideChanged` (pintu), `HouseDecorService.Placed`, `HousingHud.RotateClicked/StoreClicked/CancelClicked`, `DecoratingController.OpenChanged` | `sfx_door_open`, `sfx_house_place`, `sfx_house_rotate`, `sfx_house_store`, `sfx_ui_panel_open` |
| Inventory/UI | `InventoryPanelUI.Opened/Closed`, `ItemSlotView.DragStarted/Dropped/Clicked`, `Hotbar.SelectionChanged`, `TouchActionButton.Pressed`, `MarketItemRowView.Clicked` | `sfx_ui_open`, `sfx_ui_close`, `sfx_ui_pickup`, `sfx_ui_drop`, `sfx_ui_select`, `sfx_ui_click` |
| NPC | `DialogueUI.Opened` / `Closed` (Rio, Maya, Kai) | `sfx_npc_talk` (blip pendek), `sfx_ui_dialog_next` |
| Quest & reward | `QuestProgress.Changed` (langkah maju), `QuestProgress.Completed`, `QuestHost.RewardPaid(coins)` | `sfx_quest_step`, `sfx_quest_complete`, `sfx_reward` |
| Waktu | `GameClock.PeriodChanged(TimeOfDayPeriod)`: Morning/Daytime/Sunset/**Night**; `GameClock.DayChanged` | Ganti BGM siang ↔ malam (crossfade), `sfx_day_start` (opsional) |
| Pause | `TimePauseState.PausedChanged`, `GameplayInputGate.BlockedChanged` | Volume BGM turun sedikit saat menu terbuka (lewat script, karena efek duck mixer tidak ada di Web) |
| Gerak | **Belum ada event.** Langkah kaki perlu hook kecil baru di frame jalan `SpriteCharacterView` (frame kaki menapak), tanpa mengubah gerak. | `sfx_step_{grass,dirt,sand,wood}_{a,b,c}` (disetujui, lihat §5 dan §8) |
| Area pantai | **Belum ada pemicu zona.** Perlu trigger collider sederhana di area pantai/dermaga (data scene, bukan logika gameplay). | Ganti BGM ke beach dan ambience ke ombak |

`SaveGameHost.Saved` **tidak** diberi bunyi, karena auto-save sering terjadi dan tidak terlihat oleh pemain.

## 3. BGM

Semua BGM berupa loop yang bersambung mulus (seamless).

| Konteks | File | Kapan diputar | Mood |
|---|---|---|---|
| Desa siang | `bgm_village_day` | Default di luar rumah, Morning–Sunset | Tropis ceria, ukulele dan marimba, santai |
| Pantai | `bgm_beach_day` | Di zona pantai/dermaga | Lebih lapang, steel drum lembut, perkusi ringan |
| Rumah | `bgm_home` | `InsideChanged(true)` | Akustik hangat, pelan, intim |
| Malam | `bgm_night` | `PeriodChanged(Night)` di luar rumah | Tenang, kalimba atau piano, tempo lambat |

Aturan pergantian:
- Crossfade lembut 2 detik untuk BGM dan 1,5 detik untuk ambience (keputusan founder #5), dengan kurva equal-power supaya volume tidak turun di tengah.
- Pantai/dermaga memakai `bgm_beach_day` + `amb_beach_waves` (keputusan founder #2).
- Masuk/keluar rumah → `bgm_home` / BGM luar.
- Saat Night, malam lebih diutamakan daripada pantai. Pantai malam memakai `bgm_night` ditambah ambience ombak.
- Panel Market dan Dialog tidak mengganti BGM.

## 4. Ambience

| File | Kapan | Catatan |
|---|---|---|
| `amb_village_day` | Luar rumah, siang | Burung tropis dan angin daun, tipis |
| `amb_beach_waves` | Zona pantai/dermaga | Ombak pelan. Bisa di-layer bersama ambience desa. |
| `amb_night_insects` | Night, luar rumah | Jangkrik dan serangga malam |
| `amb_home_interior` | Dalam rumah (opsional) | Sangat pelan; boleh diganti hening |

## 5. Daftar SFX

| Kelompok | File |
|---|---|
| Farming | `sfx_farm_till`, `sfx_farm_plant`, `sfx_farm_water`, `sfx_farm_harvest` |
| Fishing | `sfx_fish_cast`, `sfx_fish_splash`, `sfx_fish_bite`, `sfx_fish_reel_loop` (loop pendek), `sfx_fish_catch`, `sfx_fish_fail`, `sfx_fish_cancel` |
| Market | `sfx_market_buy`, `sfx_market_sell`, `sfx_coin` |
| Housing | `sfx_door_open`, `sfx_door_close`, `sfx_house_place`, `sfx_house_rotate`, `sfx_house_store` |
| UI | `sfx_ui_click`, `sfx_ui_select`, `sfx_ui_open`, `sfx_ui_close`, `sfx_ui_pickup`, `sfx_ui_drop`, `sfx_ui_error`, `sfx_ui_toggle`, `sfx_ui_dialog_next` |
| NPC | `sfx_npc_talk` (blip, dapat di-pitch per NPC: Rio 1,0, Maya 1,1, Kai 0,95, cukup satu file) |
| Quest/reward | `sfx_quest_step`, `sfx_quest_complete`, `sfx_reward` |
| Langkah kaki (disetujui) | `sfx_step_grass_{a,b,c}`, `sfx_step_dirt_{a,b,c}`, `sfx_step_sand_{a,b,c}`, `sfx_step_wood_{a,b,c}`: 3 variasi per permukaan supaya tidak terdengar berulang (plus variasi pitch/volume kecil ±5 %) |
| Opsional | `sfx_day_start` |

Totalnya 4 BGM + 4 ambience + 23 SFX gameplay + 12 langkah kaki + 9 UI = **52 file inti**, ditambah 1 file opsional.

## 6. Spesifikasi teknis file dan import

| Jenis | Durasi | Sumber (dikirim) | Kanal | Import Unity (Web) | Load type |
|---|---|---|---|---|---|
| BGM | 60–120 s, loop mulus | WAV 44,1 kHz 16-bit | Stereo | Vorbis/AAC, quality ±50–60 %, Force To Mono **off** | `CompressedInMemory`, Preload off, Load In Background on |
| Ambience | 30–60 s, loop mulus | WAV 44,1 kHz 16-bit | Stereo boleh, mono lebih hemat | quality ±40–50 % | `CompressedInMemory` |
| SFX | 0,1–1,5 s (reel loop 1–2 s) | WAV 44,1 kHz 16-bit | **Mono** | Force To Mono on, quality ±60–70 % | `DecompressOnLoad` (latensi rendah) |
| UI | 0,05–0,4 s | WAV 44,1 kHz 16-bit | Mono | Force To Mono on | `DecompressOnLoad` |

Ketentuan umum:
- Puncak (peak) ≤ −1 dBFS dengan normalisasi kasar:
  - BGM sekitar −16 LUFS;
  - ambience sekitar −24 LUFS;
  - SFX sekitar −14 sampai −18 LUFS.
- Tanpa hening di awal/akhir SFX, kecuali sumber loop yang memang perlu bantalan untuk mencegah klik AAC.
- Unity memakai format terkompresi target Web (AAC) saat build. Ukuran akhir **diukur setelah import**, bukan ditebak.
- Nama file: `snake_case`, ASCII, ditambah sufiks versi seperti untuk art: `bgm_village_day_v01.wav`.
- Lokasi:
  - aset runtime nanti di `Assets/_Lifetopia/Audio/{BGM,Ambience,SFX,UI}`;
  - definisi klip dan volume di ScriptableObject `AudioCueSet` (data authored, bukan save).

**iOS Silent Mode: keputusan founder #1, "hormati sejauh didukung":**
- **SFX, UI, dan langkah kaki:** `DecompressOnLoad`. Klip ini diam saat Silent Mode aktif (perilaku WebKit yang didokumentasikan Unity). Ukurannya kecil, jadi aman untuk memori.
- **BGM dan ambience:** dengan `CompressedInMemory`, klip **tetap terdengar** saat Silent Mode, dan Unity Web tidak bisa membaca posisi saklar Silent. Agar ikut diam, BGM dan ambience juga harus `DecompressOnLoad`. Konsekuensinya, browser menyimpan audio sebagai PCM float: ±30 MiB RAM per track stereo 90 s.
  - **Rencana:** hanya track yang sedang aktif yang dimuat (`Preload Audio Data` off, `LoadAudioData` / `UnloadAudioData` saat berganti konteks). Itu berarti maksimal 2 BGM selama crossfade + 2 ambience ≈ ±80–100 MiB.
  - Pemakaian memori ini **harus diukur di iPhone dan Android sungguhan** sebelum dipakai.
  - Jika memori terlalu besar atau ada jeda saat ganti track, BGM dan ambience tetap `CompressedInMemory`, sehingga terdengar meskipun Silent Mode aktif. Pemain tetap bisa memakai **Mute All** di Settings. Hasil pengukuran dilaporkan ke founder sebelum dikunci.
- Ukuran **download** tidak berubah oleh pilihan ini (tetap AAC terkompresi di build). Yang berubah hanya RAM saat berjalan.

## 7. Batas ukuran Audio Asset Pack

Saat ini `Build/` Local berukuran 9,81 MiB dan Public 6,82 MiB. AAC hampir tidak menyusut lagi oleh Brotli, jadi ukuran audio langsung menambah ukuran download.

| Pos | Batas di build (terkompresi) |
|---|---|
| 4 BGM | ≤ 3,0 MiB total (±0,75 MiB per track; pada ±64–80 kbps stereo cukup untuk ±75–90 s) |
| Ambience | ≤ 0,8 MiB total |
| SFX + UI + langkah kaki | ≤ 0,5 MiB total (12 langkah kaki pendek mono ≈ ±0,05 MiB) |
| **Total audio** | **≤ 4,3 MiB**. Target Local `Build/` tetap ≤ ±14,5 MiB. |

Ukuran **file sumber** pack (WAV) yang dikirim: sebaiknya ≤ 150 MB.

Jika batas terlampaui, langkah berikut dilakukan **secara berurutan**:
1. Turunkan quality BGM.
2. Perpendek loop.
3. Ubah ambience ke mono.
4. Tunda SFX opsional.

Sebagai opsi lanjutan (perlu persetujuan), BGM bisa dimuat **setelah** game tampil, karena ia tidak wajib ada di frame pertama.

Penyimpanan:
- Audio original diperlakukan **sama seperti artwork**: boleh ada di Web build Cloudflare, tetapi **tidak pernah** masuk GitHub (WAV/OGG sumber, master, dan backup).
- Aturan `.git/info/exclude` perlu diperluas ke folder audio saat implementasi.
- Build Public memakai fallback: tanpa klip, AudioManager diam tanpa error.

## 8. Rancangan sistem (untuk M3.8-C, belum dibuat)

Semua class di namespace `Lifetopia.Audio`, dengan komposisi dan tanpa singleton global:

- **`AudioCueSet` (ScriptableObject)**: memetakan `AudioCue` (enum) ke klip, volume dasar, variasi pitch kecil (±5 %), dan cooldown anti-spam.
- **`AudioSettingsData`**: model murni berisi volume Music, Ambience, SFX (0–1) dan Mute; ada clamp dan konversi ke dB.
  - Rumus: `20·log10(v)`, dengan lantai −80 dB pada v = 0.
- **`AudioManager` (MonoBehaviour di scene, referensi lewat Inspector)**:
  - menyimpan referensi `AudioMixer` dengan group Master → Music / Ambience / SFX (UI masuk SFX);
  - exposed parameter: `MusicVol`, `AmbienceVol`, `SfxVol`, `MasterVol`.
- **`MusicPlayer`**: dua `AudioSource` (A/B) untuk crossfade. Volume diatur oleh script per frame selama fade, tanpa alokasi, karena mixer snapshot/efek tidak andal di Web.
- **`AmbiencePlayer`**: 1–2 `AudioSource` loop dengan fade.
- **`SfxPool`**:
  - 8 `AudioSource` dibuat sekali di awal, dipakai bergilir dengan `PlayOneShot`, sehingga tidak ada `Instantiate` per bunyi;
  - jika semua sibuk, bunyi terlama dipakai ulang;
  - cooldown per cue (mis. 50 ms) mencegah bunyi tumpuk saat tombol di-spam.
- **`GameAudioEvents`**: adaptor kecil yang berlangganan event §2 lalu memanggil `SfxPool` atau `MusicPlayer`. Ia unsubscribe di `OnDisable`. Logika gameplay tidak berubah.
- **Konteks musik** ditentukan dari state yang sudah ada: `InsideChanged`, `PeriodChanged`, dan zona pantai (trigger baru). Aturannya ada di §3.
- **`FootstepPlayer`** (keputusan founder #3 dan #4):
  - Memutar langkah pada frame kaki menapak dari animasi jalan. Variasi a/b/c bergiliran tanpa mengulang file yang sama dua kali berturut-turut.
  - Permukaan dicari dengan cara yang **tidak mengubah gameplay**:
    1. Jika tanah dilukis dengan Tilemap, tile di posisi kaki dipetakan ke permukaan oleh ScriptableObject `SurfaceMap` (tile → grass/dirt/sand/wood).
    2. Jika tidak, gunakan trigger collider kecil per area: dermaga = wood, pantai = sand (dipakai bersama zona BGM pantai), jalan setapak = dirt. Default = grass.
  - Struktur peta dicek di awal M3.8-C. Jika salah satu permukaan memerlukan perubahan besar pada scene, permukaan itu memakai suara default dan dilaporkan ke founder.
- **Pause tab**: Web Unity berhenti saat tab tersembunyi (`runInBackground` 0), jadi tidak perlu kode tambahan. Saat kembali, BGM diputar lagi.

## 9. Batasan autoplay browser

- **Desktop (Chrome, Edge, Firefox, Safari):** AudioContext dimulai dalam status *suspended* sampai pemain berinteraksi. Unity otomatis melanjutkan audio setelah gestur pertama.
  - Rancangan: BGM baru diminta diputar setelah input pertama, dengan fade-in 1 s. Tujuannya agar tidak "meledak" tiba-tiba dan tidak ada log error autoplay.
  - Klik pertama pada canvas (yang juga mengaktifkan fokus keyboard) sudah cukup.
- **Mobile (Android Chrome, iOS Safari):** perlu tap pertama.
  - Joystick dan tombol sentuh sudah muncul setelah tap pertama (M3.8-A), jadi audio bisa dimulai pada tap yang sama.
  - iOS Silent Mode: lihat §6.
  - Tab di latar belakang dan layar terkunci menghentikan audio.
- Tidak boleh ada audio sebelum gestur. Tidak ada "click to start" baru selain loading screen yang ada, kecuali founder memintanya.
- Hal-hal ini **wajib diuji di perangkat nyata**: iPhone (Safari) dan Android (Chrome). Emulasi Playwright tidak bisa membuktikan suara keluar.

## 10. Settings UI (Music, Ambience, SFX, Mute)

- Tambah tombol **Settings** di menu HUD, memakai ikon Batch P `ui_settings_v01`. Tombol ini membuka panel kecil dengan skin panel M3.8-A.
- Isi panel (urut):
  - Music: slider + ikon `ui_music_v01`;
  - Ambience: slider;
  - SFX: slider + ikon `ui_sfx_v01`;
  - Mute: toggle `ui_toggle_on/off_v01` + ikon `ui_mute_v01`;
  - tombol Back.
- Perilaku:
  - slider mengubah volume langsung dan memutar bunyi contoh (`sfx_ui_click`) saat dilepas;
  - Mute menyimpan nilai slider (tidak menimpa ke 0).
- Navigasi:
  - keyboard: ↑↓ pilih baris, ←→ geser slider (langkah 10 %), Enter/Space untuk toggle, Esc untuk Back;
  - fokus mengikuti focus ring yang sudah ada.
- Mobile/touch: area sentuh slider ≥ 44 px dan thumb cukup besar. Panel harus muat di 667×375 tanpa scroll.
- Teks game tetap bahasa Inggris: "Settings", "Music", "Ambience", "Sound Effects", "Mute All", "Back".

## 11. Preferensi audio terpisah dari save gameplay

- Disimpan di PlayerPrefs dengan key sendiri: **`lifetopia.settings.audio`**. Isinya JSON kecil berversi: `{"version":1,"music":0.8,"ambience":0.7,"sfx":0.9,"muted":false}`.
- **Bukan** bagian dari envelope `lifetopia-save-1`. Save schema, checksum, dan backup gameplay **tidak berubah**.
- **New Game tidak me-reset** preferensi audio. Preferensi juga tidak ikut dihapus oleh "Delete & Restart". Ini perlu diuji (§14).
- Data rusak atau versi tidak dikenal → kembali ke default tanpa error. Nilai di-clamp ke 0–1.
- Ditulis hanya saat nilai berubah (debounce ±0,5 s setelah slider dilepas), tidak per frame.

## 12. Daftar file Audio Asset Pack 01 dan prompt untuk ChatGPT

Struktur pack (zip): `lifetopia-audio-assets-01/{BGM,Ambience,SFX,UI}/`, ditambah `audio-manifest.json` (nama, durasi, sample rate, kanal, loop ya/tidak, sumber/hak) dan `LICENSE-SOURCE.txt` (asal dan hak pakai setiap file).

**BGM (4):** `bgm_village_day_v01.wav`, `bgm_beach_day_v01.wav`, `bgm_home_v01.wav`, `bgm_night_v01.wav`
**Ambience (4):** `amb_village_day_v01.wav`, `amb_beach_waves_v01.wav`, `amb_night_insects_v01.wav`, `amb_home_interior_v01.wav`
**SFX (23):**
- Farming: `sfx_farm_till_v01`, `sfx_farm_plant_v01`, `sfx_farm_water_v01`, `sfx_farm_harvest_v01`
- Fishing: `sfx_fish_cast_v01`, `sfx_fish_splash_v01`, `sfx_fish_bite_v01`, `sfx_fish_reel_loop_v01`, `sfx_fish_catch_v01`, `sfx_fish_fail_v01`, `sfx_fish_cancel_v01`
- Market: `sfx_market_buy_v01`, `sfx_market_sell_v01`, `sfx_coin_v01`
- Housing: `sfx_door_open_v01`, `sfx_door_close_v01`, `sfx_house_place_v01`, `sfx_house_rotate_v01`, `sfx_house_store_v01`
- NPC: `sfx_npc_talk_v01`
- Quest: `sfx_quest_step_v01`, `sfx_quest_complete_v01`, `sfx_reward_v01`

Semua file `.wav`.

**UI (9):** `sfx_ui_click_v01`, `sfx_ui_select_v01`, `sfx_ui_open_v01`, `sfx_ui_close_v01`, `sfx_ui_pickup_v01`, `sfx_ui_drop_v01`, `sfx_ui_error_v01`, `sfx_ui_toggle_v01`, `sfx_ui_dialog_next_v01` (semua `.wav`).
**Langkah kaki (12, wajib):** `sfx_step_grass_a_v01`, `sfx_step_grass_b_v01`, `sfx_step_grass_c_v01`, `sfx_step_dirt_a_v01`, `sfx_step_dirt_b_v01`, `sfx_step_dirt_c_v01`, `sfx_step_sand_a_v01`, `sfx_step_sand_b_v01`, `sfx_step_sand_c_v01`, `sfx_step_wood_a_v01`, `sfx_step_wood_b_v01`, `sfx_step_wood_c_v01` (semua `.wav`, mono).
**Opsional (1):** `sfx_day_start_v01`.

Total: **52 file inti + 1 opsional**.

**Catatan penting tentang ChatGPT:** ChatGPT dapat membuat atau mengarahkan pembuatan audio hanya jika fitur/alat audio tersedia di akun founder. Jika tidak tersedia, prompt di bawah dapat dipakai di generator musik/SFX AI yang hak komersialnya jelas, atau diberikan ke komposer. Setiap file wajib dicatat asal dan hak pakainya di `LICENSE-SOURCE.txt`. Audio tanpa hak jelas tidak akan diimpor.

**Prompt BGM** (siap tempel; ganti bagian dalam [ ]):

```
Create an original, royalty-free background music loop for "Lifetopia World", a cozy chibi tropical island life game for all ages.
Track: [bgm_village_day | bgm_beach_day | bgm_home | bgm_night]
Mood: [cheerful relaxed tropical village morning | open breezy beach, gentle steel drum | warm cozy home interior, soft acoustic | calm peaceful island night, kalimba and soft piano]
Instruments: ukulele, marimba, soft hand percussion, light flute; no vocals, no lyrics, no heavy drums, no electric guitar.
Tempo: [96 | 90 | 76 | 66] BPM. Length 75-90 seconds. Must loop seamlessly (end flows into start, no fade-out, no silence at the ends).
Mix: gentle, not tiring for long play sessions, leave space for sound effects, peak at or below -1 dBFS, about -16 LUFS.
Deliver: WAV, 44.1 kHz, 16-bit, stereo. File name: [name]_v01.wav
```

**Prompt Ambience:**

```
Create an original seamless ambience loop for a cozy tropical island game.
Sound: [light tropical birds and soft wind through palm leaves | gentle small ocean waves on sand near a wooden dock | soft night crickets and insects, calm | very quiet cozy room tone with faint outdoor birds]
No music, no voices, no sudden loud events. Length 45-60 seconds, seamless loop, no fade in/out.
Level about -24 LUFS, peak at or below -1 dBFS. Deliver WAV, 44.1 kHz, 16-bit, stereo. File name: [name]_v01.wav
```

**Prompt SFX/UI** (satu prompt per kelompok):

```
Create original short sound effects for a cozy, cute chibi tropical island game (soft, friendly, not harsh, not realistic-gory, suitable for all ages).
Deliver each as a separate mono WAV, 44.1 kHz, 16-bit, no silence before the sound, short natural tail, peak at or below -1 dBFS:
- sfx_farm_till_v01: hoe digging into soft soil, 0.4 s
- sfx_farm_plant_v01: seeds dropped and patted into soil, 0.4 s
- sfx_farm_water_v01: watering can pouring onto soil, 0.8 s
- sfx_farm_harvest_v01: plant pulled out with a light cheerful pop, 0.5 s
- sfx_fish_cast_v01: fishing rod whoosh and line whirr, 0.6 s
- sfx_fish_splash_v01: small bobber plop into water, 0.4 s
- sfx_fish_bite_v01: bobber tug with a short alert "bloop", 0.3 s
- sfx_fish_reel_loop_v01: fishing reel clicking, seamless loop, 1.5 s
- sfx_fish_catch_v01: fish splash out of water plus a happy short jingle, 1.2 s
- sfx_fish_fail_v01: soft splash and a gentle descending "aww" tone, 0.8 s
- sfx_fish_cancel_v01: line reeled in quickly, 0.5 s
- sfx_market_buy_v01 / sfx_market_sell_v01 / sfx_coin_v01: cute coin clinks (buy slightly lower, sell brighter), 0.3-0.5 s
- sfx_door_open_v01 / sfx_door_close_v01: small wooden hut door, 0.6 s
- sfx_house_place_v01 / sfx_house_rotate_v01 / sfx_house_store_v01: wooden furniture placed softly / turned / lifted away with a light whoosh, 0.3-0.5 s
- sfx_npc_talk_v01: neutral cute talking blip (like a soft wooden marimba syllable), 0.08 s
- sfx_quest_step_v01: short positive chime, 0.6 s; sfx_quest_complete_v01: happy fanfare jingle, 1.5 s; sfx_reward_v01: coins and sparkle, 1.0 s
- UI: sfx_ui_click_v01, sfx_ui_select_v01, sfx_ui_open_v01, sfx_ui_close_v01, sfx_ui_pickup_v01, sfx_ui_drop_v01, sfx_ui_toggle_v01, sfx_ui_dialog_next_v01 (soft wooden/bubbly UI ticks, 0.05-0.3 s) and sfx_ui_error_v01 (gentle low "bonk", not alarming, 0.3 s)
```

**Prompt langkah kaki:**

```
Create original, soft footstep sounds for a small cute chibi character in a cozy tropical island game (light steps, barefoot/sandals feel, not heavy boots).
Four surfaces, three slightly different variations each (a, b, c), so repeated walking does not sound mechanical:
- sfx_step_grass_a_v01 / _b_v01 / _c_v01: soft step on short grass
- sfx_step_dirt_a_v01 / _b_v01 / _c_v01: step on packed dirt path
- sfx_step_sand_a_v01 / _b_v01 / _c_v01: step on soft beach sand
- sfx_step_wood_a_v01 / _b_v01 / _c_v01: step on a wooden dock plank, light hollow tap
Each 0.12-0.25 s, a single step, no silence before the sound, short natural tail, consistent loudness across all 12 files (about -20 LUFS, peak at or below -1 dBFS).
Deliver each as a separate mono WAV, 44.1 kHz, 16-bit.
```

## 13. Aset UI Pack 02 Batch P untuk Settings

Sudah ada di paket UI Asset Pack 02 (lokal, di luar repo), dengan SHA-256 di `asset-manifest.json` paket tersebut. Usage resminya: "reserved M3.8-C".

| File | Ukuran | Dipakai untuk |
|---|---|---|
| `ui_settings_v01.png` | 128×128 | Tombol Settings di menu HUD |
| `ui_music_v01.png` | 128×128 | Ikon baris Music |
| `ui_sfx_v01.png` | 128×128 | Ikon baris SFX (Ambience dapat memakai ikon Music atau teks saja; ikon ambience tidak tersedia) |
| `ui_mute_v01.png` | 128×128 | Ikon Mute All |
| `ui_slider_track_v01.png` | 128×128 | Track slider (perlu 9-slice horizontal; border ditetapkan saat import dan diverifikasi visual) |
| `ui_slider_thumb_v01.png` | 128×128 | Thumb slider |
| `ui_toggle_off_v01.png` / `ui_toggle_on_v01.png` | 160×96 | Toggle Mute |

Import mengikuti aturan art (Local only, PNG tidak ke GitHub). Fallback Public memakai bentuk polos. Batch P akan menutup sebagian BACKLOG T-73.

## 14. Rencana tes otomatis dan E2E audio

**EditMode (batchmode):**
- `AudioSettingsData`: default, clamp, konversi dB (0 → −80 dB, 1 → 0 dB), JSON round-trip, data rusak atau versi asing → default.
- Preferensi memakai key terpisah. Envelope `lifetopia-save-1` **tidak berubah** (snapshot test schema).
- `AudioCueSet`: semua cue terisi di build Local. Cue kosong di Public tidak error.
- Pemetaan event → cue: `FarmAction` / `FishingState` / `TradeRecord` / `RewardPaid` → cue yang benar.
- Cooldown anti-spam: 5 pemicu dalam 50 ms → 1 bunyi.
- `SurfaceMap`: tile/zona → grass, dirt, sand, wood; posisi tanpa data → grass. Footstep tidak mengulang variasi yang sama dua kali berturut-turut.
- Preferensi audio: Delete & Restart (New Game) tidak menyentuh key `lifetopia.settings.audio`.

**PlayMode (batchmode):**
- `SfxPool` tidak membuat `AudioSource` baru setelah warm-up (jumlah tetap 8), dan tidak ada alokasi per bunyi.
- Crossfade MusicPlayer selesai dalam waktu yang ditentukan, track lama berhenti, tidak ada dua BGM penuh bersamaan.
- Konteks: masuk rumah → home, Night → night, keluar → kembali ke luar.
- Mute → semua group −80 dB. Unmute → kembali ke nilai slider.

**Browser E2E (Playwright, build Local):**
- Sebelum gestur pertama, AudioContext Unity `suspended` dan tidak ada error console. Setelah klik/tap, status `running`.
- Settings: geser slider, reload → nilai tetap. New Game (Delete & Restart) → nilai **tetap**, save gameplay baru.
- Mute → reload → tetap mute.
- Keyboard dan touch di panel Settings berfungsi pada 1280×720 dan 667×375 tanpa terpotong.
- Regresi: farming/fishing/market/save-compat/New Game/perf tetap lulus. Ukuran `Build/` dicek terhadap §7.
- Footstep: berjalan di rumput, jalan tanah, pantai, dan dermaga memicu cue permukaan yang benar (dibaca dari log debug di build lokal, bukan dari speaker).
- **Tidak bisa dibuktikan otomatis:** suara benar-benar keluar dari speaker, kualitas mix, dan iOS Silent Mode. Bagian ini masuk checklist uji founder di perangkat nyata.
- Checklist perangkat nyata: iPhone Silent Mode on/off (SFX diam; status BGM sesuai hasil pengukuran §6), RAM di iPhone/Android, crossfade terdengar halus, langkah kaki tidak terlalu keras.

---

## Yang dibutuhkan dari founder sebelum M3.8-C dimulai

1. **Audio Asset Pack 01** sesuai §12, berisi 52 file inti WAV (+1 opsional) + `audio-manifest.json` + `LICENSE-SOURCE.txt`.
2. Master prompt produksi dari ChatGPT.
3. Instruksi eksplisit untuk mulai implementasi M3.8-C.

Keputusan Silent Mode, BGM pantai, langkah kaki, crossfade, batas ukuran, penyimpanan preferensi, Batch P, dan lokasi penyimpanan audio **sudah disetujui** (lihat bagian keputusan founder di atas).
