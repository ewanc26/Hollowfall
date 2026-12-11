using Hollowfall.Core.Donation;
using Xunit;

namespace Hollowfall.Tests;

public class DonationNoticeTests
{
    private const long Day = 24L * 60 * 60 * 1000;
    private const long T0 = 1_000_000_000_000;

    [Fact]
    public void NothingShowsBeforeTheFirstLaunchIsRecorded()
    {
        Assert.False(DonationNotice.ShouldShow(DonationNotice.Empty, T0 + 100 * Day));
    }

    [Fact]
    public void NothingShowsInTheFirstTwoWeeksThenOnce()
    {
        var s = DonationNotice.RecordLaunch(DonationNotice.Empty, T0);
        Assert.False(DonationNotice.ShouldShow(s, T0 + 13 * Day));
        Assert.True(DonationNotice.ShouldShow(s, T0 + 14 * Day));
        s = DonationNotice.MarkShown(s, T0 + 14 * Day);
        Assert.False(DonationNotice.ShouldShow(s, T0 + 100 * Day));
        Assert.True(DonationNotice.ShouldShow(s, T0 + 14 * Day + 180 * Day));
    }

    [Fact]
    public void FirstLaunchIsOnlyRecordedOnce()
    {
        var s = DonationNotice.RecordLaunch(DonationNotice.Empty, T0);
        Assert.Equal(T0, DonationNotice.RecordLaunch(s, T0 + Day).FirstSeenMs);
    }

    [Fact]
    public void OptOutIsPermanent()
    {
        var s = DonationNotice.OptOut(DonationNotice.RecordLaunch(DonationNotice.Empty, T0));
        Assert.False(DonationNotice.ShouldShow(s, T0 + 1000 * Day));
    }

    [Fact]
    public void RoundTripsThroughJson()
    {
        var s = new DonationState(T0, T0 + 20 * Day, true);
        Assert.Equal(s, DonationNotice.FromJson(DonationNotice.ToJson(s)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[1,2,3]")]
    [InlineData("{\"firstSeenMs\":\"soon\",\"optOut\":\"yes\"}")]
    [InlineData("{\"firstSeenMs\":-5,\"lastShownMs\":1e30}")]
    public void DamagedFilesGiveTheEmptyStateWithoutThrowing(string? json)
    {
        var s = DonationNotice.FromJson(json);
        Assert.Null(s.FirstSeenMs);
        Assert.Null(s.LastShownMs);
        Assert.False(s.OptOut);
    }

    [Fact]
    public void MissingFileLoadsEmpty()
    {
        Assert.Equal(DonationNotice.Empty, DonationNotice.Load(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "donation.json")));
    }

    [Fact]
    public void SaveThenLoadReturnsTheSameState()
    {
        string dir = Path.Combine(Path.GetTempPath(), "hollowfall-donation-" + Guid.NewGuid());
        try
        {
            string path = Path.Combine(dir, "donation.json");
            var s = new DonationState(T0, null, false);
            Assert.True(DonationNotice.TrySave(s, path));
            Assert.Equal(s, DonationNotice.Load(path));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
