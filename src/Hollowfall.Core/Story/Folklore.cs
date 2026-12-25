namespace Hollowfall.Core.Story;

/// <summary>The washing is an omen heard once: each time health falls low, and again only after it has risen above the mark.</summary>
public sealed class WasherOmen
{
    private bool _heard;

    /// <summary>Call every step. True on the step the washing should sound.</summary>
    public bool Update(double health, double maxHealth, bool alive)
    {
        if (!alive) return false;
        bool low = Folklore.WasherHeard(health, maxHealth);
        bool sounds = low && !_heard;
        _heard = low;
        return sounds;
    }
}

/// <summary>
/// Folklore as mechanics that carry no damage of their own. Each rule is a pure function of the state it reads, so it can be
/// tested without the engine and it can never change the simulation's outcome.
/// </summary>
public static class Folklore
{
    /// <summary>
    /// The bean nighe at the ford: the washing sound is heard when health falls to a quarter of its ceiling or below, as an omen.
    /// It is a sound only. No damage and no other effect follow from it.
    /// </summary>
    public const double WashingFraction = 0.25;

    public static bool WasherHeard(double health, double maxHealth)
    {
        if (!double.IsFinite(health) || !double.IsFinite(maxHealth) || maxHealth <= 0) return false;
        return health <= maxHealth * WashingFraction;
    }

    /// <summary>
    /// The cailleach's cold: on the lowest floor only, frost creeps up over a slow timer of one minute, from nothing to full. It is
    /// shown only as frost on the stone. Other floors are never cold, and the frost never reaches a delver as damage.
    /// </summary>
    public const int FrostTicks = Replay.RunReplay.TicksPerSecond * 60;

    /// <summary>How much frost a floor shows, from 0 (none) to 1 (full), after the given number of ticks on it.</summary>
    public static double FrostLevel(int floor, int floorCount, int ticksOnFloor)
    {
        if (floorCount <= 0 || floor != floorCount - 1) return 0;
        if (ticksOnFloor <= 0) return 0;
        return Math.Min(1.0, ticksOnFloor / (double)FrostTicks);
    }
}
