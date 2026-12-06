# M3.8-B Revisi 2 — spesifikasi aset fishing menyamping (Animation Pack 03)

Status (6 Desember 2026): **aset diterima sebagai Animation Pack 03 (BatchR) dan sudah diintegrasikan** (PPU 60; hasil dan perbedaan dari spesifikasi ini ada di `M3-08-B-character-gameplay-animation.md`, bagian Revisi 2). Latar belakang awal: Animation Pack 02 hanya punya fishing arah bawah, dan memutar/membalik frame depan dilarang founder, jadi diperlukan paket sprite baru.

Kode sudah siap: begitu frame `r` (dan rod tip `rodTipsRight`) diisi di `CharacterActionSet_PlayerMale`, pemain otomatis memakai pose kanan karena bobber dermaga ada di kanan. Kode yang sama juga memakai frame `l`/`u` bila nanti ada spot memancing di arah lain. Tidak perlu perubahan kode.

## Yang dibutuhkan (wajib: arah kanan)
| Clip | Arah | Frame | fps | Loop | Kontak | Catatan pose |
|---|---|---|---|---|---|---|
| cast | r | 4 | diregangkan ke 0,3 s (13,3 fps) | tidak | frame 2 | 00 ancang-ancang: joran ke belakang di atas bahu; 01 joran tegak; 02 ayunan ke depan; 03 follow-through, joran menunjuk depan-atas |
| wait | r | 3 | 4 | ya | — | joran dipegang ke depan ±30° di atas horizontal, ujung naik-turun 1–2 px |
| reel | r | 4 | 10 | ya | — | joran lebih tegak, badan sedikit condong ke belakang, tangan depan memutar reel |
| catch | r | 4 | 10 | tidak (frame terakhir ditahan) | frame 2 | mengangkat ikan (ikan karang oranye di tangan), senyum; joran boleh di tangan satunya atau disandarkan |
| fail | r | 3 | 10 | tidak (ditahan) | — | joran turun perlahan, bahu turun, ekspresi kecewa ringan |

Total **18 PNG**. Opsional nanti: `l` (18 PNG) yang digambar sendiri, bukan hasil mirror, karena rambut/pakaian bisa asimetris.

## Spesifikasi teknis (sama dengan Pack 02)
- PNG RGBA 128x128, background transparan, margin transparan minimal 2 px di semua sisi.
- Titik kaki di piksel (64, 112) dari kiri-atas → Unity pivot (0,5; 0,125), PPU 64.
- Badan **identik** dengan idle kanan pemain sekarang (`char_player_male_idle_r_00_v01.png`): kepala, rambut, kaos krem, celana pendek cokelat, sepatu bot, proporsi, garis luar, palet dan cahaya sama. Bbox badan idle samping kira-kira x 35..94, y 5..115.
- Kaki tidak bergeser antar frame (tidak ada foot drift), tanpa bayangan tanah, tanpa teks.
- **Jangan menggambar tali pancing, kail atau bobber.** Tali dan bobber digambar oleh game dari ujung joran.
- Joran dipendekkan agar muat di sel (panjang ±60–70 px), ujung joran harus terlihat jelas (1 piksel terang/gelap di ujung).
- Tangan: kedua tangan menggenggam gagang joran di depan dada/perut, sekitar piksel (70–86, 70–80). Tangan yang dekat kamera menutupi gagang, tangan jauh sebagian tertutup badan.

## Target ujung joran (koordinat piksel kiri-atas; x maks 124)
| Frame | Ujung joran kira-kira |
|---|---|
| cast_r_00 | (30, 14) di belakang kepala |
| cast_r_01 | (68, 6) di atas kepala |
| cast_r_02 | (112, 22) |
| cast_r_03 | (122, 50) |
| wait_r_00..02 | (122, 52) / (122, 50) / (122, 53) |
| reel_r_00..03 | (116, 36) / (118, 42) / (116, 38) / (118, 44) |
| catch_r_00..03 | boleh tanpa tali; bila joran terlihat, catat ujungnya |
| fail_r_00..02 | (121, 60) / (119, 72) / (114, 84) |

Rumus offset Unity (dari kaki, unit dunia): x = (tipX − 64) / 64, y = (112 − tipY) / 64. Contoh (122, 52) → (0,906; 0,938).

Sertakan `asset-manifest.json` seperti Pack 02: per frame `path, width, height, alpha_bbox_top_left, sha256, action, direction, frame, fps, loop, contact, hand_image_top_left_px, rod_tip_image_top_left_px, rod_tip_offset_world`.

Nama file: `RuntimeAssets/BatchU/Player/<action>/r/char_player_male_<action>_r_<nn>_v01.png` (nn = 00, 01, …).

## Prompt siap tempel untuk ChatGPT
```
Create Animation Pack 03 for my 2D game Lifetopia World (Chibi Tropical Cozy style, orthographic top-down with fixed oblique perspective).
Attached: the player's RIGHT-facing idle sprite (char_player_male_idle_r_00_v01.png, 128x128) and the existing down-facing fishing frames for reference.

Draw NEW right-facing fishing frames of the SAME character. Keep the head, hair, face, beige shirt, brown shorts, boots, proportions, outline weight, palette and lighting identical to the attached right-facing idle sprite. Do not rotate or mirror the front-facing frames; draw a true side (profile, facing right) pose.

Clips (all facing right):
- cast: 4 frames. 00 rod raised back over the shoulder, 01 rod upright, 02 forward swing, 03 follow-through with the rod pointing forward and slightly up.
- wait: 3 frames, looping: rod held forward about 30 degrees above horizontal, the tip bobbing 1-2 px.
- reel: 4 frames, looping: rod more upright, slight lean back, front hand turning the reel.
- catch: 4 frames: lifting a small orange reef fish with a happy face (frame 2 is the moment the fish is held up).
- fail: 3 frames: rod drooping slowly, shoulders dropping, mild disappointed face.

Technical rules for EVERY frame:
- PNG, RGBA, 128x128, fully transparent background, at least 2 px transparent margin on all sides.
- Feet anchored at pixel (64,112) from the top-left in every frame; no foot drift; no ground shadow; no text.
- Same body scale as the attached idle sprite (body bounding box about x 35-94, y 5-115).
- Both hands hold the rod grip in front of the chest (around pixel 70-86, 70-80).
- Short rod (about 60-70 px long) that fits inside the cell; the rod tip must be clearly visible and stay at x <= 124.
- Do NOT draw the fishing line, hook or bobber (the game draws them from the rod tip).
- Target rod-tip pixels: cast 00 (30,14), 01 (68,6), 02 (112,22), 03 (122,50); wait (122,52), (122,50), (122,53); reel (116,36), (118,42), (116,38), (118,44); fail (121,60), (119,72), (114,84). Catch may omit the rod.

Deliver: 18 PNG files named RuntimeAssets/BatchU/Player/<action>/r/char_player_male_<action>_r_<nn>_v01.png, a contact sheet preview, and asset-manifest.json listing for each frame: path, width, height, alpha_bbox_top_left, sha256, action, direction "r", frame, fps, loop, contact, hand_image_top_left_px, rod_tip_image_top_left_px, and rod_tip_offset_world computed as x=(tipX-64)/64, y=(112-tipY)/64.
```

Setelah paket diterima: kalibrasi di Unity (skala, kaki, tangan, ujung joran vs tali), isi `right` + `rodTipsRight` di set lokal, test, build, Preview. Tidak ada perubahan kode, timing atau aturan fishing.
