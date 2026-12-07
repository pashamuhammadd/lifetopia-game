using System.Collections.Generic;
using System.Reflection;
using Lifetopia.Audio;
using Lifetopia.Farming;
using Lifetopia.Fishing;
using Lifetopia.Housing;
using Lifetopia.SaveSystem;
using Lifetopia.UI;
using NUnit.Framework;
using UnityEngine;

namespace Lifetopia.Tests
{
    /// <summary>M3.8-C audio: preferences, rules and mappings (pure logic, no sound needed).</summary>
    public class AudioTests
    {
        private sealed class MemoryStore : IAudioPrefsStore
        {
            public string Json;
            public int Writes;
            public string Read() => Json;
            public bool Write(string json) { Json = json; Writes++; return true; }
        }

        // ---- Preferences --------------------------------------------------------------------------------------

        [Test]
        public void Defaults_AreFounderCalibration()
        {
            AudioSettingsData d = AudioSettingsData.Default;
            Assert.AreEqual(0.65f, d.music, 1e-5f);
            Assert.AreEqual(0.45f, d.ambience, 1e-5f);
            Assert.AreEqual(0.80f, d.sfx, 1e-5f);
            Assert.IsFalse(d.muted);
            Assert.AreEqual(AudioSettingsData.CurrentVersion, d.version);
        }

        [Test]
        public void Json_RoundTrip_KeepsValues()
        {
            AudioSettingsData d = AudioSettingsData.Default.WithVolume(AudioBus.Music, 0.3f).WithVolume(AudioBus.Sfx, 0.1f).WithMuted(true);
            Assert.IsTrue(AudioSettingsData.TryParse(d.ToJson(), out AudioSettingsData back));
            Assert.AreEqual(d, back);
            StringAssert.Contains("\"music\":0.3", d.ToJson());
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("not json")]
        [TestCase("{")]
        [TestCase("{}")]
        [TestCase("{\"version\":2,\"music\":0.5,\"ambience\":0.5,\"sfx\":0.5,\"muted\":false}")]
        [TestCase("{\"version\":1,\"music\":0.5,\"sfx\":0.5,\"muted\":false}")]
        [TestCase("{\"version\":1,\"music\":\"loud\",\"ambience\":0.5,\"sfx\":0.5,\"muted\":false}")]
        [TestCase("[1,2,3]")]
        public void CorruptOrUnknown_FallsBackToDefaults(string json)
        {
            Assert.IsFalse(AudioSettingsData.TryParse(json, out AudioSettingsData d));
            Assert.AreEqual(AudioSettingsData.Default, d);
        }

        [Test]
        public void OutOfRange_IsClamped()
        {
            Assert.IsTrue(AudioSettingsData.TryParse("{\"version\":1,\"music\":5,\"ambience\":-2,\"sfx\":0.25,\"muted\":true}", out AudioSettingsData d));
            Assert.AreEqual(1f, d.music);
            Assert.AreEqual(0f, d.ambience);
            Assert.AreEqual(0.25f, d.sfx, 1e-5f);
            Assert.IsTrue(d.muted);
            Assert.AreEqual(1f, AudioSettingsData.Default.WithVolume(AudioBus.Ambience, 9f).ambience);
            Assert.AreEqual(0f, AudioSettingsData.Default.WithVolume(AudioBus.Ambience, float.NaN).ambience);
        }

        [Test]
        public void Mute_KeepsSliderValues_AndUnmuteRestoresThem()
        {
            AudioSettingsData d = AudioSettingsData.Default.WithVolume(AudioBus.Music, 0.4f);
            AudioSettingsData muted = d.WithMuted(true);
            Assert.AreEqual(0.4f, muted.music, 1e-5f);
            Assert.AreEqual(0f, muted.EffectiveGain(AudioBus.Music));
            Assert.AreEqual(0f, muted.EffectiveGain(AudioBus.Sfx));
            AudioSettingsData back = muted.WithMuted(false);
            Assert.AreEqual(0.4f, back.EffectiveGain(AudioBus.Music), 1e-5f);
            Assert.AreEqual(0.8f, back.EffectiveGain(AudioBus.Sfx), 1e-5f);
        }

