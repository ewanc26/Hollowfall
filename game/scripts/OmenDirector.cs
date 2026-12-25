using Hollowfall.Core.Audio;
using Hollowfall.Core.Story;

namespace Hollowfall.Game;

/// <summary>
/// The folklore rules of <see cref="Folklore"/> in the running game: the washing at the ford when health falls low, and the frost on
/// the lowest floor's stone. It only reads what the host passes in, so it never changes the simulation.
/// </summary>
public sealed class OmenDirector(int floorCount, Action<SoundId> play)
{
    private readonly WasherOmen _washer = new();

    /// <summary>How often the washing has sounded (for tests).</summary>
    public int Washings { get; private set; }

    /// <summary>Call every physics step with the floor the player is on and the seconds spent there.</summary>
    public void Update(int floor, double secondsOnFloor, double health, double maxHealth, bool alive)
    {
        if (_washer.Update(health, maxHealth, alive))
        {
            Washings++;
            play(SoundId.Washing);
        }
        ChunkMeshBuilder.Frost = Folklore.FrostLevel(floor, floorCount, (int)(secondsOnFloor * Core.Replay.RunReplay.TicksPerSecond));
    }
}
