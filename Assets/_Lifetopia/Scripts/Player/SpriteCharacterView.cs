using UnityEngine;

namespace Lifetopia.Player
{
    /// <summary>
    /// Shows the player's baked sprite frames from a CharacterAnimationSet.
    /// Direction comes from PlayerFacing (last facing is kept when the player stops).
    /// Walk plays only while there is move intent AND real Rigidbody speed, so pushing into a
    /// wall shows idle, not walking in place. It never mirrors, bobs or scales the sprite to fake
    /// motion. Missing clips fall back to idle, then to idle Down (SpriteFrameMath.ResolveClip).
    /// M3.8-B: <see cref="PlayAction"/> temporarily shows an action clip (farming/fishing pose) instead of
    /// idle/walk. Actions are visual only; the root, collider and movement are untouched. A one-shot action
    /// returns to idle/walk when it ends (or, if interruptible, as soon as the player walks).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpriteCharacterView : MonoBehaviour
    {
        [SerializeField] private PlayerFacing facing;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private CharacterAnimationSet animationSet;

        [Tooltip("Optional. When set, walk art needs actual speed, not only input.")]
        [SerializeField] private PlayerMotor2D motor;

        [Tooltip("Speed (units/s) at or above which the walk clip plays.")]
        [SerializeField, Min(0f)] private float minWalkSpeed = 0.5f;

        [Tooltip("How long a blocked-but-pushing state must last before switching walk -> idle. " +
                 "Prevents flicker when brushing past colliders.")]
        [SerializeField, Min(0f)] private float blockedDebounce = 0.08f;

        private Sprite[] _frames;
        private float _fps;
        private float _clipTime;
        private int _shownIndex = -1;
        private bool _hasClip;
        private bool _requestedWalking;
        private FacingDirection _requestedDirection;
        private float _pendingTime;
        private System.Func<bool, FacingDirection, bool> _hasFrames;

        private readonly ActionPlayback _action = new ActionPlayback();
        private Sprite[] _actionFrames;
        private bool _actionActive;
        private bool _actionHoldLast;
        private bool _actionInterruptible;
        private int _actionShown = -1;

        /// <summary>Raised once when an action reaches its contact frame (cosmetic feedback only).</summary>
        public event System.Action ActionContact;
        /// <summary>Raised when an action ends or is stopped (for any reason).</summary>
        public event System.Action ActionEnded;
        /// <summary>
        /// Raised when a WALK frame is shown (frame index, frames in the clip), only while the walk clip plays, i.e.
        /// with real movement (M3.8-C footsteps). Cosmetic listeners only.
        /// </summary>
        public event System.Action<int, int> WalkFrameShown;

        public bool IsPlayingAction => _actionActive;
        /// <summary>Frame of the current action (-1 when none).</summary>
        public int ActionFrame => _actionActive ? _action.Frame : -1;

        /// <summary>Clip actually shown after fallback (for tests and debugging).</summary>
        public bool ShownWalking { get; private set; }
        public FacingDirection ShownDirection { get; private set; }
        public int ShownFrame => _shownIndex;
        public Sprite ShownSprite => spriteRenderer != null ? spriteRenderer.sprite : null;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            _hasFrames = (w, d) => animationSet != null && animationSet.HasFrames(w, d);
        }

        private void OnEnable()
        {
            _hasClip = false;
            _pendingTime = 0f;
            UpdateState(0f);
        }

        private void OnDisable() => StopAction();

        /// <summary>
        /// Shows <paramref name="frames"/> instead of idle/walk. <paramref name="holdLast"/>: a one-shot keeps its last
        /// frame until <see cref="StopAction"/>; otherwise it returns to idle/walk when done. <paramref name="interruptible"/>:
        /// walking ends the action at once. Returns false (nothing changes) when there are no frames.
        /// </summary>
        public bool PlayAction(Sprite[] frames, float fps, bool loop, int contactFrame, bool holdLast, bool interruptible)
        {
            if (spriteRenderer == null || !CharacterActionSet.IsComplete(frames)) return false;
            if (_actionActive) EndAction(false);
            _actionFrames = frames;
            _actionHoldLast = holdLast && !loop;
            _actionInterruptible = interruptible;
            _actionActive = true;
            _actionShown = -1;
            _action.Start(frames.Length, fps, loop, contactFrame);
            ShowActionFrame(_action.Frame);
            if (_action.ContactReached) ActionContact?.Invoke();
            return true;
        }

