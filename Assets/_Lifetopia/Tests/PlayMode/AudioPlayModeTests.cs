using System.Collections;
using System.Collections.Generic;
using Lifetopia.Audio;
using Lifetopia.Controls;
using Lifetopia.Economy;
using Lifetopia.Farming;
using Lifetopia.Fishing;
using Lifetopia.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Lifetopia.Tests.PlayMode
{
    /// <summary>
    /// M3.8-C audio in Play Mode with generated test tones (no original audio needed, so these run from a public
    /// clone). The preferences use an in-memory store, never the Editor's PlayerPrefs.
    /// </summary>
    public class AudioPlayModeTests
    {
        private sealed class MemoryStore : IAudioPrefsStore
        {
            public string Json;
            public int Writes;
            public string Read() => Json;
            public bool Write(string json) { Json = json; Writes++; return true; }
        }

        private readonly List<Object> _cleanup = new List<Object>();
        private AudioManager _manager;
        private MemoryStore _store;
        private AudioCueSet _set;

        [SetUp]
        public void ResetGesture() => AudioManager.ResetGestureForTests();

        [TearDown]
        public void Clean()
        {
            foreach (Object o in _cleanup) if (o != null) Object.Destroy(o);
            _cleanup.Clear();
            AudioManager.ResetGestureForTests();
            AudioListener.pause = false;
        }

        private AudioCueSet ToneSet()
        {
            var set = ScriptableObject.CreateInstance<AudioCueSet>();
            var entries = new List<AudioCueSet.Entry>();
            foreach (AudioCue c in AudioCues.All)
            {
                if (c == AudioCue.None) continue;
                bool loop = AudioCues.IsMusic(c) || AudioCues.IsAmbience(c) || c == AudioCue.FishReelLoop;
                int samples = loop ? 44100 * 4 : 4410;
                var data = new float[samples];
                for (int i = 0; i < samples; i++) data[i] = 0.1f * Mathf.Sin(i * 0.05f);
                AudioClip clip = AudioClip.Create(c.ToString(), samples, 1, 44100, false);
                clip.SetData(data, 0);
                _cleanup.Add(clip);
                entries.Add(new AudioCueSet.Entry { cue = c, clip = clip, volume = 0.8f, cooldown = 0.05f });
            }
            set.SetEntries(entries.ToArray());
            _cleanup.Add(set);
            return set;
        }

        /// <summary>A manager with players and a pool; <paramref name="withAudio"/> false = public build (no cue set).</summary>
        private IEnumerator Rig(bool withAudio, string storedJson = null)
        {
            var go = new GameObject("AudioRig");
            go.SetActive(false);
            _cleanup.Add(go);
            _manager = go.AddComponent<AudioManager>();
            var music = new GameObject("Music").AddComponent<MusicPlayer>();
            music.transform.SetParent(go.transform);
            var amb = new GameObject("Ambience").AddComponent<AmbiencePlayer>();
            amb.transform.SetParent(go.transform);
            var sfx = new GameObject("Sfx").AddComponent<SfxPool>();
            sfx.transform.SetParent(go.transform);
            _set = withAudio ? ToneSet() : null;
            _manager.Configure(_set, null, music, amb, sfx);
            _store = new MemoryStore { Json = storedJson };
            _manager.SetStore(_store);
            go.SetActive(true);
            yield return null; // Start
        }

        [UnityTest]
        public IEnumerator NothingPlays_BeforeTheFirstGesture_ThenMusicFadesIn()
        {
            yield return Rig(true);
            _manager.SetContext(new AudioContextState(false, false, false));
            Assert.IsFalse(_manager.PlaySfx(AudioCue.UiClick));
            Assert.AreEqual(AudioCue.None, _manager.Music.Current);
            _manager.Unlock();
            Assert.IsTrue(_manager.IsUnlocked);
            Assert.AreEqual(AudioCue.BgmVillageDay, _manager.Music.Current);
            Assert.AreEqual(AudioCue.AmbVillageDay, _manager.Ambience.Primary);
            Assert.IsTrue(_manager.PlaySfx(AudioCue.UiClick));
        }

        [UnityTest]
        public IEnumerator PublicBuild_NoCueSet_IsSilentWithoutErrors()
        {
            yield return Rig(false);
            _manager.Unlock();
            _manager.SetContext(new AudioContextState(true, true, true));
            Assert.IsFalse(_manager.PlaySfx(AudioCue.FarmTill));
            Assert.IsFalse(_manager.StartLoop(AudioCue.FishReelLoop));
            Assert.AreEqual(AudioCue.None, _manager.Music.Current);
            Assert.AreEqual(0, _manager.Music.PlayingCount);
            Assert.IsFalse(_manager.HasAudio);
            _manager.SetVolume(AudioBus.Music, 0.3f);
            _manager.Flush();
            StringAssert.Contains("\"music\":0.3", _store.Json, "settings still work and persist");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Preferences_PersistAfterDebounce_AndReloadIntoANewManager()
        {
            yield return Rig(true);
            _manager.SetVolume(AudioBus.Music, 0.2f);
            _manager.SetVolume(AudioBus.Music, 0.25f);
            _manager.SetVolume(AudioBus.Ambience, 0.1f);
            Assert.AreEqual(0, _store.Writes, "writes are debounced");
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.AreEqual(1, _store.Writes, "one write for the whole drag");
            string saved = _store.Json;
            Object.Destroy(_manager.gameObject);
            yield return null;
            yield return Rig(true, saved);
            Assert.AreEqual(0.25f, _manager.Settings.music, 1e-4f);
            Assert.AreEqual(0.1f, _manager.Settings.ambience, 1e-4f);
            Assert.AreEqual(AudioSettingsData.DefaultSfx, _manager.Settings.sfx, 1e-4f);
        }

        [UnityTest]
        public IEnumerator CorruptedPreferences_RecoverToDefaults()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Audio settings were unreadable"));
            yield return Rig(true, "{\"version\":1,\"music\":");
            Assert.IsTrue(_manager.RecoveredSettings);
            Assert.AreEqual(AudioSettingsData.Default, _manager.Settings);
            Assert.IsTrue(AudioSettingsData.TryParse(_store.Json, out _), "defaults were written back");
        }

        [UnityTest]
        public IEnumerator Mute_SilencesEverything_AndUnmuteRestoresSliders()
        {
            yield return Rig(true);
            _manager.Unlock();
            _manager.SetVolume(AudioBus.Sfx, 0.6f);
            _manager.SetMuted(true);
            Assert.IsFalse(_manager.UsingMixer, "no mixer in this rig: AudioSource fallback");
            Assert.IsFalse(_manager.PlaySfx(AudioCue.UiClick), "no effects while muted");
            Assert.AreEqual(0f, _manager.Music.CurrentSource.volume, 1e-5f);
            Assert.AreEqual(0.6f, _manager.Settings.sfx, 1e-5f, "slider kept");
            _manager.SetMuted(false);
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.AreEqual(0.6f, _manager.Settings.sfx, 1e-5f);
            Assert.IsTrue(_manager.PlaySfx(AudioCue.UiClick));
            _manager.ResetToDefault();
            Assert.AreEqual(AudioSettingsData.Default, _manager.Settings);
        }

        [UnityTest]
        public IEnumerator Context_Priority_AndCrossfadeEndsWithOneTrack()
        {
            yield return Rig(true);
            _manager.Unlock();
            _manager.SetContext(new AudioContextState(false, false, true));
            Assert.AreEqual(AudioCue.BgmBeachDay, _manager.Music.Current);
            yield return new WaitForSecondsRealtime(2.3f);
            Assert.AreEqual(1, _manager.Music.PlayingCount);
            _manager.SetContext(new AudioContextState(false, true, true));
            Assert.AreEqual(AudioCue.BgmNight, _manager.Music.Current, "night over beach");
            Assert.AreEqual(AudioCue.AmbBeachWaves, _manager.Ambience.Secondary, "night beach keeps waves");
            yield return null;
            Assert.AreEqual(2, _manager.Music.PlayingCount, "both tracks during the crossfade");
            Assert.IsTrue(_manager.Music.IsFading);
            _manager.SetContext(new AudioContextState(true, true, true));
            Assert.AreEqual(AudioCue.BgmHome, _manager.Music.Current, "home over everything");
            Assert.LessOrEqual(_manager.Music.PlayingCount, 2, "never three tracks");
            yield return new WaitForSecondsRealtime(2.3f);
            Assert.IsFalse(_manager.Music.IsFading);
            Assert.AreEqual(1, _manager.Music.PlayingCount, "old track stopped");
            Assert.AreEqual(AudioCue.AmbHomeInterior, _manager.Ambience.Primary);
        }

        [UnityTest]
        public IEnumerator SameContext_DoesNotRestartMusic()
        {
            yield return Rig(true);
            _manager.Unlock();
            _manager.SetContext(new AudioContextState(false, false, false));
            yield return new WaitForSecondsRealtime(0.5f);
            AudioSource src = _manager.Music.CurrentSource;
            float t = src.time;
            Assert.Greater(t, 0f);
            _manager.SetContext(new AudioContextState(false, false, false)); // e.g. a menu opened and closed
            Assert.IsFalse(_manager.Music.Play(_set, AudioCue.BgmVillageDay));
            yield return null;
            Assert.AreSame(src, _manager.Music.CurrentSource);
            Assert.GreaterOrEqual(src.time, t, "kept playing, not restarted");
        }

        [UnityTest]
        public IEnumerator SfxPool_FixedSources_CooldownAndOldestReuse()
        {
            yield return Rig(true);
            _manager.Unlock();
            int sourcesBefore = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length;
            int played = 0;
            for (int i = 0; i < 5; i++) if (_manager.PlaySfx(AudioCue.UiClick)) played++;
            Assert.AreEqual(1, played, "5 presses in one frame = 1 sound");
            AudioCue[] cues = { AudioCue.FarmTill, AudioCue.FarmPlant, AudioCue.FarmWater, AudioCue.FarmHarvest, AudioCue.FishCast,
                AudioCue.FishSplash, AudioCue.FishBite, AudioCue.MarketBuy, AudioCue.MarketSell, AudioCue.Coin, AudioCue.DoorOpen, AudioCue.UiOpen };
            foreach (AudioCue c in cues) Assert.IsTrue(_manager.PlaySfx(c), c.ToString());
            Assert.AreEqual(sourcesBefore, Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length, "no AudioSource created per sound");
            Assert.AreEqual(_manager.Sfx.PoolSize + 1, _manager.Sfx.SourceCount);
            Assert.LessOrEqual(_manager.Sfx.PlayingCount(), _manager.Sfx.PoolSize, "busy pool reuses the oldest");
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.IsTrue(_manager.PlaySfx(AudioCue.UiClick), "after the cooldown");
        }

        [UnityTest]
        public IEnumerator FishingReelLoop_StopsOnEveryExit()
        {
            yield return Rig(true);
            _manager.Unlock();
            var events = _manager.gameObject.AddComponent<GameAudioEvents>();
            events.Configure(_manager);
            yield return null;
            events.ArmNow();

            foreach (FishingState exit in new[] { FishingState.Success, FishingState.Failure, FishingState.Cancelled, FishingState.Idle })
            {
                events.OnFishing(FishingState.Timing);
                Assert.IsTrue(_manager.IsLoopPlaying, "loop during timing");
                events.OnFishing(exit);
                Assert.IsFalse(_manager.IsLoopPlaying, "loop stopped on " + exit);
            }

            events.OnFishing(FishingState.Timing);
            WebFocusBridge.NotifyFocusLost();
            Assert.IsFalse(_manager.IsLoopPlaying, "focus loss");
            Assert.IsFalse(_manager.PlaySfx(AudioCue.UiClick), "no queued effects while hidden");
            WebFocusBridge.NotifyFocusGained();
            Assert.IsFalse(_manager.IsLoopPlaying, "not fishing (no controller): stays stopped after focus returns");

            events.OnFishing(FishingState.Timing);
            events.enabled = false;
            Assert.IsFalse(_manager.IsLoopPlaying, "disable");
            events.enabled = true;

            events.OnFishing(FishingState.Timing);
            Object.Destroy(events);
            yield return null;
            Assert.IsFalse(_manager.IsLoopPlaying, "destroy / scene change");
        }

        [UnityTest]
        public IEnumerator Events_OneCuePerEvent_NoDuplicates()
        {
            yield return Rig(true);
            _manager.Unlock();
            var played = new List<AudioCue>();
            _manager.CuePlayed += played.Add;
            var events = _manager.gameObject.AddComponent<GameAudioEvents>();
            events.Configure(_manager);
            yield return null;
            events.ArmNow();

            events.OnTraded(new TradeRecord(TradeMode.Sell, null, 1, 18));
            CollectionAssert.AreEqual(new[] { AudioCue.MarketSell }, played, "a sale is one sound (no extra coin)");
            played.Clear();

            events.OnQuestCompleted();
            events.OnRewardPaid(50);
            CollectionAssert.AreEqual(new[] { AudioCue.QuestComplete }, played, "fanfare first, not both at once");
            yield return new WaitForSecondsRealtime(1.3f);
            CollectionAssert.AreEqual(new[] { AudioCue.QuestComplete, AudioCue.Reward }, played, "chime after the fanfare");
            played.Clear();

            events.OnFarmContact(FarmAction.Till);
            CollectionAssert.AreEqual(new[] { AudioCue.FarmTill }, played);
        }

        [UnityTest]
        public IEnumerator StartupGrace_IgnoresRestoreEvents()
        {
            yield return Rig(true);
            _manager.Unlock();
            var played = new List<AudioCue>();
            _manager.CuePlayed += played.Add;
            var events = _manager.gameObject.AddComponent<GameAudioEvents>();
            events.Configure(_manager);
            yield return null;
            Assert.IsFalse(events.Armed);
            events.OnTraded(new TradeRecord(TradeMode.Buy, null, 1, 10));
            events.OnRewardPaid(50);
            CollectionAssert.IsEmpty(played, "no sound on load/restore");
        }

        [UnityTest]
        public IEnumerator Footsteps_FollowSurface_AndOnlyContactFrames()
        {
            yield return Rig(true);
            _manager.Unlock();
            var zonesGo = new GameObject("Zones");
            _cleanup.Add(zonesGo);
            var zones = zonesGo.AddComponent<AudioZoneMap>();
            zones.SetZones(new[]
            {
                new AudioZoneMap.Zone { area = new Rect(-10, -6, 20, 3), surface = FootstepSurface.Sand, beach = true, priority = 1 },
                new AudioZoneMap.Zone { area = new Rect(-1, -9, 2, 5), surface = FootstepSurface.Wood, beach = true, priority = 2 },
            });
            var feet = new GameObject("Feet");
            _cleanup.Add(feet);
            var steps = zonesGo.AddComponent<FootstepPlayer>();
            steps.Configure(_manager, zones, feet.transform);
            var played = new List<AudioCue>();
            _manager.CuePlayed += played.Add;

            feet.transform.position = new Vector3(5, 5, 0);
            steps.OnWalkFrame(1, 8);
            CollectionAssert.IsEmpty(played, "not a contact frame");
            steps.OnWalkFrame(0, 8);
            feet.transform.position = new Vector3(5, -5, 0);
            yield return new WaitForSecondsRealtime(0.15f);
            steps.OnWalkFrame(4, 8);
            feet.transform.position = new Vector3(0, -8, 0);
            yield return new WaitForSecondsRealtime(0.15f);
            steps.OnWalkFrame(0, 8);
            CollectionAssert.AreEqual(new[] { AudioCue.StepGrass, AudioCue.StepSand, AudioCue.StepWood }, played);
            Assert.AreEqual(3, steps.StepCount);
        }

        [UnityTest]
        public IEnumerator SettingsView_SlidersAndMute_DriveTheManager()
        {
            yield return Rig(true);
            _manager.Unlock();
            var canvasGo = new GameObject("Canvas", typeof(Canvas));
            _cleanup.Add(canvasGo);
            bool back = false;
            var view = new AudioSettingsView(_manager, () => back = true);
            view.Build(canvasGo.transform);
            view.Show();
            Assert.AreEqual(0.65f, view.MusicSlider.value, 1e-4f);
            view.AmbienceSlider.value = 0.3f;
            Assert.AreEqual(0.3f, _manager.Settings.ambience, 1e-4f);
            view.MuteToggle.isOn = true;
            Assert.IsTrue(_manager.Settings.muted);
            Assert.AreEqual(0.3f, view.AmbienceSlider.value, 1e-4f, "mute keeps the slider");
            view.ResetButton.onClick.Invoke();
            Assert.AreEqual(AudioSettingsData.Default, _manager.Settings);
            Assert.IsFalse(view.MuteToggle.isOn, "view follows the reset");
            Assert.AreEqual(0.45f, view.AmbienceSlider.value, 1e-4f);
            view.BackButton.onClick.Invoke();
            Assert.IsTrue(back);
            view.Hide();
        }
    }
}
