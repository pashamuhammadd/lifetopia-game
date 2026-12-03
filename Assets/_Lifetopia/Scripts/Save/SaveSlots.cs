using System;

namespace Lifetopia.SaveSystem
{
    /// <summary>What <see cref="SaveSlots.Load"/> found.</summary>
    public enum SaveLoadOutcome
    {
        /// <summary>No save yet: start a new game.</summary>
        NoSave = 0,
        LoadedMain,
        /// <summary>The main save was damaged or invalid; the previous good save was used.</summary>
        LoadedBackup,
        /// <summary>Saves exist but none is usable: start a new game (the damaged text is kept in <see cref="SaveSlots.CorruptSlot"/>).</summary>
        Unreadable,
    }

    /// <summary>
    /// Main + backup slot logic on an <see cref="ISaveStore"/> (pure C#, testable):
    /// - Write: the previous good payload goes to the backup slot first, then the new payload to the main slot,
    ///   so a failed or interrupted write still leaves one good save.
    /// - Load: main, else backup; each candidate must decode AND pass the caller's full validation
    ///   (unknown items, impossible numbers, overlapping furniture...) before it is accepted.
    /// - Delete: removes main and backup (New Game).
    /// </summary>
    public sealed class SaveSlots
    {
        public const string MainSlot = "main";
        public const string BackupSlot = "backup";
        public const string CorruptSlot = "corrupt";

        /// <summary>Full validation of decoded data against the game's definitions; false + reason rejects it.</summary>
        public delegate bool Validator(SaveData data, out string error);

        private readonly ISaveStore _store;
        private string _lastGood;

        public SaveSlots(ISaveStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>Reason the last rejected candidate was refused (diagnostics, English).</summary>
        public string LastError { get; private set; }

        public int WriteCount { get; private set; }

        public SaveLoadOutcome Load(Validator validate, out SaveData data)
        {
            data = null;
            LastError = null;
            bool hasMain = _store.TryRead(MainSlot, out string main);
            bool hasBackup = _store.TryRead(BackupSlot, out string backup);
            if (!hasMain && !hasBackup) return SaveLoadOutcome.NoSave;

            if (hasMain && TryAccept(main, validate, out data))
            {
                _lastGood = main;
                return SaveLoadOutcome.LoadedMain;
            }
            string mainError = LastError;
            if (hasBackup && TryAccept(backup, validate, out data))
            {
                _lastGood = backup;
                LastError = mainError;
                return SaveLoadOutcome.LoadedBackup;
            }
            if (hasMain) _store.Write(CorruptSlot, main);
            LastError = mainError ?? LastError;
            data = null;
            return SaveLoadOutcome.Unreadable;
        }

        public SaveWriteResult Write(SaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            data.version = SaveData.CurrentVersion;
            data.saveCount = WriteCount + 1;
            string payload = SaveCodec.Encode(data);
            if (_lastGood != null && _lastGood != payload)
            {
                SaveWriteResult backup = _store.Write(BackupSlot, _lastGood);
                if (backup != SaveWriteResult.Ok) return backup;
            }
            SaveWriteResult result = _store.Write(MainSlot, payload);
            if (result == SaveWriteResult.Ok)
            {
                _lastGood = payload;
                WriteCount++;
            }
            return result;
        }

        /// <summary>Deletes the main and backup saves (New Game). The corrupt copy, if any, is removed too.</summary>
        public void DeleteAll()
        {
            _store.Delete(MainSlot);
            _store.Delete(BackupSlot);
            _store.Delete(CorruptSlot);
            _lastGood = null;
        }

        private bool TryAccept(string payload, Validator validate, out SaveData data)
        {
            SaveDecodeResult decoded = SaveCodec.Decode(payload, out data);
            if (decoded != SaveDecodeResult.Ok)
            {
                LastError = "Save " + decoded + ".";
                data = null;
                return false;
            }
            WriteCount = Math.Max(WriteCount, data.saveCount);
            if (validate != null && !validate(data, out string error))
            {
                LastError = error ?? "Save rejected.";
                data = null;
                return false;
            }
            return true;
        }
    }
}
