using System;
using Lifetopia.Economy;
using Lifetopia.Farming;
using Lifetopia.Fishing;
using Lifetopia.Housing;
using Lifetopia.InventorySystem;
using Lifetopia.Player;
using Lifetopia.Quests;
using Lifetopia.TimeSystem;
using Lifetopia.UI;
using UnityEngine;

namespace Lifetopia.Audio
{
    /// <summary>
    /// Listens to gameplay events that ALREADY happened and asks <see cref="AudioManager"/> for the matching cue.
    /// It never performs, repeats or undoes a game action, never awards and never saves.
    /// - One cue per event (no doubles): a trade plays buy/sell only (no extra coin/wallet sound); a farm action plays
    ///   once, on the pose's contact frame (<see cref="PlayerActionAnimator.FarmContact"/>), or at once without pose art;
    ///   a completed quest plays its fanfare, the reward chime follows after it.
    /// - Fishing reel loop: starts on the bite, stops on success, failure, cancel, idle, focus loss, disable and destroy;
    ///   it restarts after focus returns only if the timing window is still open.
    /// - Nothing plays during <see cref="startupGraceSeconds"/> after the scene starts (save restore, starter furniture).
    /// Subscriptions are made in Start and removed in OnDestroy; the interior's decorating controller is followed while
    /// the player is inside.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameAudioEvents : MonoBehaviour
    {
        [Serializable]
        public struct SpeakerPitch
        {
            public string speaker;
            [Range(0.5f, 2f)] public float pitch;
        }

        [SerializeField] private AudioManager audioManager;

        [Header("Gameplay sources (all optional)")]
        [SerializeField] private FarmFieldHost farm;
        [Tooltip("When set, farm sounds wait for the pose's contact frame.")]
        [SerializeField] private PlayerActionAnimator actionAnimator;
        [SerializeField] private FishingController fishing;
        [SerializeField] private MarketPanelUI market;
        [SerializeField] private HomeTransitionController home;
        [SerializeField] private InventoryPanelUI inventory;
        [SerializeField] private PlayerProfileHost profile;
        [SerializeField] private DialogueUI dialogue;
        [SerializeField] private QuestHost quest;
        [SerializeField] private GameClockHost clock;
        [SerializeField] private GameMenuUI menu;

        [Header("Tuning")]
        [SerializeField, Range(0f, 3f)] private float startupGraceSeconds = 0.6f;
        [Tooltip("Delay of the reward chime after the quest fanfare (real seconds).")]
        [SerializeField, Range(0f, 3f)] private float rewardDelaySeconds = 1.1f;
        [SerializeField] private bool playDayStart = true;
        [SerializeField] private SpeakerPitch[] speakerPitches =
        {
            new SpeakerPitch { speaker = "Rio", pitch = 1.0f },
            new SpeakerPitch { speaker = "Maya", pitch = 1.1f },
            new SpeakerPitch { speaker = "Kai", pitch = 0.95f },
        };

        private bool _subscribed;
        private float _armedAt;
        private FishingState _fishState = FishingState.Idle;
        private int _questStep = -1;
        private int _completedFrame = -1;
        private float _rewardAt = -1f;
        private DecoratingController _decorating;
        private Hotbar _hotbar;

        /// <summary>Last cue requested (tests and diagnostics).</summary>
        public AudioCue LastRequested { get; private set; }
        public bool Armed => Time.unscaledTime >= _armedAt;

        /// <summary>Tests: arm immediately.</summary>
        public void ArmNow() => _armedAt = 0f;

        public void Configure(AudioManager manager, FishingController fishingController = null, FarmFieldHost farmHost = null,
            PlayerActionAnimator animator = null, QuestHost questHost = null)
        {
            audioManager = manager;
            if (fishingController != null) fishing = fishingController;
            if (farmHost != null) farm = farmHost;
            if (animator != null) actionAnimator = animator;
            if (questHost != null) quest = questHost;
        }

        private void Start()
        {
            if (audioManager == null)
            {
                Debug.LogWarning("[Lifetopia] GameAudioEvents has no AudioManager; gameplay sounds are off.", this);
                enabled = false;
                return;
            }
            _armedAt = Time.unscaledTime + startupGraceSeconds;
            Subscribe(true);
        }

        private void OnDestroy()
        {
            if (_subscribed) Subscribe(false);
            StopReel();
        }

        private void OnDisable() => StopReel();

        private void Subscribe(bool on)
        {
            if (on == _subscribed) return;
            _subscribed = on;

            if (actionAnimator != null) { if (on) actionAnimator.FarmContact += OnFarmContact; else actionAnimator.FarmContact -= OnFarmContact; }
            else if (farm != null) { if (on) farm.ActionSucceeded += OnFarmSucceeded; else farm.ActionSucceeded -= OnFarmSucceeded; }
            if (farm != null) { if (on) farm.ActionFailed += OnFarmFailed; else farm.ActionFailed -= OnFarmFailed; }

            if (fishing != null) { if (on) fishing.VisualStateChanged += OnFishing; else fishing.VisualStateChanged -= OnFishing; }

            if (market != null)
            {
                if (on) { market.Opened += OnPanelOpened; market.Closed += OnPanelClosed; market.Traded += OnTraded; }
                else { market.Opened -= OnPanelOpened; market.Closed -= OnPanelClosed; market.Traded -= OnTraded; }
            }

            if (home != null)
            {
                if (on) { home.TransitionStarted += OnDoorTransition; home.InsideChanged += OnInsideChanged; }
                else { home.TransitionStarted -= OnDoorTransition; home.InsideChanged -= OnInsideChanged; }
            }
            if (!on) FollowDecorating(null);
            else if (home != null && home.IsInside && home.Interior != null) FollowDecorating(home.Interior.Decorating);

            if (inventory != null)
            {
                if (on) { inventory.Opened += OnPanelOpened; inventory.Closed += OnPanelClosed; inventory.ItemPickedUp += OnPickedUp; inventory.ItemDropped += OnDropped; }
                else { inventory.Opened -= OnPanelOpened; inventory.Closed -= OnPanelClosed; inventory.ItemPickedUp -= OnPickedUp; inventory.ItemDropped -= OnDropped; }
            }

            if (on) _hotbar = profile != null && profile.Profile != null ? profile.Profile.Hotbar : null;
            if (_hotbar != null) { if (on) _hotbar.SelectionChanged += OnHotbarSelected; else _hotbar.SelectionChanged -= OnHotbarSelected; }

            if (dialogue != null)
            {
                if (on) { dialogue.Opened += OnDialogueOpened; dialogue.LineAdvanced += OnDialogueNext; }
                else { dialogue.Opened -= OnDialogueOpened; dialogue.LineAdvanced -= OnDialogueNext; }
            }

            if (quest != null)
            {
                if (on)
                {
                    _questStep = quest.Progress != null ? quest.Progress.StepIndex : -1;
                    if (quest.Progress != null) { quest.Progress.Changed += OnQuestChanged; quest.Progress.Completed += OnQuestCompleted; }
                    quest.RewardPaid += OnRewardPaid;
                }
                else
                {
                    if (quest.Progress != null) { quest.Progress.Changed -= OnQuestChanged; quest.Progress.Completed -= OnQuestCompleted; }
                    quest.RewardPaid -= OnRewardPaid;
                }
            }

            if (clock != null && clock.Clock != null) { if (on) clock.Clock.DayChanged += OnDayChanged; else clock.Clock.DayChanged -= OnDayChanged; }

            if (menu != null)
            {
                if (on) { menu.Opened += OnPanelOpened; menu.Closed += OnPanelClosed; menu.Navigated += OnMenuNavigated; }
                else { menu.Opened -= OnPanelOpened; menu.Closed -= OnPanelClosed; menu.Navigated -= OnMenuNavigated; }
            }

            if (on) audioManager.FocusResumed += OnFocusResumed;
            else audioManager.FocusResumed -= OnFocusResumed;
        }

        private void Update()
        {
            // Delayed reward chime only (one comparison per frame otherwise).
            if (_rewardAt < 0f || Time.unscaledTime < _rewardAt) return;
            _rewardAt = -1f;
            Play(AudioCue.Reward);
        }

        private bool Play(AudioCue cue, float pitch = 1f)
        {
            if (!Armed || audioManager == null) return false;
            LastRequested = cue;
            return audioManager.PlaySfx(cue, pitch);
        }

        // ---- Farming ----------------------------------------------------------------------------------------

        public static AudioCue CueForFarm(FarmAction action) => action switch
        {
            FarmAction.Till => AudioCue.FarmTill,
            FarmAction.Plant => AudioCue.FarmPlant,
            FarmAction.Water => AudioCue.FarmWater,
            FarmAction.Harvest => AudioCue.FarmHarvest,
            _ => AudioCue.None,
        };

        internal void OnFarmContact(FarmAction action) => Play(CueForFarm(action));
        internal void OnFarmSucceeded(FarmAction action, int _) => Play(CueForFarm(action));
        private void OnFarmFailed(FarmResult _) => Play(AudioCue.UiError);

        // ---- Fishing ----------------------------------------------------------------------------------------

        public static AudioCue CueForFishing(FishingState state) => state switch
        {
            FishingState.Casting => AudioCue.FishCast,
            FishingState.WaitingForBite => AudioCue.FishSplash,
            FishingState.Timing => AudioCue.FishBite,
            FishingState.Success => AudioCue.FishCatch,
            FishingState.Failure => AudioCue.FishFail,
            FishingState.Cancelled => AudioCue.FishCancel,
            _ => AudioCue.None,
        };

        /// <summary>True while the reel loop belongs to <paramref name="state"/> (only the timing window).</summary>
        public static bool ReelLoops(FishingState state) => state == FishingState.Timing;

        internal void OnFishing(FishingState state)
        {
            _fishState = state;
            if (!ReelLoops(state)) StopReel();
            AudioCue cue = CueForFishing(state);
            if (cue != AudioCue.None) Play(cue);
            if (ReelLoops(state) && Armed) audioManager.StartLoop(AudioCue.FishReelLoop);
        }

        private void StopReel()
        {
            if (audioManager != null) audioManager.StopLoop();
        }

        private void OnFocusResumed()
        {
            if (ReelLoops(_fishState) && fishing != null && fishing.IsFishing) audioManager.StartLoop(AudioCue.FishReelLoop);
        }

        // ---- Market / panels / inventory ---------------------------------------------------------------------

        internal void OnTraded(TradeRecord record) => Play(record.Mode == TradeMode.Sell ? AudioCue.MarketSell : AudioCue.MarketBuy);
        private void OnPanelOpened() => Play(AudioCue.UiOpen);
        private void OnPanelClosed() => Play(AudioCue.UiClose);
        private void OnPickedUp() => Play(AudioCue.UiPickup);
        private void OnDropped(bool moved) => Play(moved ? AudioCue.UiDrop : AudioCue.UiError);
        private void OnHotbarSelected(int _) => Play(AudioCue.UiSelect);
        private void OnMenuNavigated() => Play(AudioCue.UiClick);

        // ---- Housing ----------------------------------------------------------------------------------------

        private void OnDoorTransition(bool entering) => Play(AudioCue.DoorOpen);

        private void OnInsideChanged(bool inside)
        {
            Play(AudioCue.DoorClose);
            FollowDecorating(inside && home != null && home.Interior != null ? home.Interior.Decorating : null);
        }

        private void FollowDecorating(DecoratingController next)
        {
            if (_decorating == next) return;
            if (_decorating != null) { _decorating.Feedback -= OnDecor; _decorating.OpenChanged -= OnDecorOpen; }
            _decorating = next;
            if (_decorating != null) { _decorating.Feedback += OnDecor; _decorating.OpenChanged += OnDecorOpen; }
        }

        public static AudioCue CueForDecor(DecorFeedback f) => f switch
        {
            DecorFeedback.Placed => AudioCue.HousePlace,
            DecorFeedback.Moved => AudioCue.HousePlace,
            DecorFeedback.Rotated => AudioCue.HouseRotate,
            DecorFeedback.Stored => AudioCue.HouseStore,
            _ => AudioCue.UiError,
        };

        private void OnDecor(DecorFeedback f) => Play(CueForDecor(f));
        private void OnDecorOpen(bool open) => Play(open ? AudioCue.UiOpen : AudioCue.UiClose);

        // ---- NPC / quest / day ------------------------------------------------------------------------------

        private void OnDialogueOpened() => Play(AudioCue.NpcTalk, PitchFor(dialogue != null ? dialogue.Speaker : null));
        private void OnDialogueNext() => Play(AudioCue.UiDialogNext);

        public float PitchFor(string speaker)
        {
            if (!string.IsNullOrEmpty(speaker) && speakerPitches != null)
                foreach (SpeakerPitch p in speakerPitches)
                    if (!string.IsNullOrEmpty(p.speaker) && speaker.IndexOf(p.speaker, StringComparison.OrdinalIgnoreCase) >= 0)
                        return p.pitch;
            return 1f;
        }

        private void OnQuestChanged()
        {
            QuestProgress p = quest != null ? quest.Progress : null;
            if (p == null) return;
            int step = p.StepIndex;
            bool advanced = step > _questStep;
            _questStep = step;
            if (advanced && !p.IsComplete) Play(AudioCue.QuestStep);
        }

        internal void OnQuestCompleted()
        {
            _completedFrame = Time.frameCount;
            Play(AudioCue.QuestComplete);
        }

        internal void OnRewardPaid(int _)
        {
            if (!Armed) return;
            if (Time.frameCount == _completedFrame)
            {
                // Same moment as the fanfare: the chime follows it instead of overlapping.
                _rewardAt = Time.unscaledTime + rewardDelaySeconds;
            }
            else Play(AudioCue.Reward);
        }

        private void OnDayChanged(int _)
        {
            if (playDayStart) Play(AudioCue.DayStart);
        }
    }
}