        /// <summary>Ends any action and returns to idle/walk at once.</summary>
        public void StopAction()
        {
            if (_actionActive) EndAction(true);
        }

        private void EndAction(bool reselect)
        {
            _actionActive = false;
            _actionFrames = null;
            _actionShown = -1;
            _action.Stop();
            if (reselect)
            {
                _hasClip = false; // force idle/walk to be shown again
                if (isActiveAndEnabled) UpdateState(0f);
            }
            ActionEnded?.Invoke();
        }

        private bool UpdateAction(float deltaTime)
        {
            if (!_actionActive) return false;
            if (_actionInterruptible && facing != null && facing.IsWalking) { EndAction(true); return false; }
            int frame = _action.Advance(deltaTime);
            if (_action.ContactReached) ActionContact?.Invoke();
            if (!_actionActive) return false; // a listener stopped it
            if (_action.Finished && !_actionHoldLast) { EndAction(true); return false; }
            ShowActionFrame(frame);
            return true;
        }

        private void ShowActionFrame(int index)
        {
            if (index == _actionShown || _actionFrames == null) return;
            _actionShown = index;
            spriteRenderer.sprite = _actionFrames[index];
        }

        private void LateUpdate()
        {
            if (UpdateAction(Time.deltaTime)) return;
            UpdateState(Time.deltaTime);
            if (_frames == null || _frames.Length <= 1) return;
            _clipTime += Time.deltaTime;
            ShowFrame(SpriteFrameMath.FrameIndex(_clipTime, _fps, _frames.Length));
        }

        private void UpdateState(float deltaTime)
        {
            if (facing == null) return;
            bool intent = facing.IsWalking;
            float speed = motor != null ? motor.Velocity.magnitude : (intent ? float.MaxValue : 0f);
            bool walking = SpriteFrameMath.IsVisiblyWalking(intent, speed, minWalkSpeed);
            FacingDirection direction = facing.Facing;

            if (_hasClip && _requestedWalking && !walking && intent)
            {
                // Still pushing but speed dropped (blocked): only switch to idle if it lasts.
                // Starting to walk and releasing input stay immediate.
                _pendingTime += deltaTime;
                if (_pendingTime < blockedDebounce) walking = _requestedWalking;
            }
            else
            {
                _pendingTime = 0f;
            }

            if (_hasClip && walking == _requestedWalking && direction == _requestedDirection) return;
            _pendingTime = 0f;
            _requestedWalking = walking;
            _requestedDirection = direction;
            _hasClip = true;
            SelectClip(walking, direction);
        }

        private void SelectClip(bool walkingRequested, FacingDirection directionRequested)
        {
            _clipTime = 0f;
            _shownIndex = -1;
            _frames = null;
            if (spriteRenderer == null || animationSet == null) return;

            if (!SpriteFrameMath.ResolveClip(walkingRequested, directionRequested, _hasFrames,
                    out bool walking, out FacingDirection direction))
            {
                return; // No art at all: keep whatever sprite the renderer already has.
            }

            ShownWalking = walking;
            ShownDirection = direction;
            _frames = animationSet.Frames(walking, direction);
            _fps = animationSet.Clip(walking).framesPerSecond;
            ShowFrame(0);
        }

        private void ShowFrame(int index)
        {
            if (index == _shownIndex) return;
            _shownIndex = index;
            spriteRenderer.sprite = _frames[index];
            if (ShownWalking) WalkFrameShown?.Invoke(index, _frames.Length);
        }
    }
}
