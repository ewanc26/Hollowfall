using Hollowfall.Core.Combat;
using Hollowfall.Core.Replay;

namespace Hollowfall.Tests;

public class FloorWearTests
{
    private static RunReplay Replay(IEnumerable<ReplayFrame> frames, double floorSeconds = 1000)
    {
        var list = frames.ToList();
        return new("wear", 0, 0, 0, Math.Max(0, list.Count - 1), new FloorRecord(OverallGrade.B, 9, floorSeconds), list);
    }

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
        Assert.Equal(new WornCell(3, 1, -2, RunReplay.TicksPerSecond * 2 - 1), worn[0]);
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
    public void StandingOnAnEarlierFloorLeavesNoWearOnThisOne()
    {
        // A stored replay holds the whole run; only the last three seconds were spent on its floor.
        var frames = Enumerable.Repeat(At(9 * 1024, 9 * 1024), 600).Concat(Enumerable.Repeat(At(1024, 1024), 181));
        var worn = FloorWear.From(Replay(frames, floorSeconds: 3));
        Assert.Equal((1, 1), (Assert.Single(worn).CellX, worn[0].CellZ));
    }

    [Fact]
    public void HangingInTheAirWearsNothing()
    {
        var frames = Enumerable.Repeat(At(1024, 1024) with { Flags = ReplayFrame.AirborneBit }, 300);
        Assert.Empty(FloorWear.From(Replay(frames)));
    }

    [Fact]
    public void NegativeCoordinatesFallInTheCellBelowZero()
    {
        var frames = Enumerable.Repeat(At(-1, -1), RunReplay.TicksPerSecond * 2).ToList();
        var worn = FloorWear.From(Replay(frames));
        Assert.Single(worn);
        Assert.Equal(new WornCell(-1, 1, -1, RunReplay.TicksPerSecond * 2 - 1), worn[0]);
    }
}