        [Test]
        public void Decibels_FloorAndUnity()
        {
            Assert.AreEqual(-80f, AudioSettingsData.LinearToDecibels(0f));
            Assert.AreEqual(0f, AudioSettingsData.LinearToDecibels(1f), 1e-4f);
            Assert.AreEqual(-6.02f, AudioSettingsData.LinearToDecibels(0.5f), 0.01f);
            Assert.AreEqual(-80f, AudioSettingsData.LinearToDecibels(-1f));
        }

        [Test]
        public void Prefs_MissingGivesDefaults_CorruptIsRecovered()
        {
            var store = new MemoryStore();
            Assert.AreEqual(AudioSettingsData.Default, AudioPrefs.Load(store, out bool recovered));
            Assert.IsFalse(recovered);
            store.Json = "{\"version\":1,\"music\":0.2";
            Assert.AreEqual(AudioSettingsData.Default, AudioPrefs.Load(store, out recovered));
            Assert.IsTrue(recovered);
            store.Json = AudioSettingsData.Default.WithVolume(AudioBus.Music, 0.2f).ToJson();
            Assert.AreEqual(0.2f, AudioPrefs.Load(store, out recovered).music, 1e-5f);
            Assert.IsFalse(recovered);
        }

        [Test]
        public void Prefs_UseOwnKey_OutsideTheGameSave()
        {
            Assert.AreEqual("lifetopia.settings.audio", AudioPrefs.Key);
            Assert.IsFalse(AudioPrefs.Key.StartsWith("lifetopia.save."));
        }

