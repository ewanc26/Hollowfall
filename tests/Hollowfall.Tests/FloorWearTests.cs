using Hollowfall.Core.Combat;
using Hollowfall.Core.Replay;

namespace Hollowfall.Tests;

public class FloorWearTests
{
    private static RunReplay Replay(IEnumerable<ReplayFrame> frames) =>
        new("wear", 0, 0, 0, 3599, new FloorRecord(OverallGrade.B, 9, 10), frames.ToList());

    private static ReplayFrame At(int x, int z) => new(x, 1024, z, 0, 1659, 0, 0, 0, 32767, 0, 0);

    [Fact]
    public void NoFramesWearNothing()
    {
        Assert.Empty(FloorWear.From(Replay([])));
    }

    [Fact]
    public void StandingStillLongEnoughWearsTheCell()
    {
        // Two seconds on one spot in cell (3, -2), at 1/1024 block per unit.
        var frames = Enumerable.Repeat(At(3 * 1024 + 500, -2 * 1024 + 500), RunReplay.TicksPerSecond * 2).ToList();
        var worn = FloorWear.From(Replay(frames));
        Assert.Single(worn);
        Assert.Equal(new WornCell(3, -2, RunReplay.TicksPerSecond * 2 - 1), worn[0]);
    }

    [Fact]
    public void AShortPauseWearsNothing()
    {
        var frames = Enumerable.Repeat(At(1024, 1024), RunReplay.TicksPerSecond / 2).ToList();
        Assert.Empty(FloorWear.From(Replay(frames)));
    }

    [Fact]
    public void WalkingWearsNothing()
    {
        var frames = Enumerable.Range(0, 300).Select(t => At(t * 64, 0)).ToList();
        Assert.Empty(FloorWear.From(Replay(frames)));
    }

    [Fact]
    public void TheSameReplayWearsTheSameCellsInTheSameOrder()
    {
        var frames = new List<ReplayFrame>();
        frames.AddRange(Enumerable.Repeat(At(5 * 1024, 0), 90));
        frames.AddRange(Enumerable.Repeat(At(-4 * 1024, 7 * 1024), 90));
        frames.AddRange(Enumerable.Repeat(At(0, -3 * 1024), 90));
        var first = FloorWear.From(Replay(frames));
        Assert.Equal(first, FloorWear.From(Replay(frames)));
        Assert.Equal(first.OrderBy(w => w.CellX).ThenBy(w => w.CellZ).ToList(), first);
        Assert.Equal(3, first.Count);
    }

    [Fact]
    public void NegativeCoordinatesFallInTheCellBelowZero()
    {
        var frames = Enumerable.Repeat(At(-1, -1), RunReplay.TicksPerSecond * 2).ToList();
        var worn = FloorWear.From(Replay(frames));
        Assert.Single(worn);
        Assert.Equal(new WornCell(-1, -1, RunReplay.TicksPerSecond * 2 - 1), worn[0]);
    }
}
