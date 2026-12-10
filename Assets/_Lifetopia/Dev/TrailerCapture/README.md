# Trailer Capture (development tool)

Records raw gameplay footage of Lifetopia World as MP4 files, one clip per shot, for trailers and
submissions. The character is played automatically through the game's real systems: a virtual
gamepad drives the real Input System, and farming, fishing, market, dialogue, quests and housing
all run their normal code. Nothing is faked or AI-generated.

**Editor only.** The assembly `Lifetopia.Dev.TrailerCapture` has the define constraint
`UNITY_EDITOR` and `autoReferenced: false`. Unity never compiles it for a player build (Web,
Android, Standalone), and no game assembly references it. It needs no extra package: video is
encoded with Unity's built-in `UnityEditor.Media.MediaEncoder` (H.264 + AAC).

## Requirements

- Unity 6000.3.29f1 Editor, Windows (MediaEncoder H.264 uses Windows Media Foundation).
- The local scene `Assets/_Lifetopia/Scenes/GameplayPrototype.unity` with the integrated original
  art. That scene is local-only and is **not** in the public repository; without it the tool stops
  with `ABORT: scene not found` in the capture log.
- About 2 GB of free RAM (see [RAM safety guard](#ram-safety-guard)).

## How to record

### From the Editor menu

1. Open the project in the Unity Editor and wait for compilation to finish.
2. Menu **Lifetopia > Dev > Trailer Capture > Record All Shots**.
3. Do not use the computer while it records. Each shot runs in its own Play Mode session; the
   Editor enters and leaves Play Mode on its own until every shot is done.

Other menu items:

- **Survey (layout + stills)**: writes the scene layout, a navigation map and reference stills to
  `_work/survey` and `_work/stills`, plus a short test clip `RawFootage/_survey_test.mp4`. Use it
  after the village layout changes.
- **Abort And Restore Prefs**: stops the queue and restores the Editor PlayerPrefs backup. Use it
  if a run was interrupted.

### From the command line (unattended)

Close the Editor first, then run in PowerShell from the project folder:

```powershell
$os = Get-CimInstance Win32_OperatingSystem
$free = [math]::Round($os.FreePhysicalMemory / 1MB, 2)
if ($free -lt 2.0) { "ABORT free=$free GB"; return }

$unity = "<Unity Hub install folder>\6000.3.29f1\Editor\Unity.exe"
Start-Process -FilePath $unity -ArgumentList @(
  '-projectPath', (Get-Location).Path,
  '-executeMethod', 'Lifetopia.Dev.TrailerCapture.TrailerSession.RunFromCommandLine',
  '-trailerShots=01,02,03',
  '-logFile', 'TrailerOutput\UnityFellowship\_work\editor-run.log')
```

- `-trailerShots=` takes a comma-separated list of shot ids. Leave it out to record all 15.
- The Editor opens with a window (it is not `-batchmode`: recording needs the Game view), records,
  restores the prefs and quits on its own.
- `Start-Process` keeps Unity as a separate Windows process, so it survives if the terminal or
  agent that launched it is closed.

## Recording configuration

| Setting | Value | Where |
|---|---|---|
| Resolution | 1920x1080 (Game view set automatically) | `TrailerSession.Width/Height` |
| Frame rate | 60 fps, fixed step (`Time.captureFramerate`), no dropped frames | `TrailerSession.Fps` |
| Video | H.264 High, target 24 Mbps, keyframe every 60 frames | `TrailerDriver.VideoBitRate`, `TrailerRecorder` |
| Audio | AAC stereo 48 kHz from `AudioRenderer` (offline, in sync) | `TrailerRecorder` |
| Music | Music bus set to 0; gameplay SFX and ambience stay | `TrailerDriver.Setup` |
| Scene | `Assets/_Lifetopia/Scenes/GameplayPrototype.unity` | `TrailerSession.ScenePath` |

Recording runs slower than real time (about 2x), which is normal: each frame is rendered and
encoded before the game advances by exactly 1/60 s.

During a shot the driver also:

- turns off the dev overlays (time, farm and inventory debug tools) and keyboard hints,
- hides the HUD for cinematic shots and keeps it for gameplay shots,
- turns the screen-space overlay canvases into camera canvases so the HUD is in the frame,
- disables real mouse, keyboard, touch and gamepads (only the virtual pad moves the player),
- disables saving and pause-on-focus-loss.

## Shot list

Shots live in `TrailerShots.Gameplay.cs`; ids and dispatch in `TrailerShots.cs`.

| Id | File | HUD | Content |
|---|---|---|---|
| 01 | 01_Village_Overview.mp4 | off | Camera glide over the village down to the beach |
| 02 | 02_Character_Exploration.mp4 | off | Free walk along the village paths |
| 03 | 03_Farming_Hoe.mp4 | on | Till three plots with the hoe |
| 04 | 04_Farming_Planting.mp4 | on | Plant three seed types (plots tilled off-camera) |
| 05 | 05_Farming_Watering.mp4 | on | Water three planted plots |
| 06 | 06_Farming_Harvest.mp4 | on | Harvest ripe crops (growth skipped off-camera) |
| 07 | 07_Fishing_Casting.mp4 | on | Walk onto the dock and cast |
| 08 | 08_Fishing_Minigame.mp4 | on | Bite, timing minigame, catch |
| 09 | 09_Market_Trading.mp4 | on | Sell and buy at Rio's Market |
| 10 | 10_NPC_Interaction.mp4 | on | Dialogue with Maya |
| 11 | 11_Quest_Completion.mp4 | on | Final Island Starter step and reward (quest set to last step off-camera) |
| 12 | 12_House_Interior.mp4 | on | Enter the cottage and walk around |
| 13 | 13_Furniture_Decoration.mp4 | on | Decorate mode: place three furniture items |
| 14 | 14_Beach_Exploration.mp4 | off | Walk along the beach |
| 15 | 15_Day_Night_Cycle.mp4 | off | Time-lapse from afternoon to night |

To add a shot: write an `IEnumerator` in `TrailerShots.Gameplay.cs`, add a `case` in
`CreateShotPartial`, add its id to `TrailerShots.AllIds`. Call `d.BeginClip(file, hud)` after the
setup and `d.EndClip(null, notes)` at the end; keep about 2 s before and after the main action.

## Output directory

Everything goes to `TrailerOutput/UnityFellowship/` in the project root (outside `Assets`):

| Path | Content |
|---|---|
| `RawFootage/*.mp4` | The clips |
| `_work/results/<clip>.json` | Per clip: frames, duration, audio level, console errors, notes |
| `_work/capture-log.txt` | Run log (start/end of each shot, audio diagnostics, errors) |
| `_work/editor-prefs-backup*.json` | Backup of the Editor PlayerPrefs (save slots and audio settings) |
| `_work/survey`, `_work/stills` | Survey output |

`TrailerOutput/` is in `.gitignore`. The footage shows original art: never commit or upload it to
the public repository.

## Save data safety

The tool never touches a player's real save on a device. In the Editor it:

1. backs up the Editor PlayerPrefs keys `lifetopia.save.*` and `lifetopia.settings.audio` to
   `_work/editor-prefs-backup.json`,
2. clears them before each shot so every shot starts from the same new game,
3. disables saving during the shot,
4. restores the backup when the queue ends, then renames the file to
   `editor-prefs-backup.restored-<time>.json`.

If a run is interrupted, the backup is kept and is restored on the next run or with
**Abort And Restore Prefs**.

## RAM safety guard

The project targets an 8 GB laptop. Before starting Unity for a recording or a compile check:

- check free memory and **abort below 2.0 GB** (the PowerShell snippet above);
- run only one Unity instance at a time, and never a Web build at the same time;
- record shots one by one (`-trailerShots=03`) if memory is tight; each shot already runs in its
  own Play Mode session;
- close browsers and heavy tools before recording, and run video checks after Unity has quit.

## Troubleshooting

| Symptom | Cause and fix |
|---|---|
| `ABORT: scene not found` | The local `GameplayPrototype` scene is missing on this machine. |
| A shot fails with `TimeoutException` / `stuck` in the log | The layout changed (a path is blocked or an object moved). Run **Survey**, check `_work/survey/navmap-0.5.txt`, adjust the coordinates in the shot. |
| `screen is ... not 1920x1080` warning | The Game view could not be resized; open the Game view once and run again. |
| Silent audio (`audioPeak` 0 in the result JSON) | Game view **Mute Audio** was on (the tool turns it off for the run), or no sound was playing. `capture-log.txt` lists listeners and playing sources. |
| Prefs not restored after a crash | Menu **Abort And Restore Prefs**. |
| Unity closes during an unattended run | Not enough RAM; record fewer shots per run. |

## Files

| File | Role |
|---|---|
| `TrailerSession.cs` | Queue, scene, Game view size, prefs backup/restore, menu and command line |
| `TrailerDriver.cs` | Per-shot runtime driver: setup, HUD, walking, interaction, clip start/end |
| `TrailerRecorder.cs` | Frame and audio capture into MP4 |
| `TrailerPilot.cs` | Virtual gamepad and navigation grid (A*) |
| `TrailerShots.cs` | Shot ids, survey |
| `TrailerShots.Gameplay.cs` | The 15 shots |
