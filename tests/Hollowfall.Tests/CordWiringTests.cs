using Hollowfall.Core.Combat;
using Hollowfall.Core.Dungeon;
using Hollowfall.Core.Replay;
using Hollowfall.Core.World;

namespace Hollowfall.Tests;

public class CordWiringTests
{
    private static (long Seed, DungeonSite Site) First => NotePlacerTests.AllSites.First();

    private static RunReplay Run(int cords, int points = 9) =>
        new("cords", 1, 2, 0, 0, new FloorRecord(OverallGrade.B, points, 1),
            [new ReplayFrame(0, 0, 0, 0, 1659, 0, 0, 0, 32767, 0, 0)])
        { Cords = cords };

    [Fact]
    public void AWorldBuiltAfterACutHasNewRoomsAndSaysHowManyCordsWereCut()
    {
        var (seed, site) = First;
        var cords = new CordEpochs();
        Assert.True(cords.TryDrop(seed, site));
        var after = new VoxelWorld(seed, cords).Generator.Dungeons!.GetSite(site.RegionX, site.RegionZ)!;
        Assert.Equal((0, 1), (site.CordsCut, after.CordsCut));
        Assert.NotEqual(site.Spawns, after.Spawns);
    }

    [Fact]
    public void OnlyOneCordCanBeCutForTheDungeonYouStandIn()
    {
        var (seed, site) = First;
        var cords = new CordEpochs();
        Assert.True(cords.TryDrop(seed, site));
        Assert.False(cords.TryDrop(seed, site));
        Assert.Equal(1, cords.Get(seed, site.RegionX, site.RegionZ));
    }

    [Fact]
    public void AWorldKeepsTheCountItWasBuiltWith()
    {
        var (seed, site) = First;
        var cords = new CordEpochs();
        var world = new VoxelWorld(seed, cords);
        cords.Cut(seed, site.RegionX, site.RegionZ);
        Assert.Equal(0, world.Generator.Dungeons!.GetSite(site.RegionX, site.RegionZ)!.CordsCut);
    }

    [Fact]
    public void AReplayCarriesItsCordCount()
    {
        Assert.True(ReplayCodec.TryDecode(ReplayCodec.Encode(Run(cords: 3)), out var back));
        Assert.Equal(3, back!.Cords);
    }

    [Fact]
    public void AFormatSixRunLoadsAsUncut()
    {
        // A format 6 file is a format 7 one without the cord count, which follows the pact picks (none here).
        var bytes = ReplayCodec.Encode(Run(cords: 0)).ToList();
        bytes.RemoveRange(bytes.Count - 4, 4);
        bytes[4] = RunReplay.FormatVersionWithPacts;
        bytes.RemoveAt(bytes.IndexOf((byte)'c') - 2);
        uint hash = 2166136261;
        foreach (byte b in bytes) hash = (hash ^ b) * 16777619;
        bytes.AddRange(BitConverter.GetBytes(hash));

        Assert.True(ReplayCodec.TryDecode([.. bytes], out var back));
        Assert.Equal((0, "cords"), (back!.Cords, back.Seed));
    }

    [Fact]
    public void ARunOnOtherRoomsIsNotForThisDungeon()
    {
        var (_, site) = First;
        var here = new RunReplay("cords", site.RegionX, site.RegionZ, 0, 0, default, []);
        var elsewhere = new RunReplay("cords", site.RegionX, site.RegionZ, 0, 0, default, []) { Cords = 1 };
        Assert.True(here.IsFor(site));
        Assert.False(elsewhere.IsFor(site));
    }

    [Fact]
    public void TheBestRunOfTheOldRoomsGivesWayToTheFirstRunOfTheNew()
    {
        string folder = Path.Combine(Path.GetTempPath(), "hollowfall-cordrun-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new ReplayStore(folder);
            Assert.True(store.TrySaveIfBest(Run(cords: 0, points: 90)));
            Assert.False(store.TrySaveIfBest(Run(cords: 0, points: 10)));
            Assert.True(store.TrySaveIfBest(Run(cords: 1, points: 10)));
            Assert.Equal(1, store.Load("cords", 0)!.Cords);
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void SavingMakesTheFolderItNeeds()
    {
        string root = Path.Combine(Path.GetTempPath(), "hollowfall-cordsave-" + Guid.NewGuid().ToString("N"));
        try
        {
            var cords = new CordEpochs();
            cords.Cut(1, 0, 0);
            Assert.True(cords.TrySave(Path.Combine(root, "deeper", "cords.json")));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }
}
