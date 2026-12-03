using System;
using System.Globalization;
using UnityEngine;

namespace Lifetopia.SaveSystem
{
    /// <summary>Why a payload could not be turned into <see cref="SaveData"/>.</summary>
    public enum SaveDecodeResult
    {
        Ok = 0,
        Empty,
        /// <summary>Not valid JSON / not a Lifetopia save (e.g. truncated write).</summary>
        Malformed,
        /// <summary>Body does not match its checksum (damaged or edited by hand).</summary>
        ChecksumMismatch,
        /// <summary>Written by a newer or unknown version of the game.</summary>
        UnsupportedVersion,
        /// <summary>A required section (profile, clock, farm, house, quest) is missing.</summary>
        Incomplete,
    }

    /// <summary>
    /// Text format of a save: a small envelope { format, checksum, body } around the JsonUtility JSON of
    /// <see cref="SaveData"/>. The FNV-1a checksum detects truncated or damaged writes; it is NOT security
    /// (a local save can always be edited by its player).
    /// </summary>
    public static class SaveCodec
    {
        public const string FormatId = "lifetopia-save-1";

        [Serializable]
        private sealed class Envelope
        {
            public string format;
            public string checksum;
            public string body;
        }

        public static string Encode(SaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            string body = JsonUtility.ToJson(data);
            return JsonUtility.ToJson(new Envelope { format = FormatId, checksum = Checksum(body), body = body });
        }

        public static SaveDecodeResult Decode(string payload, out SaveData data)
        {
            data = null;
            if (string.IsNullOrWhiteSpace(payload)) return SaveDecodeResult.Empty;
            Envelope envelope;
            try { envelope = JsonUtility.FromJson<Envelope>(payload); }
            catch (Exception) { return SaveDecodeResult.Malformed; }
            if (envelope == null || envelope.format != FormatId || string.IsNullOrEmpty(envelope.body))
                return SaveDecodeResult.Malformed;
            if (!string.Equals(envelope.checksum, Checksum(envelope.body), StringComparison.Ordinal))
                return SaveDecodeResult.ChecksumMismatch;

            SaveData parsed;
            try { parsed = JsonUtility.FromJson<SaveData>(envelope.body); }
            catch (Exception) { return SaveDecodeResult.Malformed; }
            if (parsed == null) return SaveDecodeResult.Malformed;
            if (parsed.version != SaveData.CurrentVersion) return SaveDecodeResult.UnsupportedVersion;
            if (parsed.profile == null || parsed.clock == null || parsed.farm == null || parsed.house == null || parsed.quest == null)
                return SaveDecodeResult.Incomplete;
            data = parsed;
            return SaveDecodeResult.Ok;
        }

        /// <summary>32-bit FNV-1a over the UTF-16 code units, as 8 lowercase hex digits.</summary>
        public static string Checksum(string text)
        {
            uint hash = 2166136261;
            if (text != null)
            {
                foreach (char c in text)
                {
                    hash ^= c;
                    hash *= 16777619;
                }
            }
            return hash.ToString("x8", CultureInfo.InvariantCulture);
        }
    }
}
