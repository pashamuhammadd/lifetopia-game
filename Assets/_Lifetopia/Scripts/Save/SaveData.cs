using System;
using Lifetopia.Farming;
using Lifetopia.Housing;
using Lifetopia.InventorySystem;
using Lifetopia.Quests;
using Lifetopia.TimeSystem;

namespace Lifetopia.SaveSystem
{
    /// <summary>
    /// One versioned local save of a single-player session (JsonUtility-compatible): the existing
    /// per-system snapshots, combined so they are written and restored together (never half a save).
    /// Holds stable IDs and numbers only, no Unity object references and no real-world timestamps
    /// (nothing progresses while the game is closed).
    /// Local saves are player-controlled data: they must never be promoted into an online economy (M5
    /// cloud save will be server-authoritative and start from the server's own state).
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        /// <summary>Increases with every write; diagnostics only.</summary>
        public int saveCount;
        public PlayerProfileData profile;
        public GameClockData clock;
        public FarmFieldData farm;
        public HouseLayoutData house;
        public QuestStateData quest;
    }
}