        [Test]
        public void NewGameSaveDeletion_KeepsAudioPreferences()
        {
            // The New Game path deletes the save slots through the real PlayerPrefs store.
            string savedAudio = PlayerPrefs.HasKey(AudioPrefs.Key) ? PlayerPrefs.GetString(AudioPrefs.Key) : null;
            const string prefix = "lifetopia.test.m38c.";
            try
            {
                string json = AudioSettingsData.Default.WithVolume(AudioBus.Music, 0.12f).WithMuted(true).ToJson();
                PlayerPrefs.SetString(AudioPrefs.Key, json);
                var store = new PlayerPrefsSaveStore(prefix);
                var slots = new SaveSlots(store);
                PlayerPrefs.SetString(prefix + SaveSlots.MainSlot, "x");
                PlayerPrefs.SetString(prefix + SaveSlots.BackupSlot, "y");
                slots.DeleteAll();
                Assert.IsFalse(PlayerPrefs.HasKey(prefix + SaveSlots.MainSlot));
                Assert.IsFalse(PlayerPrefs.HasKey(prefix + SaveSlots.BackupSlot));
                Assert.AreEqual(json, PlayerPrefs.GetString(AudioPrefs.Key));
            }
            finally
            {
                PlayerPrefs.DeleteKey(prefix + SaveSlots.MainSlot);
                PlayerPrefs.DeleteKey(prefix + SaveSlots.BackupSlot);
                PlayerPrefs.DeleteKey(prefix + SaveSlots.CorruptSlot);
                if (savedAudio != null) PlayerPrefs.SetString(AudioPrefs.Key, savedAudio);
                else PlayerPrefs.DeleteKey(AudioPrefs.Key);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void SaveSchema_HasNoAudioFields()
        {
            foreach (FieldInfo f in typeof(SaveData).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                StringAssert.DoesNotContain("audio", f.Name.ToLowerInvariant());
                StringAssert.DoesNotContain("music", f.Name.ToLowerInvariant());
                StringAssert.DoesNotContain("volume", f.Name.ToLowerInvariant());
            }
        }

        // ---- Context priority ---------------------------------------------------------------------------------

        [Test]
        public void MusicPriority_HomeOverNightOverBeachOverVillage()
        {
            for (int i = 0; i < 8; i++)
            {
                var s = new AudioContextState((i & 1) != 0, (i & 2) != 0, (i & 4) != 0);
                AudioCue expected = s.Inside ? AudioCue.BgmHome : s.Night ? AudioCue.BgmNight : s.Beach ? AudioCue.BgmBeachDay : AudioCue.BgmVillageDay;
                Assert.AreEqual(expected, AudioContextRules.Music(s), s.ToString());
            }
        }

        [Test]
        public void Ambience_LayersFollowContext()
        {
            Assert.AreEqual(AudioCue.AmbHomeInterior, AudioContextRules.AmbiencePrimary(new AudioContextState(true, true, true)));
            Assert.AreEqual(AudioCue.None, AudioContextRules.AmbienceSecondary(new AudioContextState(true, true, true)));
            Assert.AreEqual(AudioCue.AmbNightInsects, AudioContextRules.AmbiencePrimary(new AudioContextState(false, true, true)));
            Assert.AreEqual(AudioCue.AmbBeachWaves, AudioContextRules.AmbienceSecondary(new AudioContextState(false, true, true)), "night beach keeps the waves");
            Assert.AreEqual(AudioCue.AmbBeachWaves, AudioContextRules.AmbiencePrimary(new AudioContextState(false, false, true)));
            Assert.AreEqual(AudioCue.None, AudioContextRules.AmbienceSecondary(new AudioContextState(false, false, true)));
            Assert.AreEqual(AudioCue.AmbVillageDay, AudioContextRules.AmbiencePrimary(new AudioContextState(false, false, false)));
            Assert.AreEqual(AudioCue.AmbNightInsects, AudioContextRules.AmbiencePrimary(new AudioContextState(false, true, false)));
        }

        // ---- Cooldown, crossfade, zones -----------------------------------------------------------------------

        [Test]
        public void Cooldown_FiveTriggersIn50ms_PlayOnce()
        {
            var c = new CueCooldowns();
            int played = 0;
            for (int i = 0; i < 5; i++) if (c.TryConsume(AudioCue.UiClick, 10f + i * 0.01f, 0.05f)) played++;
            Assert.AreEqual(1, played);
            Assert.IsTrue(c.TryConsume(AudioCue.UiClick, 10.2f, 0.05f));
            Assert.IsTrue(c.TryConsume(AudioCue.UiSelect, 10.2f, 0.05f), "cooldowns are per cue");
            Assert.IsFalse(c.TryConsume(AudioCue.None, 99f, 0f));
        }

        [Test]
        public void Crossfade_IsEqualPower()
        {
            CrossfadeMath.Gains(0f, out float o, out float n);
            Assert.AreEqual(1f, o, 1e-5f); Assert.AreEqual(0f, n, 1e-5f);
            CrossfadeMath.Gains(1f, out o, out n);
            Assert.AreEqual(0f, o, 1e-5f); Assert.AreEqual(1f, n, 1e-5f);
            for (float t = 0f; t <= 1f; t += 0.1f)
            {
                CrossfadeMath.Gains(t, out o, out n);
                Assert.AreEqual(1f, o * o + n * n, 1e-4f, "constant power at t=" + t);
            }
        }

        [Test]
        public void ZoneHysteresis_BoundaryJitterDoesNotFlip()
        {
            var z = new ZoneHysteresis(0.75f, 1.5f, 1.25f);
            z.Force(false);
            // Stepping in and out of the zone edge every 0.25 s never reaches the enter dwell.
            for (int i = 0; i < 40; i++) Assert.IsFalse(z.Step(i % 2 == 0, true, 0.25f));
            Assert.IsFalse(z.Inside);
            // Staying inside long enough enters once.
            Assert.IsFalse(z.Step(true, true, 0.5f));
            Assert.IsTrue(z.Step(true, true, 0.5f));
            Assert.IsTrue(z.Inside);
            // Just outside the zone but inside the margin: stays.
            for (int i = 0; i < 20; i++) Assert.IsFalse(z.Step(false, true, 0.5f));
            Assert.IsTrue(z.Inside);
            // Beyond the margin for the exit time: leaves once.
            Assert.IsFalse(z.Step(false, false, 1f));
            Assert.IsTrue(z.Step(false, false, 1f));
            Assert.IsFalse(z.Inside);
        }

        [Test]
        public void ZoneMap_SurfaceAndBeach()
        {
            var go = new GameObject("zones");
            try
            {
                var map = go.AddComponent<AudioZoneMap>();
                map.SetZones(new[]
                {
                    new AudioZoneMap.Zone { name = "Beach", area = new Rect(-10, -6, 20, 3), surface = FootstepSurface.Sand, beach = true, priority = 1 },
                    new AudioZoneMap.Zone { name = "Dock", area = new Rect(-1, -9, 2, 5), surface = FootstepSurface.Wood, beach = true, priority = 2 },
                });
                Assert.AreEqual(FootstepSurface.Sand, map.SurfaceAt(new Vector2(5, -5)));
                Assert.AreEqual(FootstepSurface.Wood, map.SurfaceAt(new Vector2(0, -5)), "dock wins over beach");
                Assert.AreEqual(FootstepSurface.Wood, map.SurfaceAt(new Vector2(0, -8)));
                Assert.AreEqual(FootstepSurface.Grass, map.SurfaceAt(new Vector2(0, 5)), "default grass");
                Assert.IsTrue(map.IsBeach(new Vector2(5, -5)));
                Assert.IsFalse(map.IsBeach(new Vector2(5, -2.5f)));
                Assert.IsTrue(map.IsBeach(new Vector2(5, -2.5f), 1f), "inside the exit margin");
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- Footsteps -----------------------------------------------------------------------------------------

        [Test]
        public void Footsteps_SurfaceCues_GrassAlsoServesDirt()
        {
            Assert.AreEqual(AudioCue.StepGrass, FootstepRules.CueFor(FootstepSurface.Grass));
            Assert.AreEqual(AudioCue.StepGrass, FootstepRules.CueFor(FootstepSurface.Dirt));
            Assert.AreEqual(AudioCue.StepSand, FootstepRules.CueFor(FootstepSurface.Sand));
            Assert.AreEqual(AudioCue.StepWood, FootstepRules.CueFor(FootstepSurface.Wood));
        }

        [Test]
        public void Footsteps_VariationNeverRepeats()
        {
            int prev = -1;
            var seen = new HashSet<int>();
            for (int i = 0; i < 1000; i++)
            {
                int next = FootstepRules.NextVariation(prev, (i * 0.618034f) % 1f);
                Assert.AreNotEqual(prev, next);
                Assert.That(next, Is.InRange(0, FootstepRules.PitchSteps.Length - 1));
                seen.Add(next);
                prev = next;
            }
            Assert.AreEqual(FootstepRules.PitchSteps.Length, seen.Count, "all variations are used");
            Assert.AreNotEqual(4, FootstepRules.NextVariation(4, 1f));
        }

        [Test]
        public void Footsteps_ContactFrames()
        {
            Assert.IsTrue(FootstepRules.IsContactFrame(0, 8));
            Assert.IsTrue(FootstepRules.IsContactFrame(4, 8));
            for (int f = 1; f < 8; f++) if (f != 4) Assert.IsFalse(FootstepRules.IsContactFrame(f, 8), "frame " + f);
            Assert.IsTrue(FootstepRules.IsContactFrame(3, 6));
            Assert.IsFalse(FootstepRules.IsContactFrame(0, 0));
        }

        // ---- Cue set and mappings ------------------------------------------------------------------------------

        [Test]
        public void CueSet_EmptyIsSilent_AndValidateListsMissing()
        {
            var set = ScriptableObject.CreateInstance<AudioCueSet>();
            try
            {
                Assert.IsFalse(set.TryGet(AudioCue.UiClick, out _));
                var problems = new List<string>();
                set.Validate(problems);
                Assert.AreEqual(AudioCues.All.Length - 1, problems.Count);
                AudioClip clip = AudioClip.Create("t", 441, 1, 44100, false);
                set.SetEntries(new[]
                {
                    new AudioCueSet.Entry { cue = AudioCue.UiClick, clip = clip, volume = 0.5f },
                    new AudioCueSet.Entry { cue = AudioCue.UiClick, clip = clip, volume = 0.9f },
                    new AudioCueSet.Entry { cue = AudioCue.UiOpen, clip = null, volume = 1f },
                });
                Assert.IsTrue(set.TryGet(AudioCue.UiClick, out AudioCueSet.Entry e));
                Assert.AreEqual(0.5f, e.volume, 1e-5f, "first entry wins");
                Assert.IsFalse(set.TryGet(AudioCue.UiOpen, out _), "no clip = silent");
                problems.Clear();
                set.Validate(problems);
                Assert.IsTrue(problems.Exists(p => p.Contains("duplicate")));
                Assert.IsTrue(problems.Exists(p => p.Contains("UiOpen has no clip")));
                Object.DestroyImmediate(clip);
            }
            finally { Object.DestroyImmediate(set); }
        }

        [Test]
        public void Buses_ByCueRange()
        {
            Assert.AreEqual(AudioBus.Music, AudioCues.BusOf(AudioCue.BgmNight));
            Assert.AreEqual(AudioBus.Ambience, AudioCues.BusOf(AudioCue.AmbBeachWaves));
            Assert.AreEqual(AudioBus.Sfx, AudioCues.BusOf(AudioCue.FarmTill));
            Assert.AreEqual(AudioBus.Sfx, AudioCues.BusOf(AudioCue.UiDialogNext));
            foreach (AudioCue c in AudioCues.All) Assert.Less((int)c, AudioCues.TableSize);
        }

        [Test]
        public void EventMapping_FarmFishingDecor()
        {
            Assert.AreEqual(AudioCue.FarmTill, GameAudioEvents.CueForFarm(FarmAction.Till));
            Assert.AreEqual(AudioCue.FarmPlant, GameAudioEvents.CueForFarm(FarmAction.Plant));
            Assert.AreEqual(AudioCue.FarmWater, GameAudioEvents.CueForFarm(FarmAction.Water));
            Assert.AreEqual(AudioCue.FarmHarvest, GameAudioEvents.CueForFarm(FarmAction.Harvest));
            Assert.AreEqual(AudioCue.FishCast, GameAudioEvents.CueForFishing(FishingState.Casting));
            Assert.AreEqual(AudioCue.FishSplash, GameAudioEvents.CueForFishing(FishingState.WaitingForBite));
            Assert.AreEqual(AudioCue.FishBite, GameAudioEvents.CueForFishing(FishingState.Timing));
            Assert.AreEqual(AudioCue.FishCatch, GameAudioEvents.CueForFishing(FishingState.Success));
            Assert.AreEqual(AudioCue.FishFail, GameAudioEvents.CueForFishing(FishingState.Failure));
            Assert.AreEqual(AudioCue.FishCancel, GameAudioEvents.CueForFishing(FishingState.Cancelled));
            Assert.AreEqual(AudioCue.None, GameAudioEvents.CueForFishing(FishingState.Idle));
            foreach (FishingState s in System.Enum.GetValues(typeof(FishingState)))
                Assert.AreEqual(s == FishingState.Timing, GameAudioEvents.ReelLoops(s), "reel loop only while timing: " + s);
            Assert.AreEqual(AudioCue.HousePlace, GameAudioEvents.CueForDecor(DecorFeedback.Placed));
            Assert.AreEqual(AudioCue.HouseRotate, GameAudioEvents.CueForDecor(DecorFeedback.Rotated));
            Assert.AreEqual(AudioCue.HouseStore, GameAudioEvents.CueForDecor(DecorFeedback.Stored));
            Assert.AreEqual(AudioCue.UiError, GameAudioEvents.CueForDecor(DecorFeedback.Refused));
        }

        [Test]
        public void NpcVoicePitch_PerSpeaker()
        {
            var go = new GameObject("events");
            try
            {
                var events = go.AddComponent<GameAudioEvents>();
                Assert.AreEqual(1.0f, events.PitchFor("Rio"), 1e-5f);
                Assert.AreEqual(1.1f, events.PitchFor("Maya"), 1e-5f);
                Assert.AreEqual(0.95f, events.PitchFor("Kai"), 1e-5f);
                Assert.AreEqual(1f, events.PitchFor("Stranger"), 1e-5f);
                Assert.AreEqual(1f, events.PitchFor(null), 1e-5f);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void SettingsView_PercentText()
        {
            Assert.AreEqual("65%", AudioSettingsView.Percent(0.65f));
            Assert.AreEqual("0%", AudioSettingsView.Percent(-1f));
            Assert.AreEqual("100%", AudioSettingsView.Percent(2f));
            Assert.AreEqual(AudioBus.Music, AudioSettingsView.BusAt(0));
            Assert.AreEqual(AudioBus.Ambience, AudioSettingsView.BusAt(1));
            Assert.AreEqual(AudioBus.Sfx, AudioSettingsView.BusAt(2));
        }

        [Test]
        public void SfxSliderPreview_OnePerStep_NotFasterThanInterval()
        {
            Assert.IsTrue(AudioSettingsView.ShouldPreview(-1, 0.8f, 99f), "first change");
            Assert.IsFalse(AudioSettingsView.ShouldPreview(8, 0.82f, 99f), "same 10 % step");
            Assert.IsFalse(AudioSettingsView.ShouldPreview(8, 0.7f, 0.05f), "new step but too soon (drag)");
            Assert.IsTrue(AudioSettingsView.ShouldPreview(8, 0.7f, AudioSettingsView.PreviewInterval), "new step, interval passed");
            // A 0.3 s drag from 80 % to 10 % at 60 fps previews at most twice.
            int last = -1, n = 0; float since = 99f;
            for (int f = 0; f <= 18; f++)
            {
                float v = 0.8f - 0.7f * f / 18f;
                if (AudioSettingsView.ShouldPreview(last, v, since)) { last = AudioSettingsView.PreviewStep(v); since = 0f; n++; }
                since += 1f / 60f;
            }
            Assert.LessOrEqual(n, 2);
        }

        [Test]
        public void SettingsRows_MeetTouchMinimumOnPhones()
        {
            // Each row is the touch target: at the HUD phone minimum it must be at least 44 CSS px.
            Assert.GreaterOrEqual(AudioSettingsView.RowHeight * HudScale.MinCssPerReferencePixel, HudScale.MinTouchCssPixels);
            // The settings window fits a 375 CSS px high phone at that scale.
            Assert.Less(AudioSettingsView.WindowHeight * HudScale.MinCssPerReferencePixel, 375f - 24f);
        }

        [Test]
        public void LocalCueSet_WhenPresent_IsComplete()
        {
#if UNITY_EDITOR
            var set = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioCueSet>("Assets/_Lifetopia/Data/LocalAudio/AudioCueSet_Local.asset");
            if (set == null) Assert.Ignore("Public checkout: no local audio (expected).");
            var problems = new List<string>();
            set.Validate(problems);
            CollectionAssert.IsEmpty(problems);
            foreach (AudioCueSet.Entry e in set.Entries)
            {
                Assert.That(e.volume, Is.InRange(0.05f, 1f), e.cue.ToString());
                bool loop = AudioCues.IsMusic(e.cue) || AudioCues.IsAmbience(e.cue);
                Assert.AreEqual(loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad, e.clip.loadType, e.cue.ToString());
                if (AudioCues.IsMusic(e.cue)) Assert.AreEqual(2, e.clip.channels, e.cue + " stereo");
                else Assert.AreEqual(1, e.clip.channels, e.cue + " mono");
            }
#endif
        }
    }
}
