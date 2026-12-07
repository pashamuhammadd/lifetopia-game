# Lifetopia World — Audio licences and credits

Status 7 December 2026. Source of truth for deployment: `Tools/AudioLicenseRegister.json` (read by `Tools/Deploy-Web.ps1`). The audio files themselves are **not** in this repository (local only); this page records their provenance and SHA-256.

## Credits

**Instruments: GeneralUser GS by S. Christian Collins** (background music).

All other sounds: original procedural synthesis made for Lifetopia World.

The credit is also written into `version.json` (`audio.credits`) of every Local Web build that contains audio. The game has no credits screen yet; adding one is a future feature that needs a founder decision.

## GeneralUser GS 2.0.3 (soundfont used to render the 4 BGM)

| Item | Value |
|---|---|
| Version | GeneralUser GS 2.0.3 ("w/ documentation rev. 6", released 23-02-2026; SF2 INFO name "GeneralUser GS 2.0.3 BETA") |
| Official source | https://www.schristiancollins.com/generaluser (author S. Christian Collins; identical file in the author's repository `mrbumpy409/GeneralUser-GS`) |
| SHA-256 | package `GeneralUser_GS_2.0.3.zip` afc96a8f1cda270db376f0e70d43ca8f1aad4b337185ba017fc58ce9d3ff61b4; `GeneralUser-GS.sf2` 9575028c7a1f589f5770fccc8cff2734566af40cd26ed836944e9a5152688cfe; `LICENSE.txt` 7b32efefdf95ce38a043799f0659853ddc00fbaa14d8c50f0aca16b9b8b405be |
| Licence | GeneralUser GS License v2.0: "You may use GeneralUser GS without restriction for your own music creation, private or commercial." The samples "allow full use in music production, including the ability to make profit from musical recordings created with GeneralUser GS." |
| Limitation stated by the author | He cannot be 100 % sure of the origin of every sample; none come from commercial soundfonts or sample CDs, and he has received no complaints since 2000. |
| Attribution | Not required; the suggested credit above is used. |
| Distribution | The soundfont is **never** committed to GitHub or included in a Web build. Only the rendered WAVs are used. Do not hotlink the author's downloads. |
| Render tool | FluidSynth 2.6.3 (LGPL-2.1); its licence does not apply to the rendered audio. |
| Licence copy and method | Local only: `../lifetopia-audio-license-calibration/` (`source/`, `README.txt`). |

Note: this is a documented licence review, not legal advice. Founder approval of how the music sounds (GeneralUser GS Audio Acceptance 4/4) is separate from licence status.

## Provenance of the 44 runtime audio files (`Assets/_Lifetopia/Audio/`)

