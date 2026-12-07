using UnityEngine;
using UnityEngine.Audio;

namespace Lifetopia.Audio
{
    /// <summary>
    /// One looping track with an equal-power crossfade between two AudioSources (A/B), driven by script because
    /// mixer snapshots/effects are not supported in Web builds. Asking for the track that is already playing does
    /// nothing, so opening a menu, the market or a dialog never restarts the music. No allocation per frame.
    /// Final volume = base (cue calibration) × fade × bus gain (only when the mixer is unavailable) × scale (unlock fade-in).
    /// </summary>
    public sealed class CrossfadeChannel
    {
        private readonly AudioSource[] _sources = new AudioSource[2];
        private readonly float[] _base = new float[2];
        private readonly float[] _level = new float[2];
        private int _current;          // index of the incoming/current source
        private float _outStart;       // level the outgoing source had when the fade began
        private float _t = 1f;         // 0..1 fade progress (1 = idle)
        private float _duration;
        private float _busGain = 1f;
        private float _scale = 1f, _scaleTarget = 1f, _scaleRate;

        public AudioCue Cue { get; private set; } = AudioCue.None;
        public bool IsFading => _t < 1f;
        /// <summary>Sources currently playing (1 normally, 2 only during a crossfade).</summary>
        public int PlayingCount => (Playing(0) ? 1 : 0) + (Playing(1) ? 1 : 0);
        public AudioSource CurrentSource => _sources[_current];
        public float Scale => _scale;

        public CrossfadeChannel(GameObject host, string name, AudioMixerGroup output)
        {
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject(name + (i == 0 ? "_A" : "_B"));
                go.transform.SetParent(host.transform, false);
                AudioSource s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = true;
                s.spatialBlend = 0f;
                s.outputAudioMixerGroup = output;
                s.volume = 0f;
                _sources[i] = s;
            }
        }

        /// <summary>
        /// Crossfades to <paramref name="cue"/>/<paramref name="clip"/> over <paramref name="seconds"/>. A null clip
        /// fades to silence. Returns false when that cue is already the current one (nothing restarts).
        /// </summary>
        public bool Play(AudioCue cue, AudioClip clip, float baseVolume, float seconds)
        {
            if (clip == null) cue = AudioCue.None;
            if (cue == Cue) return false;
            Cue = cue;
            int outgoing = _current;
            int incoming = 1 - _current;
            // A fade still running: the quieter, older track stops now; the newest becomes the outgoing one.
            if (Playing(incoming)) Stop(incoming);
            _outStart = _level[outgoing];
            _current = incoming;
            _duration = Mathf.Max(0.01f, seconds);
            _t = 0f;
            if (clip != null)
            {
                AudioSource s = _sources[incoming];
                s.clip = clip;
                _base[incoming] = Mathf.Clamp01(baseVolume);
                _level[incoming] = 0f;
                s.volume = 0f;
                s.time = 0f;
                s.Play();
            }
            if (!Playing(outgoing)) { _outStart = 0f; }
            Apply();
            return true;
        }

        /// <summary>Volume of the bus when the mixer cannot be used (1 in mixer mode).</summary>
        public void SetBusGain(float gain)
        {
            _busGain = Mathf.Clamp01(gain);
            Apply();
        }

        /// <summary>Ramps the overall scale (unlock fade-in) to <paramref name="target"/> in <paramref name="seconds"/>.</summary>
        public void RampScale(float target, float seconds)
        {
            _scaleTarget = Mathf.Clamp01(target);
            if (seconds <= 0f) { _scale = _scaleTarget; _scaleRate = 0f; Apply(); return; }
            _scaleRate = Mathf.Abs(_scaleTarget - _scale) / seconds;
        }

        /// <summary>Advances fades. Returns true while something still changes (the owner keeps updating).</summary>
        public bool Tick(float deltaSeconds)
        {
            bool busy = false;
            if (!Mathf.Approximately(_scale, _scaleTarget))
            {
                _scale = Mathf.MoveTowards(_scale, _scaleTarget, _scaleRate * deltaSeconds);
                busy = true;
            }
            if (_t < 1f)
            {
                _t = Mathf.Min(1f, _t + deltaSeconds / _duration);
                if (_t >= 1f) Stop(1 - _current);
                busy |= _t < 1f;
            }
            Apply();
            return busy || !Mathf.Approximately(_scale, _scaleTarget);
        }

        /// <summary>Stops both sources at once (scene unload, tests).</summary>
        public void StopAll()
        {
            Stop(0);
            Stop(1);
            Cue = AudioCue.None;
            _t = 1f;
        }

        private void Apply()
        {
            CrossfadeMath.Gains(_t, out float gOut, out float gIn);
            int cur = _current, old = 1 - _current;
            _level[cur] = Cue == AudioCue.None ? 0f : gIn;
            _level[old] = _t < 1f ? _outStart * gOut : 0f;
            float k = _busGain * _scale;
            for (int i = 0; i < 2; i++)
                if (_sources[i] != null) _sources[i].volume = _base[i] * _level[i] * k;
        }

        private bool Playing(int i) => _sources[i] != null && _sources[i].isPlaying;

        private void Stop(int i)
        {
            if (_sources[i] == null) return;
            _sources[i].Stop();
            _sources[i].clip = null;
            _level[i] = 0f;
        }
    }
}
