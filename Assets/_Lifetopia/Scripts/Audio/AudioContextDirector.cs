using Lifetopia.Housing;
using Lifetopia.TimeSystem;
using UnityEngine;

namespace Lifetopia.Audio
{
    /// <summary>
    /// Decides the music/ambience context from state that already exists: inside the house
    /// (<see cref="HomeTransitionController.InsideChanged"/>), night (<see cref="IGameClock.Period"/>) and the beach
    /// (player position in a beach zone of <see cref="AudioZoneMap"/>). The beach uses <see cref="ZoneHysteresis"/>
    /// (dwell time + exit margin) so walking along the boundary never flips the music back and forth. The position is
    /// sampled a few times per second, not every frame. Menus, market and dialogs do not change the context.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioContextDirector : MonoBehaviour
    {
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private Transform player;
        [SerializeField] private AudioZoneMap zones;
        [SerializeField] private HomeTransitionController home;
        [SerializeField] private GameClockHost clock;

        [SerializeField, Range(0.05f, 1f)] private float sampleSeconds = 0.25f;
        [Tooltip("Seconds inside the beach before beach music starts.")]
        [SerializeField, Range(0f, 5f)] private float enterSeconds = 0.75f;
        [Tooltip("Seconds outside the beach (beyond the margin) before village music returns.")]
        [SerializeField, Range(0f, 5f)] private float exitSeconds = 1.5f;
        [Tooltip("World units the beach is grown by before leaving counts.")]
        [SerializeField, Range(0f, 4f)] private float exitMargin = 1.25f;

        private ZoneHysteresis _beach;
        private float _sinceSample;
        private bool _started;
        private IGameClock _clock;

        public AudioContextState Current { get; private set; }
        public bool OnBeach => _beach != null && _beach.Inside;

        private void Start()
        {
            if (audioManager == null) { enabled = false; return; }
            _beach = new ZoneHysteresis(enterSeconds, exitSeconds, exitMargin);
            _clock = clock != null ? clock.Clock : null;
            if (_clock != null) { _clock.PeriodChanged += OnPeriodChanged; _clock.TimeJumped += Push; }
            if (home != null) home.InsideChanged += OnInsideChanged;
            _beach.Force(player != null && zones != null && zones.IsBeach(player.position));
            _started = true;
            Push();
        }

        private void OnDestroy()
        {
            if (!_started) return;
            if (_clock != null) { _clock.PeriodChanged -= OnPeriodChanged; _clock.TimeJumped -= Push; }
            if (home != null) home.InsideChanged -= OnInsideChanged;
        }

        private void Update()
        {
            _sinceSample += Time.unscaledDeltaTime;
            if (_sinceSample < sampleSeconds) return;
            float dt = _sinceSample;
            _sinceSample = 0f;
            if (player == null || zones == null) return;
            bool inside = home != null && home.IsInside;
            if (inside) return; // the house is elsewhere in the world; keep the outdoor state for when the player leaves
            Vector2 p = player.position;
            if (_beach.Step(zones.IsBeach(p), zones.IsBeach(p, exitMargin), dt)) Push();
        }

        private void OnPeriodChanged(TimeOfDayPeriod _) => Push();

        private void OnInsideChanged(bool inside)
        {
            // Back outside: the player stands at the door, re-evaluate the beach at once (no stale state).
            if (!inside && player != null && zones != null) _beach.Force(zones.IsBeach(player.position));
            Push();
        }

        private void Push()
        {
            bool inside = home != null && home.IsInside;
            bool night = _clock != null && _clock.Period == TimeOfDayPeriod.Night;
            Current = new AudioContextState(inside, night, _beach != null && _beach.Inside);
            audioManager.SetContext(Current);
        }
    }
}
