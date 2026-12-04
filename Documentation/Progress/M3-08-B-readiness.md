# M3.8-B Character & Gameplay Animation — laporan kesiapan (5 Desember 2026)

Status: **belum dimulai.** Dokumen ini adalah inventaris dan spesifikasi kebutuhan aset. Belum ada animasi baru yang diimplementasikan. Mulai hanya atas instruksi founder setelah Animation Asset Pack siap.

Semua path aset di bawah adalah **file lokal** (di-exclude dari Git). Path relatif terhadap `Assets/_Lifetopia/`.

## 1. Sprite pemain saat ini
| Item | Nilai (diukur dari file + `.meta`) |
|---|---|
| Animation set | `Data/Characters/anim_player_male_a0.asset` (`CharacterAnimationSet`, lokal) |
| Frame idle | `Art/Characters/Frames/idle/{d,l,r,u}/char_player_male_idle_{dir}_{00..03}_v01.png`: 4 frame per arah, 16 file |
| Frame walk | `Art/Characters/Frames/walk/{d,l,r,u}/char_player_male_walk_{dir}_{00..07}_v01.png`: 8 frame per arah, 32 file |
| Fallback statis | `Art/Characters/char_player_male_idle_d_v01.png` (A0-01) |
| Dimensi | 128 × 128 px per frame, PNG RGBA |
| PPU | 64, sehingga 1 sel = 2 × 2 unit dunia |
| Pivot | (0,5; 0,125): kaki berada 16 px dari bawah (custom pivot, sama di semua frame) |
| Filter | Bilinear. Tekstur RGBA32 tanpa kompresi (keputusan M3.8-D) |
| Arah | D, L, R, U sebagai sprite terpisah (tidak di-mirror) |
| Frame rate | Idle **4 fps**. Walk **12 fps** (nilai di asset; default kode 9) |
| Kualitas (backlog) | Walk terdiri dari 4 key pose × 2 slot (A-1). Idle memakai napas prosedural dengan 3 state (A-2). A0-02 adalah re-rendition dari A0-01 (A-3) |

## 2. Mekanisme `SpriteCharacterView` (`Scripts/Player/SpriteCharacterView.cs`)
- Membaca arah dari `PlayerFacing`. Arah terakhir dipertahankan saat berhenti.
- **Walk** hanya diputar bila ada input gerak **dan** kecepatan Rigidbody ≥ 0,5 unit/s (`minWalkSpeed`). Mendorong tembok tetap menampilkan idle, dengan debounce 0,08 s agar tidak berkedip.
- Frame dipilih di `LateUpdate` lewat `SpriteFrameMath.FrameIndex` (berbasis waktu dan loop). Clip yang tidak ada jatuh ke idle, lalu ke idle Down (`SpriteFrameMath.ResolveClip`).
- Sprite tidak pernah di-mirror, digoyang, atau di-scale untuk memalsukan gerak.
- **State saat ini hanya 2: Idle dan Walk** (× 4 arah). Belum ada state aksi.
- Feedback aksi saat ini:
  - Farming: squash-and-stretch pada plot (`FarmPlotView.Pulse`) + toast.
  - Fishing: pemain diam, ditambah tali, bobber, riak dan cipratan (`FishingView`, tanpa animasi karakter). Cast 0,3 s (`FishingConfig.castSeconds`). Spot di ujung dermaga (0; −11,5) menghadap bawah.
- Usulan untuk M3.8-B (belum dibuat):
  - Tambahkan clip **aksi sekali jalan** (one-shot) di `CharacterAnimationSet`: hoe, water, harvest, cast, wait, reel, catch.
  - Tambahkan state "Action" di `SpriteCharacterView`. Saat aksi berjalan, gerak dikunci lewat `GameplayInputGate` (pola yang sudah ada).
  - Satu frame per aksi ditandai sebagai **contact frame**. Efek gameplay (tanah dicangkul, air, panen) dipicu pada frame itu, bukan di awal tombol ditekan.
  - Durasi aksi singkat (≤ 0,6 s) agar loop tetap terasa cepat. **Aturan ekonomi, quest, dan save tidak berubah.**

