using System;
using UnityEngine;

namespace Lifetopia.SaveSystem
{
    /// <summary>
    /// Local save store on Unity <see cref="PlayerPrefs"/>: on Web builds this is the browser's IndexedDB
    /// for this site (per browser and device; clearing site data deletes it). Each write is flushed with
    /// <see cref="PlayerPrefs.Save"/> so a closed tab keeps the last save. Never throws.
    /// </summary>
    public sealed class PlayerPrefsSaveStore : ISaveStore
    {
        /// <summary>Web PlayerPrefs are limited to about 1 MB in total; a save is a few KB.</summary>
        public const int MaxPayloadChars = 256 * 1024;

        private readonly string _prefix;

        public PlayerPrefsSaveStore(string prefix = "lifetopia.save.")
        {
            _prefix = string.IsNullOrEmpty(prefix) ? "lifetopia.save." : prefix;
        }

        public bool TryRead(string slot, out string payload)
        {
            payload = null;
            try
            {
                string key = _prefix + slot;
                if (!PlayerPrefs.HasKey(key)) return false;
                payload = PlayerPrefs.GetString(key, null);
                return !string.IsNullOrEmpty(payload);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Lifetopia] Save slot '{slot}' could not be read: {e.Message}");
                return false;
            }
        }

        public SaveWriteResult Write(string slot, string payload)
        {
            if (payload != null && payload.Length > MaxPayloadChars) return SaveWriteResult.TooLarge;
            try
            {
                PlayerPrefs.SetString(_prefix + slot, payload ?? "");
                PlayerPrefs.Save();
                return SaveWriteResult.Ok;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Lifetopia] Save slot '{slot}' could not be written: {e.Message}");
                return SaveWriteResult.StorageUnavailable;
            }
        }

        public void Delete(string slot)
        {
            try
            {
                PlayerPrefs.DeleteKey(_prefix + slot);
                PlayerPrefs.Save();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Lifetopia] Save slot '{slot}' could not be deleted: {e.Message}");
            }
        }
    }
}
