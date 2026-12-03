using System;
using Lifetopia.Controls;
using Lifetopia.Farming;
using Lifetopia.Housing;
using Lifetopia.InventorySystem;
using Lifetopia.Quests;
using Lifetopia.TimeSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lifetopia.SaveSystem
{
    /// <summary>
    /// Local save for the single-player session (M3.7). Lives in the village scene next to the other hosts.
    /// - Awake (runs first): reads the browser save, validates EVERY part on scratch copies (profile, clock,
    ///   farm, house, quest) and only then hands the parts to the hosts before they initialise. Any invalid part
    ///   rejects that save (backup is tried next); if nothing is usable a new game starts and the player is told.
    /// - Auto-save: event-driven dirty flag (coins, bag, hotbar, farm, house, quest, house enter/exit) written
    ///   after a short quiet period, plus every <see cref="periodicSeconds"/> real seconds for the clock and
    ///   immediately when the tab/app loses focus. No per-frame allocation; writes are a few KB.
    /// - <see cref="StartNewGame"/> deletes the save and reloads the scene.
    /// The player's position is not saved: a loaded game starts at the village spawn.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-200)]
    public sealed class SaveGameHost : MonoBehaviour
    {
        [SerializeField] private PlayerProfileHost profileHost;
        [SerializeField] private GameClockHost clockHost;
        [SerializeField] private FarmFieldHost farmHost;
        [SerializeField] private HousingSessionHost housingHost;
        [SerializeField] private QuestHost questHost;
        [Tooltip("Optional: saves right after entering/leaving the house.")]
        [SerializeField] private HomeTransitionController homeTransition;

        [Tooltip("Real seconds without changes before a dirty state is written.")]
        [SerializeField, Range(0.2f, 10f)] private float quietSeconds = 1.5f;
        [Tooltip("Real seconds between saves while playing (keeps the clock and growing crops current).")]
        [SerializeField, Range(5f, 300f)] private float periodicSeconds = 30f;
        [Tooltip("Off = never touch the browser storage (diagnostics).")]
        [SerializeField] private bool savingEnabled = true;

        private ISaveStore _store;
        private SaveSlots _slots;
        private bool _ready;
        private bool _dirty;
        private bool _suppressed;
        private float _dirtySince;
        private float _lastWrite;
        private bool _warnedStorage;
        private bool _initialSavePending;
        private PlayerProfile _profile;
        private HouseLayout _layout;

        /// <summary>What the startup load found.</summary>
        public SaveLoadOutcome LoadOutcome { get; private set; }
        public SaveWriteResult LastWriteResult { get; private set; } = SaveWriteResult.Ok;
        /// <summary>Real time (Time.unscaledTime) of the last successful write, or -1.</summary>
        public float LastSavedAt { get; private set; } = -1f;
        public int WriteCount => _slots != null ? _slots.WriteCount : 0;
        public bool SavingEnabled => savingEnabled;

        /// <summary>Raised after every write attempt.</summary>
        public event Action<SaveWriteResult> Saved;

        /// <summary>Lets tests and tools use another store (call before Awake, e.g. on an inactive object).</summary>
        public void UseStore(ISaveStore store) { if (!_ready && store != null) _store = store; }

        private void Awake()
        {
            if (profileHost == null || clockHost == null || farmHost == null || housingHost == null || questHost == null)
            {
                Debug.LogError("[Lifetopia] SaveGameHost is missing references; saving disabled.", this);
                savingEnabled = false;
                return;
            }
            _store ??= new PlayerPrefsSaveStore();
            _slots = new SaveSlots(_store);
            SaveData data = null;
            LoadOutcome = savingEnabled ? _slots.Load(Validate, out data) : SaveLoadOutcome.NoSave;

            if (data != null) Apply(data);
            switch (LoadOutcome)
            {
                case SaveLoadOutcome.LoadedMain:
                    Debug.Log($"[Lifetopia] Save loaded (write #{_slots.WriteCount}).", this);
                    break;
                case SaveLoadOutcome.LoadedBackup:
                    Debug.LogWarning("[Lifetopia] Main save rejected (" + _slots.LastError + "); backup loaded.", this);
                    break;
                case SaveLoadOutcome.Unreadable:
                    Debug.LogWarning("[Lifetopia] No usable save (" + _slots.LastError + "); starting a new game.", this);
                    break;
            }
        }

        private void Start()
        {
            if (_slots == null) return;
            _profile = profileHost.Profile;
            _layout = housingHost.Layout;
            _profile.Inventory.Changed += MarkDirty;
            _profile.Wallet.Changed += OnCoins;
            _profile.Hotbar.SlotChanged += OnHotbar;
            _profile.Hotbar.SelectionChanged += OnHotbar;
            farmHost.StateChanged += MarkDirty;
            if (_layout != null) _layout.Changed += MarkDirty;
            if (questHost.Progress != null) questHost.Progress.Changed += SaveSoon;
            if (homeTransition != null) homeTransition.InsideChanged += OnInsideChanged;
            WebFocusBridge.FocusLost += SaveNow;
            _ready = true;

            if (LoadOutcome == SaveLoadOutcome.Unreadable)
                profileHost.Notify("Saved progress could not be loaded. A new game was started.");
            else if (LoadOutcome == SaveLoadOutcome.LoadedBackup)
                profileHost.Notify("Your last save was damaged. The previous save was loaded.");

            // A new game is written on the first frame (after every system's Start, so the farm exists),
            // so the starter kit and starter furniture are never granted twice.
            _initialSavePending = LoadOutcome != SaveLoadOutcome.LoadedMain;
            _lastWrite = Time.unscaledTime;
        }

        private void OnDestroy()
        {
            WebFocusBridge.FocusLost -= SaveNow;
            if (!_ready) return;
            _profile.Inventory.Changed -= MarkDirty;
            _profile.Wallet.Changed -= OnCoins;
            _profile.Hotbar.SlotChanged -= OnHotbar;
            _profile.Hotbar.SelectionChanged -= OnHotbar;
            farmHost.StateChanged -= MarkDirty;
            if (_layout != null) _layout.Changed -= MarkDirty;
            if (questHost.Progress != null) questHost.Progress.Changed -= SaveSoon;
            if (homeTransition != null) homeTransition.InsideChanged -= OnInsideChanged;
        }

        private void Update()
        {
            if (!_ready || _suppressed) return;
            float now = Time.unscaledTime;
            if (_initialSavePending) { _initialSavePending = false; SaveNow(); return; }
            if (_dirty && now - _dirtySince >= quietSeconds) SaveNow();
            else if (now - _lastWrite >= periodicSeconds) SaveNow();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveNow();
        }

        private void OnApplicationQuit() => SaveNow();

        /// <summary>Writes the whole session now (no-op before startup finished or during New Game).</summary>
        public void SaveNow()
        {
            if (!_ready || _suppressed || !savingEnabled) return;
            SaveData data = Capture();
            if (data == null) return;
            SaveWriteResult result = _slots.Write(data);
            LastWriteResult = result;
            _lastWrite = Time.unscaledTime;
            _dirty = false;
            if (result == SaveWriteResult.Ok)
            {
                LastSavedAt = _lastWrite;
            }
            else if (!_warnedStorage)
            {
                _warnedStorage = true;
                profileHost.Notify("Progress can't be saved in this browser (storage blocked or full).");
            }
            Saved?.Invoke(result);
        }

        /// <summary>
        /// Deletes the local save and restarts the village scene as a brand-new game (starter kit, starter
        /// furniture, quest from step 1). Nothing is written afterwards by this session.
        /// </summary>
        public void StartNewGame()
        {
            _suppressed = true;
            _slots?.DeleteAll();
            Scene scene = gameObject.scene;
            SceneManager.LoadScene(scene.buildIndex >= 0 ? scene.buildIndex : SceneManager.GetActiveScene().buildIndex, LoadSceneMode.Single);
        }

        private SaveData Capture()
        {
            var data = new SaveData
            {
                profile = profileHost.Profile.ToData(),
                clock = clockHost.CaptureState(),
                farm = farmHost.CaptureState(),
                house = housingHost.CaptureState(),
                quest = questHost.CaptureState(),
            };
            if (data.farm == null || data.house == null || data.quest == null) return null; // a system is not running
            return data;
        }

        private bool Validate(SaveData data, out string error)
        {
            if (!PlayerProfile.TryFromData(data.profile, profileHost.Catalog, out PlayerProfile profile, out error)) return false;
            profile.Dispose();
            return clockHost.ValidateState(data.clock, out error)
                && farmHost.ValidateState(data.farm, out error)
                && housingHost.ValidateState(data.house, out error)
                && questHost.ValidateState(data.quest, out error);
        }

        /// <summary>All parts were validated: hand them to the hosts before they initialise.</summary>
        private void Apply(SaveData data)
        {
            if (!PlayerProfile.TryFromData(data.profile, profileHost.Catalog, out PlayerProfile profile, out string error) ||
                !profileHost.UseLoadedProfile(profile))
            {
                profile?.Dispose();
                Debug.LogError("[Lifetopia] Saved profile could not be applied: " + error, this);
                LoadOutcome = SaveLoadOutcome.Unreadable;
                return;
            }
            if (!clockHost.TryRestoreState(data.clock, out error)) Debug.LogError("[Lifetopia] Saved clock: " + error, this);
            if (!housingHost.SetPendingLayout(data.house)) Debug.LogError("[Lifetopia] Saved house could not be queued.", this);
            farmHost.SetPendingState(data.farm);
            if (!questHost.TryRestoreState(data.quest, out error)) Debug.LogError("[Lifetopia] Saved quest: " + error, this);
        }

        private void MarkDirty()
        {
            if (!_dirty) _dirtySince = Time.unscaledTime;
            _dirty = true;
        }

        /// <summary>Quest progress and rewards: write almost at once (rewards must be saved with their coins).</summary>
        private void SaveSoon()
        {
            MarkDirty();
            _dirtySince = Time.unscaledTime - quietSeconds;
        }

        private void OnCoins(int _) => MarkDirty();
        private void OnHotbar(int _) => MarkDirty();
        private void OnInsideChanged(bool _) => SaveSoon();
    }
}
