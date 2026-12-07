using Lifetopia.Farming;
using Lifetopia.Fishing;
using Lifetopia.Quests;
using Lifetopia.Vfx;
using UnityEngine;

namespace Lifetopia.Player
{
    /// <summary>
    /// M3.8-B: turns gameplay events that ALREADY happened into player poses and small effects.
    /// - Farming: after a successful till/plant/water/harvest (<see cref="FarmFieldHost.ActionSucceeded"/>) the matching
    ///   one-shot pose plays facing the plot that was worked (the player turns to it); its contact frame shows soil/water/harvest VFX on that plot.
    ///   Walking interrupts the pose. The farm rules ran before this; nothing here can repeat or undo them.
    /// - Fishing: follows <see cref="FishingController.VisualStateChanged"/>: cast (stretched to the session's cast
    ///   time), wait loop, reel loop during the timing window, catch / fail held until the attempt closes.
    ///   The rod tip of the shown frame feeds <see cref="FishingView"/> so there is one line and one bobber.
    /// - Reward sparkle on a caught fish (catch contact frame) and when a quest reward is paid.
    /// Without an action set (public build) nothing changes: idle/walk art and the existing feedback stay.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerActionAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteCharacterView view;
        [SerializeField] private PlayerFacing facing;
        [SerializeField] private CharacterActionSet actions;
        [SerializeField] private FarmFieldHost farm;
        [SerializeField] private FishingController fishing;
        [SerializeField] private QuestHost quests;
        [SerializeField] private VfxPlayer vfx;
        [Tooltip("Reward sparkle offset from the player's feet.")]
        [SerializeField] private Vector2 rewardOffset = new Vector2(0f, 1.7f);
        [Tooltip("Closer than this to the plot/bobber (world units, e.g. standing on the plot) keeps the current facing.")]
        [SerializeField, Min(0f)] private float faceDeadZone = 0.4f;

        private CharacterAction _current;
        private CharacterActionSet.ActionClip _currentClip;
        private FacingDirection _currentDir;
        private Vector3? _contactAt;
        private VfxKind _contactKind;
        private bool _subscribed;
        private bool _starting;
        private FarmAction? _pendingFarm;

        /// <summary>
        /// M3.8-C (sound sync): raised exactly once per successful farm action, at the pose's contact frame; at once when
        /// there is no pose art; or when the pose ends before its contact frame. Cosmetic listeners only.
        /// </summary>
        public event System.Action<FarmAction> FarmContact;

        public CharacterAction Current => _current;
        public CharacterActionSet Actions => actions;

        /// <summary>Runtime assignment (tests / tools).</summary>
        public void SetActions(CharacterActionSet set) => actions = set;

        /// <summary>Runtime wiring (tests / tools). Call while disabled; listeners attach in OnEnable.</summary>
        public void Bind(SpriteCharacterView characterView, PlayerFacing playerFacing, CharacterActionSet set,
            FarmFieldHost farmHost, FishingController fishingController, QuestHost questHost, VfxPlayer effects)
        {
            if (_subscribed) { Debug.LogWarning("[Lifetopia] PlayerActionAnimator.Bind while enabled is ignored.", this); return; }
            view = characterView;
            facing = playerFacing;
            actions = set;
            farm = farmHost;
            fishing = fishingController;
            quests = questHost;
            vfx = effects;
        }

        private void OnEnable()
        {
            if (_subscribed) return;
            if (view != null) { view.ActionContact += OnContact; view.ActionEnded += OnEnded; }
            if (farm != null) farm.ActionSucceeded += OnFarmAction;
            if (fishing != null) fishing.VisualStateChanged += OnFishingState;
            if (quests != null) quests.RewardPaid += OnRewardPaid;
            if (fishing != null && fishing.View != null) fishing.View.RodTipProvider = RodTip;
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (!_subscribed) return;
            if (view != null)
            {
                view.ActionContact -= OnContact;
                view.ActionEnded -= OnEnded;
                view.StopAction();
            }
            if (farm != null) farm.ActionSucceeded -= OnFarmAction;
            if (fishing != null) fishing.VisualStateChanged -= OnFishingState;
            if (quests != null) quests.RewardPaid -= OnRewardPaid;
            if (fishing != null && fishing.View != null && fishing.View.RodTipProvider == (System.Func<Vector2?>)RodTip)
                fishing.View.RodTipProvider = null;
            _subscribed = false;
            Clear();
        }