## 3. Kebutuhan frame animasi (usulan, perlu persetujuan founder)
| Aksi | Arah | Frame | fps | Durasi | Contact frame | Catatan |
|---|---|---|---|---|---|---|
| Mencangkul (hoe) | D, L, R, U | 6 | 12 | 0,50 s | 03 (cangkul menyentuh tanah) | Angkat → puncak → ayun → kena (debu kecil terpisah) → tarik → kembali |
| Menyiram (water) | D, L, R, U | 6 | 10 | 0,60 s | 02–04 (air keluar) | Kaleng miring. Aliran air dibuat sebagai sprite efek terpisah, bukan dibakar ke sheet karakter |
| Memanen (harvest) | D, L, R, U | 5 | 10 | 0,50 s | 02 (tangan meraih) | Membungkuk, meraih, angkat. Buah memakai ikon item yang ada (`crop_tropical_fruit`), bukan digambar di tangan |
| Casting | D (wajib); L, R opsional | 6 | 12 | 0,50 s | 04 (lepas) | Joran dibakar di tangan. Posisi **ujung joran per frame** dicatat di manifest (untuk tali). `castSeconds` 0,3 → 0,5 s (konfigurasi, bukan ekonomi) |
| Menunggu (hold) | D | 4 (loop) | 4 | — | — | Joran dipegang dan bergoyang halus |
| Reeling | D | 4 (loop) | 10 | — | — | Selama fase timing |
| Catch / fail | D | 4 / 3 | 10 | 0,4 / 0,3 s | — | Ikan memakai sprite item yang ada. Fail opsional |
| Total pemain | | **±86 frame** | | | | 4 arah × 17 (farming) + 21 (fishing D) |

**Ukuran sel:** idle dan walk tetap 128 × 128. Aksi yang mengayun alat (hoe, cast) boleh **192 × 192** dengan **titik kaki di piksel yang sama** (x = 96, 16 px dari bawah, pivot 0,5; 0,0833). Skala karakter harus identik (PPU 64), jadi karakter tidak boleh terlihat membesar.

**Dampak ukuran build (perkiraan):**
- ±86 frame aksi + ±48 frame idle NPC, dalam RGBA32.
- Memori tekstur ±10–14 MiB tanpa atlas.
- Download bertambah sekitar +1,5–3 MiB (Brotli). Perlu diukur.
- Bila terlalu besar, evaluasi ulang atlas atau kompresi khusus sheet aksi (T-1/T-23).

## 4. Sprite NPC yang tersedia (NPC Asset Pack 01, lokal)
| NPC | File | Spesifikasi | Status |
|---|---|---|---|
| Rio (pedagang) | `Art/NpcPack01/Characters/rio/char_rio_idle_{d,l,r,u}_v01.png` + `Portraits/portrait_rio_v01.png` | 128 × 128, PPU 64, pivot (0,5; 0,125), **1 frame per arah**. Portrait 256 × 256 | Di game: (10,05; 1,55) di depan kios, statis (`NpcView`), menghadap pemain saat interaksi |
| Maya (penyambut, tutorial) | `.../maya/char_maya_idle_{d,l,r,u}_v01.png` + `portrait_maya_v01.png` | sama | Diimpor, **belum ditempatkan** (T-56) |
| Kai (nelayan) | `.../kai/char_kai_idle_{d,l,r,u}_v01.png` + `portrait_kai_v01.png` | sama | Diimpor, **belum ditempatkan** (T-56) |

`NpcView` hanya menukar sprite per arah. Belum ada animasi.

## 5. Rekomendasi idle NPC
- Untuk ketiga NPC: **4 frame per arah, 4 fps, loop**, dengan kaki tetap.
  - Isinya napas halus (dada dan bahu naik 1–2 px) dan satu kedipan di frame 03.
  - Tidak ada goyang seluruh sprite dan tidak ada scale. Ini mengikuti aturan yang sama dengan pemain.
  - Total 3 × 16 = 48 frame.
- Opsi lebih hemat: D 4 frame + L/R/U 1 frame (frame yang ada). NPC kebanyakan menghadap bawah, dan arah lain hanya muncul saat berbicara dengan pemain.
- Gestur khusus (opsional, D saja, 4 frame):
  - Rio: "menawarkan barang" saat Market dibuka (T-53).
  - Maya: melambai saat pemain mendekat.
  - Kai: mengangkat joran atau ikan.
- Pemutaran idle dibuat sedikit acak per NPC (offset waktu), supaya NPC tidak bernapas serempak.

