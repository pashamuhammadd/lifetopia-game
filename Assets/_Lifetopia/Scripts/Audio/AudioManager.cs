using System;
using Lifetopia.Controls;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace Lifetopia.Audio
{
    /// <summary>
    /// Scene-level audio service (one per scene, referenced through the Inspector; no global singleton).
    /// - Owns the player's preferences (<see cref="AudioSettingsData"/>, key <see cref="AudioPrefs.Key"/>) and applies
    ///   them to the AudioMixer groups Master / Music / Ambience / SFX through exposed volume parameters. If the mixer
    ///   or a parameter is missing, the same volumes are applied on the AudioSources instead (fallback, never silent by error).
    /// - Browser autoplay: nothing plays before the player's first real gesture (key, click or tap). Then music and
    ///   ambience fade in over <see cref="unlockFadeSeconds"/>. The gesture flag is process-wide, so a New Game reload
    ///   does not wait for another tap.
    /// - Focus loss / hidden tab: audio pauses (AudioListener.pause) and new effects are ignored, so nothing piles up
    ///   and bursts out when the tab returns.
    /// - Public build: no cue set → every request is silently ignored; settings still work and persist.
    /// Audio never changes game state.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-180)]
    public sealed class AudioManager : MonoBehaviour
    {
        public const string MasterParam = "MasterVol";
        public const string MusicParam = "MusicVol";
        public const string AmbienceParam = "AmbienceVol";
        public const string SfxParam = "SfxVol";

        [SerializeField] private AudioCueSet cueSet;
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private MusicPlayer music;
        [SerializeField] private AmbiencePlayer ambience;
        [SerializeField] private SfxPool sfx;

        [Tooltip("Fade-in of music and ambience after the first gesture (real seconds).")]
        [SerializeField, Range(0f, 5f)] private float unlockFadeSeconds = 1f;
        [Tooltip("Minimum real seconds between two plays of the same one-shot cue, on top of its own cooldown.")]
        [SerializeField, Range(0f, 0.5f)] private float minCooldown = 0.05f;
        [Tooltip("Real seconds after the last settings change before it is written (slider drags write once).")]
        [SerializeField, Range(0.1f, 3f)] private float saveDelaySeconds = 0.5f;
        [Tooltip("Write the 'audio' debug lines (cue names) to the console. Local diagnostics only.")]
        [SerializeField] private bool logCues;

        private static bool s_userGesture;

        private IAudioPrefsStore _store;
        private AudioSettingsData _settings = AudioSettingsData.Default;
        private readonly CueCooldowns _cooldowns = new CueCooldowns();
        private IDisposable _gestureWait;
        private AudioContextState _context;
        private bool _hasContext;
        private bool _started;
        private bool _focusPaused;
        private bool _dirty;
        private float _dirtyAt;

        /// <summary>Raised after any preference change (sliders, mute, reset).</summary>
        public event Action<AudioSettingsData> SettingsChanged;
        /// <summary>Raised once when audio may start (first gesture).</summary>
        public event Action Unlocked;
        /// <summary>Raised after audio resumes when the tab/app regains focus (owners may restart their loops).</summary>
        public event Action FocusResumed;
        /// <summary>Raised for every one-shot actually started (cue name, for diagnostics and tests).</summary>
        public event Action<AudioCue> CuePlayed;

        public AudioSettingsData Settings => _settings;
        public AudioCueSet CueSet => cueSet;
        public MusicPlayer Music => music;
        public AmbiencePlayer Ambience => ambience;
        public SfxPool Sfx => sfx;
        public bool IsUnlocked => s_userGesture;
        public bool IsFocusPaused => _focusPaused;
        /// <summary>True when volumes go through the AudioMixer; false = AudioSource volume fallback.</summary>
        public bool UsingMixer { get; private set; }
        /// <summary>True when stored preferences were unreadable and the defaults were used (and rewritten).</summary>
        public bool RecoveredSettings { get; private set; }
        public AudioContextState Context => _context;
        /// <summary>True when the set has clips (Local build); false in the public build.</summary>
        public bool HasAudio => cueSet != null && cueSet.Entries.Count > 0;

        /// <summary>Tests/tools: replace the preference store before Start (default PlayerPrefs).</summary>
        public void SetStore(IAudioPrefsStore store) => _store = store;
        /// <summary>Tests/tools: runtime wiring.</summary>
        public void Configure(AudioCueSet set, AudioMixer audioMixer, MusicPlayer musicPlayer, AmbiencePlayer ambiencePlayer, SfxPool sfxPool)
        {
            cueSet = set;
            mixer = audioMixer;
            music = musicPlayer;
            ambience = ambiencePlayer;
            sfx = sfxPool;
        }

        /// <summary>Tests only: forget the process-wide gesture flag.</summary>
        public static void ResetGestureForTests() => s_userGesture = false;

        private void Start()
        {
            // Local diagnostics: "?audiodebug=1" in the page URL logs every cue (used by the browser E2E tests).
            if (!logCues && Application.absoluteURL != null && Application.absoluteURL.Contains("audiodebug=1")) logCues = true;
            _store ??= new PlayerPrefsAudioPrefsStore();
            _settings = AudioPrefs.Load(_store, out bool recovered);
            RecoveredSettings = recovered;
            if (recovered)
            {
                Debug.LogWarning("[Lifetopia] Audio settings were unreadable; defaults restored.", this);
                _store.Write(_settings.ToJson());
            }
            ApplyVolumes();
            WebFocusBridge.FocusLost += OnFocusLost;
            WebFocusBridge.FocusGained += OnFocusGained;
            _started = true;
            if (s_userGesture) BeginPlayback();
            else _gestureWait = InputSystem.onAnyButtonPress.CallOnce(_ => Unlock());
        }

        private void OnDestroy()
        {
            _gestureWait?.Dispose();
            _gestureWait = null;
            if (_started)
            {
                WebFocusBridge.FocusLost -= OnFocusLost;
                WebFocusBridge.FocusGained -= OnFocusGained;
                if (_dirty) Flush();
                if (_focusPaused) AudioListener.pause = false;
            }
            if (music != null) music.StopAll();
            if (ambience != null) ambience.StopAll();
            if (sfx != null) sfx.StopAll();
        }

        /// <summary>First real gesture: audio may start (also callable by tests).</summary>
        public void Unlock()
        {
            _gestureWait?.Dispose();
            _gestureWait = null;
            bool first = !s_userGesture;
            s_userGesture = true;
            if (!_started) return;
            BeginPlayback();
            if (first) Unlocked?.Invoke();
        }

        private void BeginPlayback()
        {
            if (music != null) { music.RampScale(0f, 0f); music.RampScale(1f, unlockFadeSeconds); }
            if (ambience != null) { ambience.RampScale(0f, 0f); ambience.RampScale(1f, unlockFadeSeconds); }
            if (_hasContext) ApplyContext(_context);
        }

        /// <summary>Sets where the player is; music/ambience crossfade only when the resolved tracks change.</summary>
        public void SetContext(AudioContextState state)
        {
            bool changed = !_hasContext || state.Inside != _context.Inside || state.Night != _context.Night || state.Beach != _context.Beach;
            _context = state;
            _hasContext = true;
            if (changed && s_userGesture && _started) ApplyContext(state);
        }

        private void ApplyContext(AudioContextState s)
        {
            AudioCue m = AudioContextRules.Music(s);
            AudioCue a = AudioContextRules.AmbiencePrimary(s);
            AudioCue b = AudioContextRules.AmbienceSecondary(s);
            if (music != null && music.Play(cueSet, m) && logCues) Debug.Log("[Lifetopia][audio] music " + m);
            if (ambience != null && ambience.Play(cueSet, a, b) && logCues) Debug.Log($"[Lifetopia][audio] ambience {a} + {b}");
        }

        /// <summary>
        /// Plays a one-shot cue (pool, cooldown, small pitch variation). Ignored before the first gesture, while the tab
        /// is hidden/unfocused, while muted, or when the cue has no clip. Returns true when a sound started.
        /// </summary>
        public bool PlaySfx(AudioCue cue, float pitchScale = 1f, float volumeScale = 1f)
        {
            if (!s_userGesture || _focusPaused || _settings.muted || sfx == null || cueSet == null) return false;
            if (!cueSet.TryGet(cue, out AudioCueSet.Entry e)) return false;
            if (!_cooldowns.TryConsume(cue, Time.unscaledTime, Mathf.Max(minCooldown, e.cooldown))) return false;
            float jitter = e.pitchJitter > 0f ? UnityEngine.Random.Range(-e.pitchJitter, e.pitchJitter) : 0f;
            sfx.Play(e.clip, e.volume * volumeScale, Mathf.Max(0.5f, pitchScale + jitter));
            if (logCues) Debug.Log("[Lifetopia][audio] sfx " + cue);
            CuePlayed?.Invoke(cue);
            return true;
        }

        /// <summary>Starts the dedicated gameplay loop (fishing reel). Ignored like <see cref="PlaySfx"/>.</summary>
        public bool StartLoop(AudioCue cue)
        {
            if (!s_userGesture || _focusPaused || sfx == null || cueSet == null) return false;
            if (!cueSet.TryGet(cue, out AudioCueSet.Entry e)) return false;
            sfx.StartLoop(e.clip, e.volume);
            if (logCues) Debug.Log("[Lifetopia][audio] loop start " + cue);
            return true;
        }

        public void StopLoop()
        {
            if (sfx == null) return;
            bool was = sfx.IsLoopPlaying;
            sfx.StopLoop();
            if (was && logCues) Debug.Log("[Lifetopia][audio] loop stop");
        }

        public bool IsLoopPlaying => sfx != null && sfx.IsLoopPlaying;

        // ---- Preferences -------------------------------------------------------------------------------

        public void SetVolume(AudioBus bus, float value) => Change(_settings.WithVolume(bus, value));
        public void SetMuted(bool value) => Change(_settings.WithMuted(value));
        public void ResetToDefault() => Change(AudioSettingsData.Default);

        private void Change(AudioSettingsData next)
        {
            next = next.Sanitized();
            if (next.Equals(_settings)) return;
            bool wasMuted = _settings.muted;
            _settings = next;
            ApplyVolumes();
            if (next.muted && !wasMuted && sfx != null) sfx.StopAll();
            _dirty = true;
            _dirtyAt = Time.unscaledTime;
            enabled = true;
            SettingsChanged?.Invoke(_settings);
        }

        /// <summary>Writes pending preferences now (also on focus loss and destroy).</summary>
        public void Flush()
        {
            if (!_dirty) return;
            _dirty = false;
            (_store ??= new PlayerPrefsAudioPrefsStore()).Write(_settings.ToJson());
        }

        private void Update()
        {
            if (_dirty && Time.unscaledTime - _dirtyAt >= saveDelaySeconds) Flush();
            if (!_dirty) enabled = false;
        }

        private void ApplyVolumes()
        {
            float master = _settings.muted ? 0f : 1f;
            bool ok = mixer != null
                      && mixer.SetFloat(MasterParam, AudioSettingsData.LinearToDecibels(master))
                      && mixer.SetFloat(MusicParam, AudioSettingsData.LinearToDecibels(_settings.music))
                      && mixer.SetFloat(AmbienceParam, AudioSettingsData.LinearToDecibels(_settings.ambience))
                      && mixer.SetFloat(SfxParam, AudioSettingsData.LinearToDecibels(_settings.sfx));
            UsingMixer = ok;
            if (!ok && mixer != null)
            {
                // Fallback owns the volumes: keep whatever parameters exist neutral so nothing is attenuated twice.
                mixer.SetFloat(MasterParam, 0f);
                mixer.SetFloat(MusicParam, 0f);
                mixer.SetFloat(AmbienceParam, 0f);
                mixer.SetFloat(SfxParam, 0f);
            }
            if (music != null) music.SetBusGain(ok ? 1f : _settings.EffectiveGain(AudioBus.Music));
            if (ambience != null) ambience.SetBusGain(ok ? 1f : _settings.EffectiveGain(AudioBus.Ambience));
            if (sfx != null) sfx.SetBusGain(ok ? 1f : _settings.EffectiveGain(AudioBus.Sfx));
        }

        // ---- Focus -------------------------------------------------------------------------------------

        private void OnFocusLost()
        {
            if (_dirty) Flush();
            if (_focusPaused) return;
            _focusPaused = true;
            if (sfx != null) sfx.StopAll(); // one-shots never resume late; the reel loop is restarted by its owner
            AudioListener.pause = true;
        }

        private void OnFocusGained()
        {
            if (!_focusPaused) return;
            _focusPaused = false;
            AudioListener.pause = false;
            FocusResumed?.Invoke();
        }

        private void OnApplicationFocus(bool focus)
        {
            if (focus) OnFocusGained();
            else OnFocusLost();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) OnFocusLost();
            else OnFocusGained();
        }
    }
}
