namespace Lifetopia.SaveSystem
{
    /// <summary>Outcome of writing one save slot.</summary>
    public enum SaveWriteResult
    {
        Ok = 0,
        /// <summary>The browser/device refused to store data (blocked storage, private mode, quota).</summary>
        StorageUnavailable,
        /// <summary>The payload is larger than the store allows.</summary>
        TooLarge,
    }

    /// <summary>
    /// Where encoded saves live. The game only ever exchanges opaque text payloads per named slot, so a
    /// different backend can replace the browser store without touching gameplay code. Implementations
    /// must not throw: failures are reported as results.
    /// Current: <see cref="PlayerPrefsSaveStore"/> (browser IndexedDB on Web). Planned for M5: an
    /// authenticated cloud store tied to the shared Lifetopia Account, where the server owns economy data.
    /// </summary>
    public interface ISaveStore
    {
        bool TryRead(string slot, out string payload);
        SaveWriteResult Write(string slot, string payload);
        void Delete(string slot);
    }
}
