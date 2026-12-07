using UnityEngine;
using UnityEngine.Audio;

namespace Lifetopia.Audio
{
    /// <summary>
    /// One-shot sound effects from a fixed pool of AudioSources created once in Awake (no Instantiate per sound,
    /// no allocation per play). A free source is used first; when all are busy the one that started earliest is
    /// reused. A separate dedicated source plays the single gameplay loop (fishing reel) so it can always be stopped.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SfxPool : MonoBehaviour
    {
        [SerializeField] private AudioMixerGroup output;
        [SerializeField, Range(2, 16)] private int poolSize = 8;

        private AudioSource[] _sources;
        private float[] _startedAt;
        private int _next;
        private AudioSource _loop;
        private float _loopBase;
        private float _busGain = 1f;

        public int PoolSize => poolSize;
        /// <summary>AudioSources owned by the pool (one-shots + the loop source). Constant after Awake.</summary>
        public int SourceCount => _sources == null ? 0 : _sources.Length + 1;
        public int PlayCount { get; private set; }
        public bool IsLoopPlaying => _loop != null && _loop.isPlaying;
        public AudioClip LoopClip => _loop != null ? _loop.clip : null;
        public AudioClip LastClip { get; private set; }

        private void Awake() => EnsurePool();

        private void EnsurePool()
        {
            if (_sources != null) return;
            _sources = new AudioSource[poolSize];
            _startedAt = new float[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                _sources[i] = NewSource("Sfx_" + i, false);
                _startedAt[i] = float.NegativeInfinity;
            }
            _loop = NewSource("SfxLoop", true);
        }

        private AudioSource NewSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.outputAudioMixerGroup = output;
            return s;
        }

        /// <summary>Plays <paramref name="clip"/> once. Pitch must stay positive (Web).</summary>
        public void Play(AudioClip clip, float volume, float pitch)
        {
            if (clip == null) return;
            EnsurePool();
            int pick = -1;
            for (int k = 0; k < _sources.Length; k++)
            {
                int i = (_next + k) % _sources.Length;
                if (!_sources[i].isPlaying) { pick = i; break; }
            }
            if (pick < 0)
            {
                pick = 0;
                for (int i = 1; i < _sources.Length; i++) if (_startedAt[i] < _startedAt[pick]) pick = i;
            }
            _next = (pick + 1) % _sources.Length;
            AudioSource s = _sources[pick];
            s.Stop();
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * _busGain;
            s.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            s.Play();
            _startedAt[pick] = Time.unscaledTime;
            LastClip = clip;
            PlayCount++;
        }

        /// <summary>Starts the dedicated loop (no-op when the same clip already loops).</summary>
        public void StartLoop(AudioClip clip, float volume)
        {
            if (clip == null) return;
            EnsurePool();
            _loopBase = Mathf.Clamp01(volume);
            _loop.volume = _loopBase * _busGain;
            if (_loop.isPlaying && _loop.clip == clip) return;
            _loop.clip = clip;
            _loop.Play();
        }

        public void StopLoop()
        {
            if (_loop == null) return;
            _loop.Stop();
            _loop.clip = null;
        }

        /// <summary>Stops every effect at once (scene unload, New Game, focus loss).</summary>
        public void StopAll()
        {
            if (_sources != null)
                for (int i = 0; i < _sources.Length; i++)
                {
                    if (_sources[i] == null) continue;
                    _sources[i].Stop();
                    _sources[i].clip = null;
                    _startedAt[i] = float.NegativeInfinity;
                }
            StopLoop();
        }

        /// <summary>Bus volume when the mixer is unavailable (1 in mixer mode). Applies to the running loop.</summary>
        public void SetBusGain(float gain)
        {
            _busGain = Mathf.Clamp01(gain);
            if (_loop != null) _loop.volume = _loopBase * _busGain;
        }

        /// <summary>One-shot sources currently playing (tests).</summary>
        public int PlayingCount()
        {
            int n = 0;
            if (_sources != null) foreach (AudioSource s in _sources) if (s != null && s.isPlaying) n++;
            return n;
        }

        private void OnDestroy() => StopAll();
    }
}
