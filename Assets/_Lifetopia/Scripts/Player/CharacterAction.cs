namespace Lifetopia.Player
{
    /// <summary>One-shot or looping action poses (M3.8-B). Visual only: they never drive game rules.</summary>
    public enum CharacterAction
    {
        None = 0,
        Hoe,
        Plant,
        Water,
        Harvest,
        Cast,
        FishWait,
        Reel,
        Catch,
        Fail,
    }
}
