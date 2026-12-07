using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lifetopia.Audio
{
    /// <summary>
    /// Authored mapping cue → clip plus calibration (base volume, pitch variation, cooldown). Read-only at runtime.
    /// The asset that points at the original Audio Asset Pack clips is LOCAL ONLY (like artwork); the public build has
    /// no set (or an empty one) and every request is silently ignored.
    /// </summary>
    [CreateAssetMenu(menuName = "Lifetopia/Audio Cue Set", fileName = "AudioCueSet")]
    public sealed class AudioCueSet : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public AudioCue cue;
            public AudioClip clip;
            [Tooltip("Base volume (calibration), multiplied by the player's bus volume.")]
            [Range(0f, 1f)] public float volume;
            [Tooltip("Random pitch change ±, e.g. 0.03 = ±3 %. Music and ambience ignore it.")]
            [Range(0f, 0.2f)] public float pitchJitter;
            [Tooltip("Real seconds before the same cue may play again (anti-spam). One-shots only.")]
            [Range(0f, 2f)] public float cooldown;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        [NonSerialized] private int[] _index;

        public IReadOnlyList<Entry> Entries => entries;

        /// <summary>Entry with a clip for <paramref name="cue"/>; false when the cue has no clip (public build).</summary>
        public bool TryGet(AudioCue cue, out Entry entry)
        {
            EnsureIndex();
            int i = (int)cue;
            if (i > 0 && i < _index.Length && _index[i] >= 0)
            {
                entry = entries[_index[i]];
                return entry.clip != null;
            }
            entry = default;
            return false;
        }

        public bool Has(AudioCue cue) => TryGet(cue, out _);

        /// <summary>Lists cues without a clip and duplicate entries (local set check, tests).</summary>
        public void Validate(List<string> problems)
        {
            var seen = new HashSet<AudioCue>();
            foreach (Entry e in entries)
            {
                if (e.cue == AudioCue.None) { problems.Add("AudioCueSet entry without a cue."); continue; }
                if (!seen.Add(e.cue)) problems.Add($"AudioCueSet: duplicate entry for {e.cue}.");
                if (e.clip == null) problems.Add($"AudioCueSet: {e.cue} has no clip.");
            }
            foreach (AudioCue c in AudioCues.All)
                if (c != AudioCue.None && !seen.Contains(c)) problems.Add($"AudioCueSet: {c} missing.");
        }

        private void OnEnable() => _index = null;
        private void OnValidate() => _index = null;

        private void EnsureIndex()
        {
            if (_index != null) return;
            _index = new int[AudioCues.TableSize];
            for (int i = 0; i < _index.Length; i++) _index[i] = -1;
            if (entries == null) return;
            for (int i = 0; i < entries.Length; i++)
            {
                int c = (int)entries[i].cue;
                if (c > 0 && c < _index.Length && _index[c] < 0) _index[c] = i;
            }
        }

        /// <summary>Editor import tool and tests.</summary>
        public void SetEntries(Entry[] newEntries)
        {
            entries = newEntries ?? Array.Empty<Entry>();
            _index = null;
        }
    }
}
