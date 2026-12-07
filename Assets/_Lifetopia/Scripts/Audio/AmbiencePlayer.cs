using UnityEngine;
using UnityEngine.Audio;

namespace Lifetopia.Audio
{
    /// <summary>
    /// Ambience: two layers on the Ambience group (main layer + an optional second one, e.g. waves under the night
    /// insects on the beach), each with a 1.5 s equal-power crossfade. Updates only while a fade runs.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AmbiencePlayer : MonoBehaviour
    {
        [SerializeField] private AudioMixerGroup output;
        [SerializeField, Range(0.1f, 6f)] private float crossfadeSeconds = 1.5f;

        private CrossfadeChannel _primary, _secondary;

        public AudioCue Primary => PrimaryChannel.Cue;
        public AudioCue Secondary => SecondaryChannel.Cue;
        public bool IsFading => PrimaryChannel.IsFading || SecondaryChannel.IsFading;
        public int PlayingCount => PrimaryChannel.PlayingCount + SecondaryChannel.PlayingCount;
        private CrossfadeChannel PrimaryChannel => _primary ??= new CrossfadeChannel(gameObject, "Ambience", output);
        private CrossfadeChannel SecondaryChannel => _secondary ??= new CrossfadeChannel(gameObject, "AmbienceLayer", output);

        private void Awake()
        {
            _ = PrimaryChannel;
            _ = SecondaryChannel;
            enabled = false;
        }

        /// <summary>Sets both layers (None = silent layer). Layers already playing their cue keep playing.</summary>
        public bool Play(AudioCueSet set, AudioCue primary, AudioCue secondary)
        {
            bool a = PlayLayer(PrimaryChannel, set, primary);
            bool b = PlayLayer(SecondaryChannel, set, secondary);
            if (a || b) enabled = true;
            return a || b;
        }

        public void SetBusGain(float gain)
        {
            PrimaryChannel.SetBusGain(gain);
            SecondaryChannel.SetBusGain(gain);
        }

        public void RampScale(float target, float seconds)
        {
            PrimaryChannel.RampScale(target, seconds);
            SecondaryChannel.RampScale(target, seconds);
            enabled = true;
        }

        public void StopAll()
        {
            PrimaryChannel.StopAll();
            SecondaryChannel.StopAll();
            enabled = false;
        }

        private bool PlayLayer(CrossfadeChannel channel, AudioCueSet set, AudioCue cue)
        {
            AudioCueSet.Entry e = default;
            bool has = set != null && cue != AudioCue.None && set.TryGet(cue, out e);
            return channel.Play(has ? cue : AudioCue.None, has ? e.clip : null, has ? e.volume : 0f, crossfadeSeconds);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool a = PrimaryChannel.Tick(dt);
            bool b = SecondaryChannel.Tick(dt);
            if (!a && !b) enabled = false;
        }

        private void OnDestroy()
        {
            _primary?.StopAll();
            _secondary?.StopAll();
        }
    }
}
