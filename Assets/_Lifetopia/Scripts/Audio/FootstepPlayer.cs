using Lifetopia.Housing;
using Lifetopia.Player;
using UnityEngine;

namespace Lifetopia.Audio
{
    /// <summary>
    /// Footsteps on the walk animation's foot-contact frames (<see cref="SpriteCharacterView.WalkFrameShown"/>), so
    /// they only play with real movement (pushing into a wall shows idle and stays quiet). The surface comes from
    /// <see cref="AudioZoneMap"/> at the feet: grass/dirt, sand, wood dock; inside the house the floor is wood.
    /// Each step uses a pitch/volume variation different from the previous one.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FootstepPlayer : MonoBehaviour
    {
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private SpriteCharacterView view;
        [SerializeField] private Transform feet;
        [SerializeField] private AudioZoneMap zones;
        [SerializeField] private HomeTransitionController home;
        [SerializeField] private FootstepSurface indoorSurface = FootstepSurface.Wood;
        [Tooltip("Random volume change ± per step.")]
        [SerializeField, Range(0f, 0.2f)] private float volumeVariation = 0.05f;

        private int _lastVariation = -1;
        private bool _subscribed;

        public FootstepSurface LastSurface { get; private set; }
        public int StepCount { get; private set; }

        private void OnEnable()
        {
            if (view == null || _subscribed) return;
            view.WalkFrameShown += OnWalkFrame;
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (!_subscribed) return;
            if (view != null) view.WalkFrameShown -= OnWalkFrame;
            _subscribed = false;
        }

        /// <summary>Runtime wiring (tests / tools).</summary>
        public void Configure(AudioManager manager, AudioZoneMap zoneMap, Transform feetTransform)
        {
            audioManager = manager;
            zones = zoneMap;
            feet = feetTransform;
        }

        public FootstepSurface SurfaceAt(Vector2 p)
        {
            if (home != null && home.IsInside) return indoorSurface;
            return zones != null ? zones.SurfaceAt(p) : FootstepSurface.Grass;
        }

        internal void OnWalkFrame(int frame, int frameCount)
        {
            if (!FootstepRules.IsContactFrame(frame, frameCount) || audioManager == null) return;
            Vector2 at = feet != null ? (Vector2)feet.position : (Vector2)transform.position;
            LastSurface = SurfaceAt(at);
            _lastVariation = FootstepRules.NextVariation(_lastVariation, Random.value);
            float volume = 1f + Random.Range(-volumeVariation, volumeVariation);
            if (audioManager.PlaySfx(FootstepRules.CueFor(LastSurface), FootstepRules.PitchSteps[_lastVariation], volume)) StepCount++;
        }
    }
}
