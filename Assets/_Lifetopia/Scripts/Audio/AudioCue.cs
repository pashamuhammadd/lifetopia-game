namespace Lifetopia.Audio
{
    /// <summary>
    /// Every sound the game can ask for (M3.8-C, Audio Asset Pack 01). Values are explicit so serialized
    /// <see cref="AudioCueSet"/> entries stay valid when cues are added later. Code never names a file; the
    /// LOCAL cue set maps a cue to its clip, so the public repository builds with no audio at all.
    /// </summary>
    public enum AudioCue
    {
        None = 0,

        // Music (BGM bus). All four are arrangements of the main theme "Sunset Lullaby".
        BgmVillageDay = 1,   // "Sunlit Village"
        BgmBeachDay = 2,     // "Ocean Lullaby"
        BgmHome = 3,         // "A Quiet Home"
        BgmNight = 4,        // "Sunset Lullaby" (main theme)

        // Ambience bus.
        AmbVillageDay = 10,
        AmbBeachWaves = 11,
        AmbNightInsects = 12,
        AmbHomeInterior = 13,

        // Gameplay SFX.
        FarmTill = 20, FarmPlant = 21, FarmWater = 22, FarmHarvest = 23,
        FishCast = 30, FishSplash = 31, FishBite = 32, FishReelLoop = 33, FishCatch = 34, FishFail = 35, FishCancel = 36,
        MarketBuy = 40, MarketSell = 41, Coin = 42,
        DoorOpen = 50, DoorClose = 51, HousePlace = 52, HouseRotate = 53, HouseStore = 54,
        NpcTalk = 60,
        QuestStep = 70, QuestComplete = 71, Reward = 72,
        DayStart = 80,
        StepGrass = 90, StepSand = 91, StepWood = 92,

        // UI (SFX bus).
        UiClick = 100, UiSelect = 101, UiOpen = 102, UiClose = 103, UiPickup = 104, UiDrop = 105,
        UiError = 106, UiToggle = 107, UiDialogNext = 108,
    }

    /// <summary>Mixer bus a cue plays on (UI shares the SFX bus).</summary>
    public enum AudioBus
    {
        Music = 0,
        Ambience = 1,
        Sfx = 2,
    }

    public static class AudioCues
    {
        /// <summary>Highest enum value + 1 (size of lookup tables indexed by cue).</summary>
        public const int TableSize = 109;

        /// <summary>Every enum value (including None), in enum order.</summary>
        public static readonly AudioCue[] All = (AudioCue[])System.Enum.GetValues(typeof(AudioCue));

        public static AudioBus BusOf(AudioCue cue)
        {
            int v = (int)cue;
            if (v >= 1 && v <= 9) return AudioBus.Music;
            if (v >= 10 && v <= 19) return AudioBus.Ambience;
            return AudioBus.Sfx;
        }

        public static bool IsMusic(AudioCue cue) => cue != AudioCue.None && BusOf(cue) == AudioBus.Music;
        public static bool IsAmbience(AudioCue cue) => BusOf(cue) == AudioBus.Ambience;
    }
}
