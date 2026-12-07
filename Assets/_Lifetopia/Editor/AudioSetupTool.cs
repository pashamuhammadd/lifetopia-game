using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Lifetopia.Audio;
using Lifetopia.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Lifetopia.EditorTools
{
    /// <summary>
    /// M3.8-C setup (Editor only, run once from the menu or through the Unity MCP):
    /// - Audio import settings for the LOCAL audio folder (Assets/_Lifetopia/Audio, not in Git):
    ///   BGM stereo CompressedInMemory (load in background, no preload); ambience mono CompressedInMemory;
    ///   SFX/UI/footsteps mono DecompressOnLoad (low latency, silent with the iPhone ring switch). Never Streaming.
    /// - The LOCAL cue set (Data/LocalAudio/AudioCueSet_Local.asset) mapping every cue to its clip with calibration.
    /// - The tracked AudioMixer (Settings/Audio/LifetopiaMixer.mixer): Master → Music / Ambience / SFX with exposed
    ///   volumes MasterVol, MusicVol, AmbienceVol, SfxVol. Unity has no public API to build a mixer, so this uses the
    ///   Editor's internal AudioMixerController through reflection (Editor only, never in a build).
    /// - UI Asset Pack 02 Batch P sprites (local) added to the local UI skin.
    /// </summary>
    public static class AudioSetupTool
    {
        public const string AudioRoot = "Assets/_Lifetopia/Audio";
        public const string CueSetPath = "Assets/_Lifetopia/Data/LocalAudio/AudioCueSet_Local.asset";
        public const string MixerPath = "Assets/_Lifetopia/Settings/Audio/LifetopiaMixer.mixer";
        public const string BatchPFolder = "Assets/_Lifetopia/Art/UIPack02/BatchP";
        public const string UiSkinPath = "Assets/_Lifetopia/Data/LocalArt/UiSkinPack02.asset";

        /// <summary>File stem (without _v01.wav) → cue, base volume, pitch jitter, cooldown (calibration v1, M3.8-C).</summary>
        private static readonly (string stem, AudioCue cue, float volume, float jitter, float cooldown)[] Calibration =
        {
            ("bgm_village_day", AudioCue.BgmVillageDay, 0.90f, 0f, 0f),
            ("bgm_beach_day", AudioCue.BgmBeachDay, 0.90f, 0f, 0f),
            ("bgm_home", AudioCue.BgmHome, 0.90f, 0f, 0f),
            ("bgm_night", AudioCue.BgmNight, 0.90f, 0f, 0f),
            ("amb_village_day", AudioCue.AmbVillageDay, 0.85f, 0f, 0f),
            ("amb_beach_waves", AudioCue.AmbBeachWaves, 0.80f, 0f, 0f),
            ("amb_night_insects", AudioCue.AmbNightInsects, 0.75f, 0f, 0f),
            ("amb_home_interior", AudioCue.AmbHomeInterior, 1.00f, 0f, 0f),
            ("sfx_farm_till", AudioCue.FarmTill, 0.70f, 0.04f, 0.10f),
            ("sfx_farm_plant", AudioCue.FarmPlant, 0.65f, 0.04f, 0.10f),
            ("sfx_farm_water", AudioCue.FarmWater, 0.65f, 0.03f, 0.10f),
            ("sfx_farm_harvest", AudioCue.FarmHarvest, 0.70f, 0.03f, 0.10f),
            ("sfx_fish_cast", AudioCue.FishCast, 0.65f, 0.02f, 0.10f),
            ("sfx_fish_splash", AudioCue.FishSplash, 0.65f, 0.03f, 0.10f),
            ("sfx_fish_bite", AudioCue.FishBite, 0.75f, 0f, 0.10f),
            ("sfx_fish_reel_loop", AudioCue.FishReelLoop, 0.40f, 0f, 0f),
            ("sfx_fish_catch", AudioCue.FishCatch, 0.75f, 0f, 0.30f),
            ("sfx_fish_fail", AudioCue.FishFail, 0.65f, 0f, 0.30f),
            ("sfx_fish_cancel", AudioCue.FishCancel, 0.60f, 0f, 0.20f),
            ("sfx_market_buy", AudioCue.MarketBuy, 0.70f, 0f, 0.08f),
            ("sfx_market_sell", AudioCue.MarketSell, 0.70f, 0f, 0.08f),
            ("sfx_coin", AudioCue.Coin, 0.70f, 0.03f, 0.08f),
            ("sfx_door_open", AudioCue.DoorOpen, 0.60f, 0f, 0.30f),
            ("sfx_door_close", AudioCue.DoorClose, 0.60f, 0f, 0.30f),
            ("sfx_house_place", AudioCue.HousePlace, 0.65f, 0.03f, 0.10f),
            ("sfx_house_rotate", AudioCue.HouseRotate, 0.60f, 0.03f, 0.10f),
            ("sfx_house_store", AudioCue.HouseStore, 0.60f, 0.03f, 0.10f),
            ("sfx_npc_talk", AudioCue.NpcTalk, 0.55f, 0.02f, 0.15f),
            ("sfx_quest_step", AudioCue.QuestStep, 0.70f, 0f, 0.30f),
            ("sfx_quest_complete", AudioCue.QuestComplete, 0.80f, 0f, 0.50f),
            ("sfx_reward", AudioCue.Reward, 0.70f, 0f, 0.50f),
            ("sfx_day_start", AudioCue.DayStart, 0.60f, 0f, 2.00f),
            ("sfx_step_grass", AudioCue.StepGrass, 0.30f, 0f, 0.12f),
            ("sfx_step_sand", AudioCue.StepSand, 0.32f, 0f, 0.12f),
            ("sfx_step_wood", AudioCue.StepWood, 0.30f, 0f, 0.12f),
            ("sfx_ui_click", AudioCue.UiClick, 0.50f, 0.02f, 0.10f),
            ("sfx_ui_select", AudioCue.UiSelect, 0.45f, 0.02f, 0.08f),
            ("sfx_ui_open", AudioCue.UiOpen, 0.50f, 0f, 0.15f),
            ("sfx_ui_close", AudioCue.UiClose, 0.50f, 0f, 0.15f),
            ("sfx_ui_pickup", AudioCue.UiPickup, 0.50f, 0.02f, 0.08f),
            ("sfx_ui_drop", AudioCue.UiDrop, 0.50f, 0.02f, 0.08f),
            ("sfx_ui_error", AudioCue.UiError, 0.50f, 0f, 0.40f),
            ("sfx_ui_toggle", AudioCue.UiToggle, 0.50f, 0f, 0.10f),
            ("sfx_ui_dialog_next", AudioCue.UiDialogNext, 0.45f, 0f, 0.10f),
        };

        [MenuItem("Lifetopia/Audio/1. Apply Audio Import Settings")]
        public static void ApplyImportSettings()
        {
            int n = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is AudioImporter imp)) continue;
                string folder = Path.GetFileName(Path.GetDirectoryName(path));
                bool music = folder == "BGM";
                bool amb = folder == "Ambience";
                bool loopTrack = music || amb;
                imp.forceToMono = !music;
                imp.loadInBackground = loopTrack;
                imp.ambisonic = false;
                AudioImporterSampleSettings s = imp.defaultSampleSettings;
                s.loadType = loopTrack ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                // Web AAC size depends only on duration x quality step (~96/128/160 kbit/s, measured M3.8-C);
                // 0.1 = lowest step (96 kbit/s) for the long loops to stay near the download budget.
                s.quality = loopTrack ? 0.1f : 0.6f;
                s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                s.preloadAudioData = !loopTrack;
                imp.defaultSampleSettings = s;
                // The pack is loudness-calibrated (LUFS): Unity's default "Normalize" would raise every clip to
                // full scale and undo that, so it is switched off (no public API; serialized field).
                var so = new SerializedObject(imp);
                SerializedProperty normalize = so.FindProperty("m_Normalize");
                if (normalize != null) { normalize.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
                // Web encodes AAC from these default settings (a WebGL override is not kept by Unity).
                imp.SaveAndReimport();
                n++;
            }
            Debug.Log($"[Lifetopia] Audio import settings applied to {n} clips.");
        }

        [MenuItem("Lifetopia/Audio/2. Build Local Cue Set")]
        public static void BuildLocalCueSet()
        {
            var clips = new Dictionary<string, AudioClip>();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                string stem = Path.GetFileNameWithoutExtension(path);
                if (stem.EndsWith("_v01", StringComparison.Ordinal)) stem = stem.Substring(0, stem.Length - 4);
                if (clip != null) clips[stem] = clip;
            }
            var entries = new List<AudioCueSet.Entry>();
            var missing = new List<string>();
            foreach (var c in Calibration)
            {
                if (!clips.TryGetValue(c.stem, out AudioClip clip)) { missing.Add(c.stem); continue; }
                entries.Add(new AudioCueSet.Entry { cue = c.cue, clip = clip, volume = c.volume, pitchJitter = c.jitter, cooldown = c.cooldown });
            }
            EnsureFolder(Path.GetDirectoryName(CueSetPath).Replace('\\', '/'));
            var set = AssetDatabase.LoadAssetAtPath<AudioCueSet>(CueSetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<AudioCueSet>();
                AssetDatabase.CreateAsset(set, CueSetPath);
            }
            set.SetEntries(entries.ToArray());
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            var problems = new List<string>();
            set.Validate(problems);
            Debug.Log($"[Lifetopia] Local cue set: {entries.Count} entries, missing files: {(missing.Count == 0 ? "none" : string.Join(", ", missing))}; " +
                      $"validation: {(problems.Count == 0 ? "OK" : string.Join(" | ", problems))}");
        }

        [MenuItem("Lifetopia/Audio/3. Create Mixer")]
        public static void CreateMixer()
        {
            if (AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) != null)
            {
                Debug.Log("[Lifetopia] Mixer already exists: " + MixerPath + " " + DescribeMixer(AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath)));
                return;
            }
            EnsureFolder(Path.GetDirectoryName(MixerPath).Replace('\\', '/'));
            Assembly editor = typeof(Editor).Assembly;
            Type controllerType = editor.GetType("UnityEditor.Audio.AudioMixerController", true);
            Type groupType = editor.GetType("UnityEditor.Audio.AudioMixerGroupController", true);
            Type pathType = editor.GetType("UnityEditor.Audio.AudioGroupParameterPath", true);
            Type exposedType = editor.GetType("UnityEditor.Audio.ExposedAudioParameter", true);
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

            object mixer = controllerType.GetMethod("CreateMixerControllerAtPath", all).Invoke(null, new object[] { MixerPath });
            object master = controllerType.GetProperty("masterGroup", all).GetValue(mixer);
            MethodInfo createGroup = controllerType.GetMethod("CreateNewGroup", all);
            MethodInfo addChild = controllerType.GetMethod("AddChildToParent", all);
            MethodInfo addExposed = controllerType.GetMethod("AddExposedParameter", all);
            MethodInfo volumeGuid = groupType.GetMethod("GetGUIDForVolume", all);
            PropertyInfo exposedProp = controllerType.GetProperty("exposedParameters", all);

            var groups = new List<(object group, string param)> { (master, AudioManager.MasterParam) };
            foreach ((string name, string param) in new[] { ("Music", AudioManager.MusicParam), ("Ambience", AudioManager.AmbienceParam), ("SFX", AudioManager.SfxParam) })
            {
                object g = createGroup.Invoke(mixer, new object[] { name, false });
                addChild.Invoke(mixer, new[] { g, master });
                groups.Add((g, param));
            }
            foreach ((object g, string param) in groups)
            {
                object guid = volumeGuid.Invoke(g, null);
                object path = Activator.CreateInstance(pathType, all, null, new[] { g, guid }, null);
                addExposed.Invoke(mixer, new[] { path });
                // Rename the newest exposed parameter.
                var arr = (Array)exposedProp.GetValue(mixer);
                for (int i = 0; i < arr.Length; i++)
                {
                    object e = arr.GetValue(i);
                    FieldInfo guidField = exposedType.GetField("guid", all);
                    FieldInfo nameField = exposedType.GetField("name", all);
                    if (guidField.GetValue(e).Equals(guid))
                    {
                        nameField.SetValue(e, param);
                        arr.SetValue(e, i);
                    }
                }
                exposedProp.SetValue(mixer, arr);
            }
            EditorUtility.SetDirty((UnityEngine.Object)mixer);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Lifetopia] Mixer created: " + MixerPath + " " + DescribeMixer(AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath)));
        }

        public static string DescribeMixer(AudioMixer mixer)
        {
            if (mixer == null) return "(none)";
            var parts = new List<string>();
            foreach (AudioMixerGroup g in mixer.FindMatchingGroups("")) parts.Add(g.name);
            var ps = new List<string>();
            foreach (string p in new[] { AudioManager.MasterParam, AudioManager.MusicParam, AudioManager.AmbienceParam, AudioManager.SfxParam })
                ps.Add(p + (mixer.GetFloat(p, out float v) ? "=" + v.ToString("0.0") : " MISSING"));
            return "groups: " + string.Join(", ", parts) + "; params: " + string.Join(", ", ps);
        }

        [MenuItem("Lifetopia/Audio/4. Import Batch P Into Local UI Skin")]
        public static void ImportBatchP()
        {
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>(UiSkinPath);
            if (skin == null) { Debug.LogError("[Lifetopia] Local UI skin not found: " + UiSkinPath); return; }
            int n = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { BatchPFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter t)) continue;
                t.textureType = TextureImporterType.Sprite;
                t.spriteImportMode = SpriteImportMode.Single;
                t.spritePixelsPerUnit = 100f;
                t.alphaIsTransparency = true;
                t.mipmapEnabled = false;
                t.filterMode = FilterMode.Bilinear;
                t.textureCompression = TextureImporterCompression.Uncompressed;
                t.spriteBorder = path.EndsWith("ui_slider_track_v01.png", StringComparison.Ordinal) ? new Vector4(30, 30, 30, 30) : Vector4.zero;
                t.SaveAndReimport();
                n++;
            }
            Sprite S(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(BatchPFolder + "/" + name);
            skin.EditorUpsertIcon(UiIcon.Settings, S("ui_settings_v01.png"));
            skin.EditorUpsertIcon(UiIcon.Music, S("ui_music_v01.png"));
            skin.EditorUpsertIcon(UiIcon.Sfx, S("ui_sfx_v01.png"));
            skin.EditorUpsertIcon(UiIcon.Mute, S("ui_mute_v01.png"));
            skin.EditorUpsertIcon(UiIcon.SliderThumb, S("ui_slider_thumb_v01.png"));
            skin.EditorUpsertIcon(UiIcon.ToggleOn, S("ui_toggle_on_v01.png"));
            skin.EditorUpsertIcon(UiIcon.ToggleOff, S("ui_toggle_off_v01.png"));
            Sprite track = S("ui_slider_track_v01.png");
            skin.EditorUpsertFrame(new UiSkin.Frame { role = UiFrame.SliderTrack, normal = track, pressed = track, disabled = track, pixelsPerUnitMultiplier = 2.5f });
            EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Lifetopia] Batch P: {n} sprites imported; skin updated (icons Settings/Music/Sfx/Mute/SliderThumb/ToggleOn/ToggleOff, frame SliderTrack).");
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