## 6. Rekomendasi posisi Maya dan Kai
Landmark desa (koordinat dunia, scene `GameplayPrototype`):

| Landmark | Posisi |
|---|---|
| Spawn pemain | (0; −2) |
| Papan Welcome/INFO | (2,4; 1,14) |
| Kios Rio | (9; 2), Rio di (10,05; 1,55) |
| Rumah | (−9; 2,6), pintu di (−9; 2,3) |
| Kebun 6 plot | x −12…−10, y −1,5…−2,5 |
| Pantai | y −8…−9 |
| Dermaga | x −1…0, y −10…−12 |
| Spot memancing | (0; −11,5) |

| NPC | Usulan | Alasan |
|---|---|---|
| **Maya** | Sekitar **(3,6; 0,4)**, di samping papan Welcome, menghadap bawah/kiri ke spawn | Penyambut pertama yang terlihat dari spawn (GDD: "temui Maya" di menit 0–1), tanpa menghalangi persimpangan jalan |
| **Kai** | Sekitar **(−2,2; −8,6)**, di pantai sebelah barat pangkal dermaga, menghadap kanan ke dermaga | Dekat aktivitas memancing tanpa menghalangi dermaga dan spot (0; −11,5) |

- Posisi final harus diverifikasi di Editor: collider kaki 0,6 × 0,3 seperti Rio, Y-sort, dan jalur jalan tetap terbuka.
- Usulan peran awal: dialog singkat saja (2–3 kalimat; Maya menyapa, Kai memberi tips memancing).
- **Quest Island Starter, hadiah, dan ekonomi tidak diubah.** Quest atau toko baru untuk Maya/Kai memerlukan keputusan founder.

## 7. Spesifikasi Animation Asset Pack (untuk dibuat lewat ChatGPT)
- **Format:** PNG RGBA, latar transparan, tanpa teks atau watermark. Untuk setiap aksi diserahkan frame terpisah **dan** sheet opsional (kolom = waktu, baris D/L/R/U).
- **Kanvas:**
  - 128 × 128 (idle, walk, harvest, water, NPC).
  - 192 × 192 untuk hoe dan cast. Titik kaki di x = 96, 16 px dari bawah.
  - Karakter **sama besar dan sama posisinya** dengan `char_player_male_idle_d_v01.png`.
- **Konsistensi:**
  - Desain karakter persis sama dengan referensi (rambut, baju, celana, warna, outline 1–2 px warna gelap hangat).
  - Proporsi chibi 2–2,5 kepala. Perspektif oblique tetap.
  - Alat sama dengan ikon item: `tool_hoe`, `tool_watering_can`, `tool_fishing_rod`.
- **Penamaan:**
  - `char_player_male_{hoe|water|harvest|cast|fishwait|reel|catch|fail}_{d|l|r|u}_{00..nn}_v01.png`.
  - NPC: `char_{rio|maya|kai}_idle_{d|l|r|u}_{00..03}_v01.png`.
  - Efek: `fx_water_stream_{00..03}_v01.png`, `fx_soil_dust_{00..03}_v01.png` (64 × 64).
- **Manifest (`asset-manifest.json`):** untuk tiap clip berisi file, arah, kanvas, pivot (px), fps, loop/one-shot, contact frame, dan untuk cast/reel `rodTip` (x, y px per frame). Sertakan juga SHA-256.
- **Struktur folder** (seperti paket sebelumnya):
  - `START-HERE.md`, `asset-manifest.json`, `asset-register.csv`, `QC.txt`, `preview.png`.
  - `RuntimeAssets/Player/<aksi>/<arah>/`, `RuntimeAssets/Npc/<nama>/`, `RuntimeAssets/Fx/`.
- **QC sebelum diserahkan:**
  - Alpha bersih tanpa halo.
  - Kaki tidak bergeser antar frame (onion skin).
  - Ukuran karakter sama dengan walk.
  - Loop mulus.
  - Tidak ada frame kosong.

