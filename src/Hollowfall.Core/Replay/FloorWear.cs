namespace Hollowfall.Core.Replay;

/// <summary>A floor cell that a recorded run stood on long enough to wear: the cell's corner, at the height stood on, and how many ticks it stood there.</summary>
public readonly record struct WornCell(int CellX, int CellY, int CellZ, int Ticks);

/// <summary>
/// Where a recorded run stood still, so the floor can remember the weight of a visit: faint footprints or a worn lintel where a
/// delver lingered. Purely decorative. It reads a replay and writes nothing back, so the simulation never sees it, and it is a
/// pure function of the replay: the same replay always wears the same cells, sorted by position.
/// </summary>
public static class FloorWear
{
    /// <summary>How long a run must stand in one cell to leave wear, in ticks (one second at <see cref="RunReplay.TicksPerSecond"/>).</summary>
    public const int MinTicks = RunReplay.TicksPerSecond;

    /// <summary>How far a position may drift between steps and still count as standing still, in 1/1024 of a block.</summary>
    public const int StillTolerance = 8;

    public static IReadOnlyList<WornCell> From(RunReplay replay)
    {
        ArgumentNullException.ThrowIfNull(replay);
        var ticks = new Dictionary<(int X, int Y, int Z), int>();

        // The replay holds the whole run; only the steps spent on its floor wear it.
        for (int i = replay.StartTick + 1; i <= Math.Min(replay.EndTick, replay.Frames.Count - 1); i++)
        {
            ReplayFrame frame = replay.Frames[i];
            if ((frame.Flags & ReplayFrame.AirborneBit) != 0 || !StoodStill(replay.Frames[i - 1], frame)) continue;
            // A still step is charged to the cell the player stands in.
            var cell = (Cell(frame.Fx), Cell(frame.Fy), Cell(frame.Fz));
            ticks[cell] = ticks.GetValueOrDefault(cell) + 1;
        }

        return ticks
            .Where(pair => pair.Value >= MinTicks)
            .Select(pair => new WornCell(pair.Key.X, pair.Key.Y, pair.Key.Z, pair.Value))
            .OrderBy(w => w.CellX)
            .ThenBy(w => w.CellZ)
            .ThenBy(w => w.CellY)
            .ToList();
    }

    private static bool StoodStill(ReplayFrame before, ReplayFrame now) =>
        Math.Abs(now.Fx - before.Fx) <= StillTolerance && Math.Abs(now.Fz - before.Fz) <= StillTolerance;

    /// <summary>The block a fixed-point coordinate falls in.</summary>
    private static int Cell(int fixedPoint) => (int)Math.Floor(fixedPoint / (double)ReplayFrame.PositionScale);
}