| File | Status | Source | SHA-256 |
|---|---|---|---|
| `Ambience/amb_beach_waves_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `1b407b37134c869c54f1ee2d5f21b4eb963857d6f6a74c05acfe174e775e3f9c` |
| `Ambience/amb_home_interior_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `95914d9238b5b253c2ba257bffef3163805a4f96219e67f297098598ade17db6` |
| `Ambience/amb_night_insects_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `911c0348de0dadd8693c566cdc75b9bd1ca20da9c2cee2a8e325d22c30d7ec3a` |
| `Ambience/amb_village_day_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `5c4ee7a3649086fec0d8601eece47d381995f7a1bfb095ea90e7f35fa8729e6e` |
| `BGM/bgm_beach_day_v01.wav` | CLEARED | GeneralUser GS 2.0.3 render of the original composition *Sunset Lullaby* (score in Audio Asset Pack 01) | `fcd9084b39c187b05a12599b8cc7bf8e228d98ec35a7b541d6cd3cd086b9d7ae` |
| `BGM/bgm_home_v01.wav` | CLEARED | GeneralUser GS 2.0.3 render of the original composition *Sunset Lullaby* (score in Audio Asset Pack 01) | `34260913364767a3841771537af490fbf6cd6b1865bc3ce734e2e5618d0596a2` |
| `BGM/bgm_night_v01.wav` | CLEARED | GeneralUser GS 2.0.3 render of the original composition *Sunset Lullaby* (score in Audio Asset Pack 01) | `b3ccee5d86e63daf0233bff26b3c480761ff2bacc5cb86ab777b992d6d6348e5` |
| `BGM/bgm_village_day_v01.wav` | CLEARED | GeneralUser GS 2.0.3 render of the original composition *Sunset Lullaby* (score in Audio Asset Pack 01) | `f7078fdacb78f71057c5e49f3124c77f9632b9065f05bcb9e8b5497158b5fabc` |
| `SFX/sfx_coin_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `e6fdc4b5a5d6654994414609c0c28e940648f47be72218173379a71fd684d594` |
| `SFX/sfx_day_start_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `0e7fbc6d13184639d72dc8fea0b985abf6d69df83effa803e01b35576ba9e1d0` |
| `SFX/sfx_door_close_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `c602d50c43982504b3bf65bd1cbe8d7c197be3c517640cf993311ff6f201cc1a` |
| `SFX/sfx_door_open_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `9644b759399d6044f669074d0359e866d6ae024527e9f9a970718be4709e0bd8` |
| `SFX/sfx_farm_harvest_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `05df2b0f93adbbcc68efb37b6e6b1ea5aacdbc76daf8f7ffb46de1c32c6ca4b6` |
| `SFX/sfx_farm_plant_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `03f53c2f3d7779a6200b77c1d67b851d837fd3e200825bf52de228c4639f947b` |
| `SFX/sfx_farm_till_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `4028c699d1a5e2160a0474ba0dc8907847446e047ef8b7b9af4398c79168b4b2` |
| `SFX/sfx_farm_water_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `113b1c1f54753f2aa74085d7017de1324d83c5ff334880470ca279a89d825d1c` |
| `SFX/sfx_fish_bite_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `b47c1fc093627a110be45bb1b31abcb67bb1a3bdb1fbed5bed58942081d2d5d5` |
| `SFX/sfx_fish_cancel_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `5c29d7b6665bd74c2f5d5ea0e1a610683ee620789952d4d395bdb78fc7ef7144` |
| `SFX/sfx_fish_cast_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `b81c882c8a9f3b10065c5b82660d3932f3a5b71844d13fe1882347a4d9b58240` |
| `SFX/sfx_fish_catch_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `d8bea49dd65aa4a78ac268a79756546fe23228df9dacc6cfed007ed8a22f96a5` |
| `SFX/sfx_fish_fail_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `e9b2f323bc2190aae44fb0791930a13b11c58cb13da6ceb161b719edce4f97d2` |
| `SFX/sfx_fish_reel_loop_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `51c68f44be51055dc58b1c7708bbb75317197467848c300fc23c085209a30d70` |
| `SFX/sfx_fish_splash_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `c6a25409653ea82523af7bab407c57719107567c3e7c64efd79470c093fd15a6` |
| `SFX/sfx_house_place_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `251f5e73a533ad749bfa224a7ccbd523a641f583eb50f7689be901a0b231a74f` |
| `SFX/sfx_house_rotate_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `77fc2846b06cb90b8e43668305484eda82b74a2c7d8826e36c07332e32f7fee8` |
| `SFX/sfx_house_store_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `a382fdf093baa00ebefa5e7115a5cdc2d61a7360f672bb6458c626e745fc1444` |
| `SFX/sfx_market_buy_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `f1ae3df195c920af40f897595280216adc3b6f93874c86f9ea82d3210eba0c3d` |
| `SFX/sfx_market_sell_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `e4ff17c9bfec52e53f84d4d91b9d402d256609513f0ea3f8c35ce08923e47280` |
| `SFX/sfx_npc_talk_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `a3c329a17ce7149d43770c151e54170d3153a6d6c3e6cab6517232e8caf5e420` |
| `SFX/sfx_quest_complete_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `7739f22c3ec4b8ba1c96fef5773b6e84d77f0d145584def7693d43d9d6451ca7` |
| `SFX/sfx_quest_step_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `9a34161ea2e43bc4f331c0d4d3603ee531f6c0773a5d62bd13633cae8a44ab00` |
| `SFX/sfx_reward_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `a305ff5e3166f66797f366f3cdb19a5c70df6cffca7607ef495e5279f4f8ba1b` |
| `SFX/sfx_step_grass_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `4a1ea0e28d542bcc0e5537033b89b5e4c41a051c015b0a1f8ea2ecc48356cbd1` |
| `SFX/sfx_step_sand_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `2ec03d95afc312880a46b5334323741330acf28af3c14b3780e753eaa9260a6a` |
| `SFX/sfx_step_wood_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `a2b1b60ebdd1e9a4ff90dbc336450cf389d1ac42352fb42efccfbc15ed04beb9` |
| `UI/sfx_ui_click_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `7632b44e9580feae6b5a341f33ffa79f59c5ac91d6c62d4d253194cd2c7a2bab` |
| `UI/sfx_ui_close_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `60f846fb073648d9d7fc3edcffccf2bcaf93bba2550e187e6613aeb768474132` |
| `UI/sfx_ui_dialog_next_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `3afe0cc3259c17e8986c12668063137bf74754a314e11cc6f4d791dfcb922a7c` |
| `UI/sfx_ui_drop_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `4d97c0e94e92cdcaadc264b54beb5553d89be6664c9c8404fa71c6cf392490b6` |
| `UI/sfx_ui_error_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `b72364865a013a65a73452ce79e79f35cdf1a9b6cb3fb22d9b0e620eaf8c0157` |
| `UI/sfx_ui_open_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `8c3c76b318e3908da4e80500adeeb6a43e702dd4b0cda78afb7f1f27474ed28f` |
| `UI/sfx_ui_pickup_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `399ac3cc414ca765e306d9fc45e1981f347d35dd1e55299f668298af658bf31c` |
| `UI/sfx_ui_select_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `5ae4ee18cf48342d7fdfdf2477e412245a9311328113c2caed5834a550bdd89a` |
| `UI/sfx_ui_toggle_v01.wav` | CLEARED | Audio Asset Pack 01 v0.3: original procedural synthesis, no external samples | `98844280a8bbf6f982cad7552c8609a8f8798d35497c301ede74ec45fedfed21` |

## Retired (never distribute)

TimGM6mb renders that were active until 7 December 2026. TimGM6mb is GPL-2 without an output exception and its sample provenance is only stated generally, so distribution rights cannot be confirmed. They stay in the register as NOT_CLEARED so that a build containing them is refused. Backup outside the repository.

| File | SHA-256 |
|---|---|
| `BGM/bgm_beach_day_v01.wav` (TimGM6mb) | `0df9180ba390561e10d7b8e99863a129bb15a5ae15fbcb7e063ba44b2878f034` |
| `BGM/bgm_home_v01.wav` (TimGM6mb) | `5466fcbf94a828c349342bee4a5f341aa50a00b71b95717cb5eab571fd936049` |
| `BGM/bgm_night_v01.wav` (TimGM6mb) | `ccc0df6eb46e8f07213413598c33494784b825499630d17c47eb5d7b403982bd` |
| `BGM/bgm_village_day_v01.wav` (TimGM6mb) | `b30c9895954400d5c00549268a71e264955259ec3ca0d3ffc5654127121376f8` |
