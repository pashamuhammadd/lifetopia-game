using System;
using UnityEngine;

namespace Lifetopia.Audio
{
    /// <summary>
    /// The player's audio preferences (pure data, no Unity objects): Music, Ambience and Sound Effects volume
    /// (0..1) and Mute All. Stored on its own key (<see cref="AudioPrefs.Key"/>) as small versioned JSON, never
    /// inside the gameplay save, so New Game ("Delete &amp; Restart") keeps it.
    /// - Mute keeps the slider values; unmuting restores them.
    /// - Every value is clamped; corrupted, empty or unknown-version data falls back to the defaults.
    /// Defaults (founder M3.8-C): Music 65 %, Ambience 45 %, Sound Effects 80 %, Mute off.
    /// </summary>
    [Serializable]
    public struct AudioSettingsData : IEquatable<AudioSettingsData>
    {
        public const int CurrentVersion = 1;
        public const float DefaultMusic = 0.65f;
        public const float DefaultAmbience = 0.45f;
        public const float DefaultSfx = 0.80f;

        /// <summary>Decibels used for "silent" (0 % and Mute All).</summary>
        public const float SilentDb = -80f;

        // Field names are the JSON keys: {"version":1,"music":0.65,"ambience":0.45,"sfx":0.8,"muted":false}
        public int version;
        public float music;
        public float ambience;
        public float sfx;
        public bool muted;

        public static AudioSettingsData Default => new AudioSettingsData
        {
            version = CurrentVersion,
            music = DefaultMusic,
            ambience = DefaultAmbience,
            sfx = DefaultSfx,
            muted = false,
        };

        /// <summary>Slider value (0..1) of a bus, ignoring Mute.</summary>
        public float Volume(AudioBus bus) => bus switch
        {
            AudioBus.Music => music,
            AudioBus.Ambience => ambience,
            _ => sfx,
        };

        /// <summary>Copy with one bus changed (clamped). Mute is unchanged.</summary>
        public AudioSettingsData WithVolume(AudioBus bus, float value)
        {
            AudioSettingsData d = this;
            float v = Clamp01(value);
            switch (bus)
            {
                case AudioBus.Music: d.music = v; break;
                case AudioBus.Ambience: d.ambience = v; break;
                default: d.sfx = v; break;
            }
            return d;
        }

        /// <summary>Copy with Mute set. Slider values are kept.</summary>
        public AudioSettingsData WithMuted(bool value)
        {
            AudioSettingsData d = this;
            d.muted = value;
            return d;
        }

        /// <summary>Linear gain a bus actually plays at (0 while muted).</summary>
        public float EffectiveGain(AudioBus bus) => muted ? 0f : Clamp01(Volume(bus));

        /// <summary>Copy with every value inside its range and the current version.</summary>
        public AudioSettingsData Sanitized()
        {
            return new AudioSettingsData
            {
                version = CurrentVersion,
                music = Clamp01(music),
                ambience = Clamp01(ambience),
                sfx = Clamp01(sfx),
                muted = muted,
            };
        }

        public string ToJson() => JsonUtility.ToJson(Sanitized());

        /// <summary>
        /// Reads stored JSON. Returns false (and the defaults) for null/empty/corrupt text, an unknown version or
        /// missing keys; numbers outside 0..1 (or NaN) are clamped, which still counts as a successful read.
        /// </summary>
        public static bool TryParse(string json, out AudioSettingsData data)
        {
            data = Default;
            if (string.IsNullOrWhiteSpace(json)) return false;
            string t = json.Trim();
            if (t[0] != '{' || t[t.Length - 1] != '}') return false;
            // Every key must be present with the right kind of value: JsonUtility silently leaves missing or
            // mistyped fields at 0, which would mute a bus.
            if (!HasNumber(t, "version") || !HasNumber(t, "music") || !HasNumber(t, "ambience") || !HasNumber(t, "sfx") || !HasBool(t, "muted"))
                return false;
            AudioSettingsData parsed;
            try { parsed = JsonUtility.FromJson<AudioSettingsData>(t); }
            catch (Exception) { return false; }
            if (parsed.version != CurrentVersion) return false;
            data = parsed.Sanitized();
            return true;
        }

        /// <summary>Linear 0..1 to decibels for an AudioMixer volume: 20·log10(v), 0 → <see cref="SilentDb"/>.</summary>
        public static float LinearToDecibels(float linear)
        {
            float v = Clamp01(linear);
            if (v <= 0.0001f) return SilentDb;
            return Mathf.Max(SilentDb, 20f * Mathf.Log10(v));
        }

        /// <summary>The first character of the value after <c>"key":</c>, or '\0' when the key is absent.</summary>
        private static char ValueStart(string json, string key)
        {
            int i = json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
            if (i < 0) return '\0';
            i += key.Length + 2;
            while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
            if (i >= json.Length || json[i] != ':') return '\0';
            i++;
            while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
            return i < json.Length ? json[i] : '\0';
        }

        private static bool HasNumber(string json, string key)
        {
            char c = ValueStart(json, key);
            return c == '-' || (c >= '0' && c <= '9');
        }

        private static bool HasBool(string json, string key)
        {
            char c = ValueStart(json, key);
            return c == 't' || c == 'f';
        }

        private static float Clamp01(float v) => float.IsNaN(v) ? 0f : Mathf.Clamp01(v);

        public bool Equals(AudioSettingsData other) =>
            version == other.version && Mathf.Approximately(music, other.music) && Mathf.Approximately(ambience, other.ambience) &&
            Mathf.Approximately(sfx, other.sfx) && muted == other.muted;

        public override bool Equals(object obj) => obj is AudioSettingsData o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(version, music, ambience, sfx, muted);
        public override string ToString() => ToJson();
    }

    /// <summary>Where the audio preferences live (PlayerPrefs; IndexedDB in Web builds).</summary>
    public interface IAudioPrefsStore
    {
        string Read();
        /// <summary>Writes and flushes; false when the browser refused the write.</summary>
        bool Write(string json);
    }

    /// <summary>PlayerPrefs-backed store on <see cref="AudioPrefs.Key"/> (never touched by the gameplay save).</summary>
    public sealed class PlayerPrefsAudioPrefsStore : IAudioPrefsStore
    {
        public string Read() => PlayerPrefs.HasKey(AudioPrefs.Key) ? PlayerPrefs.GetString(AudioPrefs.Key, null) : null;

        public bool Write(string json)
        {
            try
            {
                PlayerPrefs.SetString(AudioPrefs.Key, json);
                PlayerPrefs.Save();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Lifetopia] Audio settings could not be saved: " + e.Message);
                return false;
            }
        }
    }

    public static class AudioPrefs
    {
        /// <summary>Founder decision: separate key, outside the lifetopia-save-1 envelope.</summary>
        public const string Key = "lifetopia.settings.audio";

        /// <summary>Loads (defaults when missing or corrupt). <paramref name="recovered"/> is true when stored text was unusable.</summary>
        public static AudioSettingsData Load(IAudioPrefsStore store, out bool recovered)
        {
            recovered = false;
            string json = store?.Read();
            if (json == null) return AudioSettingsData.Default;
            if (AudioSettingsData.TryParse(json, out AudioSettingsData data)) return data;
            recovered = true;
            return AudioSettingsData.Default;
        }
    }
}