### Prompt ChatGPT (siap tempel, satu aksi per percakapan agar konsisten)
> Kamu membuat animasi sprite untuk game 2D "Lifetopia World" (Chibi Tropical Cozy, perspektif oblique, outline tipis cokelat gelap). Gunakan gambar referensi terlampir sebagai desain karakter yang **tidak boleh berubah** (wajah, rambut cokelat, kaos krem, celana pendek cokelat, sepatu). Buat animasi **mencangkul (hoe)** untuk 4 arah (bawah, kiri, kanan, atas), 6 frame per arah: 00 berdiri siap, 01 angkat cangkul, 02 puncak di atas kepala, 03 cangkul menghantam tanah, 04 tarik, 05 kembali siap. Cangkul harus sama dengan ikon `tool_hoe` terlampir. Setiap frame PNG transparan 192×192 px; karakter berukuran dan berposisi **identik** dengan referensi 128×128 (kaki tepat di x=96, 16 px dari bawah kanvas). Tanpa bayangan tanah, tanpa teks, tanpa latar. Berikan juga satu sprite sheet (kolom = frame, baris = bawah/kiri/kanan/atas) dan daftar nama file `char_player_male_hoe_{d|l|r|u}_{00..05}_v01.png`.

Ganti bagian aksi untuk water (6 frame, 128 × 128, kaleng `tool_watering_can`, aliran air **tidak** digambar), harvest (5 frame, 128 × 128), dan cast/hold/reel/catch (arah bawah, 192 × 192, joran `tool_fishing_rod`, sebutkan posisi ujung joran per frame). Untuk NPC: "idle napas 4 frame per arah, kaki diam, kedip di frame 03, desain persis seperti referensi Rio/Maya/Kai".

## 8. File referensi visual yang perlu dikirim ke ChatGPT
Path relatif terhadap folder induk repo (folder saudara `lifetopia-game`):

| Untuk | File |
|---|---|
| Desain pemain (wajib) | `lifetopia-m2-a0-static/RuntimeAssets/Characters/char_player_male_idle_d_v01.png` |
| Gaya gerak dan 4 arah | `lifetopia-m2-a0-02-animation/OptionalSheets/char_player_male_idle_4dir_v01.png`, `.../char_player_male_walk_4dir_v01.png` |
| Alat | `lifetopia-gameplay-assets-01-ab/RuntimeAssets/BatchA/Items/tool_hoe.png`, `tool_watering_can.png`, `tool_fishing_rod.png`, `crop_tropical_fruit.png` |
| Ikan | `lifetopia-npc-assets-01/ReferenceReuse/fish_reef.png` |
| NPC (wajib untuk idle NPC) | `lifetopia-npc-assets-01/RuntimeAssets/Characters/{rio,maya,kai}/char_*_idle_{d,l,r,u}_v01.png` + `RuntimeAssets/Portraits/portrait_{rio,maya,kai}_v01.png` |
| Gaya keseluruhan | `lifetopia-npc-assets-01/Reference/approved-concept.png` |
| Skala di dalam game | `lifetopia-game/Documentation/Progress/M3-08-A-screenshots-local/final/1920x1080-hud.png` (screenshot lokal; jangan dipublikasikan) |
| Aturan tertulis | `lifetopia-game/Documentation/ART-BIBLE-1.0.md` bagian 04 (karakter dan animasi) |

## 9. Backlog animasi yang relevan
| ID | Isi |
|---|---|
| A-1 | Walk 8 pose unik per arah |
| A-2 | Idle 4 frame gambar tangan |
| A-3 | Satu master desain karakter |
| A-8 | NPC idle + animasi aksi |
| T-42 | Animasi hoe, siram, panen + reward melayang |
| T-46 | Animasi fishing cast/reel |
| T-53 | Napas idle Rio + gestur dagang |
| T-56 | Tempatkan Maya dan Kai |
| T-1 / T-23 | Atlas atau kompresi bila ukuran build naik |
| T-70 | Ulangi E2E setelah stripping High |
| T-45 / T-46b / T-54 | SFX, ditunda ke M3.8-C |
| V-3 | Gamepad (aksi lewat tombol South) |
| G-1 | Ukur di HP nyata setelah sheet aksi masuk |

## 10. Langkah berikutnya (setelah instruksi founder)
1. Founder membuat Animation Asset Pack dengan prompt di atas. Kirim paket lengkap dengan manifest.
2. Kalibrasi satu aksi dulu (hoe, arah D) di Editor, lalu minta persetujuan founder.
3. Setelah itu kerjakan semua aksi, idle NPC, lalu Maya dan Kai.
4. Test EditMode/PlayMode untuk state aksi, E2E browser, ukuran build, dan Preview.
