using UnityEngine;
using UnityEngine.Audio;

namespace Lifetopia.Audio
{
    /// <summary>
    /// Background music: one <see cref="CrossfadeChannel"/> on the Music group, soft 2 s equal-power crossfade.
    /// Updates only while a fade runs. Owned and driven by <see cref="AudioManager"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MusicPlayer : MonoBehaviour
    {
        [SerializeField] private AudioMixerGroup output;
        [SerializeField, Range(0.1f, 6f)] private float crossfadeSeconds = 2f;

        private CrossfadeChannel _channel;

        public float CrossfadeSeconds => crossfadeSeconds;
        public AudioCue Current => Channel.Cue;
        public bool IsFading => Channel.IsFading;
        public int PlayingCount => Channel.PlayingCount;
        public AudioSource CurrentSource => Channel.CurrentSource;
        internal CrossfadeChannel Channel => _channel ??= new CrossfadeChannel(gameObject, "Music", output);

        private void Awake()
        {
            _ = Channel;
            enabled = false;
        }

        /// <summary>Crossfades to the cue's clip; false when it is already playing (or has no clip and nothing plays).</summary>
        public bool Play(AudioCueSet set, AudioCue cue, float seconds = -1f)
        {
            AudioCueSet.Entry e = default;
            bool has = set != null && cue != AudioCue.None && set.TryGet(cue, out e);
            bool changed = Channel.Play(has ? cue : AudioCue.None, has ? e.clip : null, has ? e.volume : 0f,
                seconds >= 0f ? seconds : crossfadeSeconds);
            if (changed) enabled = true;
            return changed;
        }

        public void SetBusGain(float gain) => Channel.SetBusGain(gain);

        public void RampScale(float target, float seconds)
        {
            Channel.RampScale(target, seconds);
            enabled = true;
        }

        public void StopAll()
        {
            Channel.StopAll();
            enabled = false;
        }

        private void Update()
        {
            if (!Channel.Tick(Time.unscaledDeltaTime)) enabled = false;
        }

        private void OnDestroy() => _channel?.StopAll();
    }
}
