using Hollowfall.Core.Story;

namespace Hollowfall.Tests;

public class FolkloreTests
{
    [Fact]
    public void TheWasherIsHeardOnlyWhenHealthIsLowAndTheCeilingIsSane()
    {
        Assert.True(Folklore.WasherHeard(25, 100));
        Assert.True(Folklore.WasherHeard(10, 100));
        Assert.False(Folklore.WasherHeard(26, 100));
        Assert.False(Folklore.WasherHeard(double.NaN, 100));
        Assert.False(Folklore.WasherHeard(10, 0));
    }

    [Fact]
    public void FrostIsOnlyOnTheLowestFloorAndCreepsUpOverAMinute()
    {
        Assert.Equal(0, Folklore.FrostLevel(0, 3, Folklore.FrostTicks));
        Assert.Equal(0, Folklore.FrostLevel(1, 3, Folklore.FrostTicks));
        Assert.Equal(0, Folklore.FrostLevel(2, 3, 0));
        Assert.Equal(0.5, Folklore.FrostLevel(2, 3, Folklore.FrostTicks / 2), 9);
        Assert.Equal(1.0, Folklore.FrostLevel(2, 3, Folklore.FrostTicks * 4), 9);
    }

    [Fact]
    public void FrostNeverExceedsFullAndIsDeterministic()
    {
        for (int t = 0; t < 10_000; t += 137)
        {
            double level = Folklore.FrostLevel(0, 1, t);
            Assert.InRange(level, 0, 1);
            Assert.Equal(level, Folklore.FrostLevel(0, 1, t));
        }
    }

    [Fact]
    public void TheWashingIsHeardOnceEachTimeHealthFallsLow()
    {
        var omen = new WasherOmen();
        Assert.False(omen.Update(100, 100, alive: true));
        Assert.True(omen.Update(25, 100, alive: true));
        Assert.False(omen.Update(10, 100, alive: true));
        Assert.False(omen.Update(60, 100, alive: true));
        Assert.True(omen.Update(20, 100, alive: true));
    }

    [Fact]
    public void TheDeadHearNoWashing()
    {
        var omen = new WasherOmen();
        Assert.False(omen.Update(0, 100, alive: false));
        Assert.True(omen.Update(5, 100, alive: true));
    }
}