        /// <summary>
        /// Pure helper (tested): 4-way direction from the player's feet to a target (farm plot / bobber), the larger
        /// axis wins; within <paramref name="deadZone"/> the current facing is kept.
        /// </summary>
        public static FacingDirection DirectionToTarget(Vector2 from, Vector2 to, FacingDirection current, float deadZone)
        {
            Vector2 d = to - from;
            if (d.sqrMagnitude <= deadZone * deadZone) return current;
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) return d.x < 0f ? FacingDirection.Left : FacingDirection.Right;
            return d.y < 0f ? FacingDirection.Down : FacingDirection.Up;
        }

        /// <summary>Pose for a farm action (pure mapping, tested).</summary>
        public static CharacterAction ForFarm(FarmAction action) => action switch
        {
            FarmAction.Till => CharacterAction.Hoe,
            FarmAction.Plant => CharacterAction.Plant,
            FarmAction.Water => CharacterAction.Water,
            FarmAction.Harvest => CharacterAction.Harvest,
            _ => CharacterAction.None
        };

        /// <summary>Effect at the contact frame of a farm pose.</summary>
        public static VfxKind VfxForFarm(FarmAction action) => action switch
        {
            FarmAction.Water => VfxKind.Water,
            FarmAction.Harvest => VfxKind.Harvest,
            _ => VfxKind.Soil
        };

        /// <summary>Pose for a fishing state (pure mapping, tested). None = back to idle.</summary>
        public static CharacterAction ForFishing(FishingState state) => state switch
        {
            FishingState.Casting => CharacterAction.Cast,
            FishingState.WaitingForBite => CharacterAction.FishWait,
            FishingState.Timing => CharacterAction.Reel,
            FishingState.Success => CharacterAction.Catch,
            FishingState.Failure => CharacterAction.Fail,
            _ => CharacterAction.None
        };

        private void OnFarmAction(FarmAction action, int plotIndex)
        {
            DeliverFarmContact(); // a previous action whose contact never came
            _pendingFarm = action;
            if (fishing != null && fishing.IsFishing) { DeliverFarmContact(); return; } // never override a fishing pose
            CharacterAction pose = ForFarm(action);
            if (pose == CharacterAction.None) { DeliverFarmContact(); return; }
            Vector3? plot = farm != null ? farm.PlotPosition(plotIndex) : null;
            // Face the plot actually worked (revision 1): pose and the idle after it look at the plot.
            FacingDirection dir = plot.HasValue
                ? DirectionToTarget(transform.position, plot.Value, Facing, faceDeadZone)
                : Facing;
            if (facing != null) facing.Face(dir);
            if (!Play(pose, dir, holdLast: false, interruptible: true, fpsOverride: 0f, plot, VfxForFarm(action)))
            {
                if (plot.HasValue && vfx != null) vfx.Play(VfxForFarm(action), plot.Value); // no pose art: effect at once
                DeliverFarmContact();
            }
        }

        private void DeliverFarmContact()
        {
            if (!_pendingFarm.HasValue) return;
            FarmAction a = _pendingFarm.Value;
            _pendingFarm = null;
            FarmContact?.Invoke(a);
        }

        private void OnFishingState(FishingState state)
        {
            DeliverFarmContact();
            CharacterAction pose = ForFishing(state);
            if (pose == CharacterAction.None) { Stop(); return; }
            // Face the bobber (revision 2): uses that direction's frames when the set has them, else Down.
            // The player's own facing is not changed, so after fishing it returns to the prior facing.
            FacingDirection dir = fishing != null && fishing.View != null
                ? DirectionToTarget(transform.position, fishing.View.Anchor, FacingDirection.Down, faceDeadZone)
                : Facing;
            float fpsOverride = 0f;
            if (pose == CharacterAction.Cast && fishing != null)
            {
                // Stretch the cast frames over the session's real cast time (timing rules unchanged).
                float castSeconds = fishing.Settings.castSeconds;
                Sprite[] f = actions != null ? actions.Frames(pose, dir, out _) : null;
                if (f != null && castSeconds > 0f) fpsOverride = f.Length / castSeconds;
            }
            bool hold = pose == CharacterAction.Catch || pose == CharacterAction.Fail || pose == CharacterAction.Cast;
            Vector3? contact = pose == CharacterAction.Catch ? transform.position + (Vector3)rewardOffset : (Vector3?)null;
            if (!Play(pose, dir, hold, interruptible: false, fpsOverride, contact, VfxKind.Reward)) Stop();
        }

        private void OnRewardPaid(int _)
        {
            if (vfx != null) vfx.Play(VfxKind.Reward, transform.position + (Vector3)rewardOffset);
        }

        private FacingDirection Facing => facing != null ? facing.Facing : FacingDirection.Down;

        /// <summary>Direction of the pose being shown (after the Down fallback).</summary>
        public FacingDirection CurrentDirection => _currentDir;

        private bool Play(CharacterAction pose, FacingDirection direction, bool holdLast, bool interruptible, float fpsOverride,
            Vector3? contactAt, VfxKind contactKind)
        {
            if (view == null || actions == null) return false;
            CharacterActionSet.ActionClip clip = actions.Get(pose);
            Sprite[] frames = actions.Frames(pose, direction, out FacingDirection resolved);
            if (clip == null || frames == null) return false;
            float fps = fpsOverride > 0f ? fpsOverride : clip.framesPerSecond;
            // State is set before PlayAction: it ends the previous action (ActionEnded) and may hit contact on frame 0.
            _current = pose;
            _currentClip = clip;
            _currentDir = resolved;
            _contactAt = contactAt;
            _contactKind = contactKind;
            _starting = true;
            bool ok;
            try { ok = view.PlayAction(frames, fps, clip.loop, clip.contactFrame, holdLast, interruptible); }
            finally { _starting = false; }
            if (!ok) Clear();
            return ok;
        }

        private void Stop()
        {
            if (view != null && view.IsPlayingAction) view.StopAction();
            Clear();
        }

        private void Clear()
        {
            _current = CharacterAction.None;
            _currentClip = null;
            _contactAt = null;
        }

        private void OnContact()
        {
            if (_contactAt.HasValue && vfx != null) vfx.Play(_contactKind, _contactAt.Value);
            _contactAt = null;
            DeliverFarmContact();
        }

        private void OnEnded()
        {
            // PlayAction for a new pose ends the old one first: keep the new pose's state.
            if (_starting) return;
            Clear();
            DeliverFarmContact(); // pose interrupted (walking) before its contact frame
        }

        /// <summary>Rod tip of the shown fishing frame (offset from the feet), or null to use the view default.</summary>
        private Vector2? RodTip()
        {
            if (_currentClip == null || view == null || !view.IsPlayingAction) return null;
            if (_current < CharacterAction.Cast) return null;
            Vector2[] tips = _currentClip.RodTipsFor(_currentDir);
            int frame = view.ActionFrame;
            if (tips == null || frame < 0 || frame >= tips.Length) return null;
            return tips[frame];
        }
    }
}
