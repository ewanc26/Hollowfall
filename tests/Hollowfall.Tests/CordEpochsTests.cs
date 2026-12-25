using Hollowfall.Core.Dungeon;
using Hollowfall.Core.World;

namespace Hollowfall.Tests;

public class CordEpochsTests
{
    [Fact]
    public void CuttingACordCountsPerRegionAndSeed()
    {
        var cords = new CordEpochs();
        Assert.Equal(0, cords.Get(7, 1, -2));
        Assert.Equal(1, cords.Cut(7, 1, -2));
        Assert.Equal(2, cords.Cut(7, 1, -2));
        Assert.Equal(2, cords.Get(7, 1, -2));
        Assert.Equal(0, cords.Get(7, 0, 0));
        Assert.Equal(0, cords.Get(8, 1, -2));
    }

    [Fact]
    public void TheStoreSurvivesARoundTripThroughJson()
    {
        var cords = new CordEpochs();
        cords.Cut(-42, 3, 4);
        cords.Cut(-42, 3, 4);
        cords.Cut(9, -1, 0);
        var back = CordEpochs.FromJson(cords.ToJson());
        Assert.Equal(2, back.Get(-42, 3, 4));
        Assert.Equal(1, back.Get(9, -1, 0));
    }

    [Fact]
    public void ADamagedFileKeepsOnlyItsGoodEntries()
    {
        var back = CordEpochs.FromJson("{\"5\":{\"1,2\":3,\"oops\":4,\"0,0\":-1,\"2,2\":\"x\"},\"bad\":{\"0,0\":1},\"6\":[1]}");
        Assert.Equal(3, back.Get(5, 1, 2));
        Assert.Equal(0, back.Get(5, 0, 0));
        Assert.Equal(0, back.Get(5, 2, 2));
        Assert.Equal(0, back.Get(6, 0, 0));
    }

    [Fact]
    public void GarbageLoadsAsEmpty()
    {
        Assert.Equal(0, CordEpochs.FromJson("not json").Get(1, 0, 0));
        Assert.Equal(0, CordEpochs.FromJson(null).Get(1, 0, 0));
        Assert.Equal(0, CordEpochs.FromJson("").Get(1, 0, 0));
    }

    [Fact]
    public void TheLimitsAreRespected()
    {
        var cords = new CordEpochs();
        for (long seed = 0; seed < CordEpochs.MaxSeeds + 5; seed++) cords.Cut(seed, 0, 0);
        int stored = 0;
        for (long seed = 0; seed < CordEpochs.MaxSeeds + 5; seed++) if (cords.Get(seed, 0, 0) > 0) stored++;
        Assert.Equal(CordEpochs.MaxSeeds, stored);

        var one = new CordEpochs();
        for (int r = 0; r < CordEpochs.MaxRegionsPerSeed + 5; r++) one.Cut(1, r, 0);
        int regions = 0;
        for (int r = 0; r < CordEpochs.MaxRegionsPerSeed + 5; r++) if (one.Get(1, r, 0) > 0) regions++;
        Assert.Equal(CordEpochs.MaxRegionsPerSeed, regions);
    }

    [Fact]
    public void AStoreFilledToItsLimitsLoadsBack()
    {
        // The longest keys and counts the file can hold, so the size limit must cover the entry limits.
        var regions = string.Join(",", Enumerable.Range(0, CordEpochs.MaxRegionsPerSeed)
            .Select(r => $"\"{int.MinValue + r},{int.MinValue}\":{int.MaxValue}"));
        var json = "{" + string.Join(",", Enumerable.Range(0, CordEpochs.MaxSeeds)
            .Select(s => $"\"{long.MinValue + s}\":{{{regions}}}")) + "}";

        string path = Path.GetTempFileName();
        try
        {
            Assert.True(CordEpochs.FromJson(json).TrySave(path));
            var back = CordEpochs.Load(path);
            Assert.Equal(int.MaxValue, back.Get(long.MinValue, int.MinValue, int.MinValue));
            Assert.Equal(int.MaxValue, back.Get(long.MinValue + CordEpochs.MaxSeeds - 1, int.MinValue + CordEpochs.MaxRegionsPerSeed - 1, int.MinValue));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("{\"5\":{\"0,0\":1,\"0,0\":2}}")]
    [InlineData("{\"5\":{\"0,0\":1},\"5\":{\"0,0\":2}}")]
    [InlineData("{\"\\udc00\":{}}")]
    [InlineData("{\"5\":{\"\\udc00\":1}}")]
    public void RepeatedOrUnreadableKeysLoadAsEmptyWithoutThrowing(string json) =>
        Assert.Equal(0, CordEpochs.FromJson(json).Get(5, 0, 0));

    [Fact]
    public void SavesAndLoadsFromAFile()
    {
        string dir = Path.Combine(Path.GetTempPath(), "hollowfall-cords-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string path = Path.Combine(dir, "cords.json");
            Assert.Equal(0, CordEpochs.Load(path).Get(1, 0, 0));
            var cords = new CordEpochs();
            cords.Cut(1, 0, 0);
            Assert.True(cords.TrySave(path));
            Assert.Equal(1, CordEpochs.Load(path).Get(1, 0, 0));
            Assert.False(File.Exists(path + ".tmp"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void AReshuffledRegionKeepsItsPlaceButChangesItsRooms()
    {
        for (long seed = 1; seed < 60; seed++)
        {
            var world = new VoxelWorld(seed);
            for (int rx = -2; rx <= 2; rx++)
                for (int rz = -2; rz <= 2; rz++)
                {
                    if (world.Generator.Dungeons!.GetSite(rx, rz) is not { } site) continue;
                    var cords = new CordEpochs();
                    cords.Cut(seed, rx, rz);
                    var reshuffled = new DungeonMap(world.Generator, cords).GetSite(rx, rz)!;

                    Assert.Equal(site.OriginX, reshuffled.OriginX);
                    Assert.Equal(site.OriginZ, reshuffled.OriginZ);
                    Assert.Equal(site.SurfaceY, reshuffled.SurfaceY);
                    Assert.Equal(site.FloorCount, reshuffled.FloorCount);

                    int differences = 0;
                    for (int wx = site.OriginX; wx < site.OriginX + 80; wx++)
                        for (int wz = site.OriginZ; wz < site.OriginZ + 80; wz++)
                            if (site.BlockAt(wx, DungeonSite.FloorY(0) + 1, wz) != reshuffled.BlockAt(wx, DungeonSite.FloorY(0) + 1, wz)) differences++;
                    Assert.True(differences > 0, "a cut cord changes the rooms");
                    return;
                }
        }
        throw new InvalidOperationException("no dungeon site to reshuffle");
    }

    [Fact]
    public void TheSameCordsAlwaysGiveTheSameRooms()
    {
        var world = new VoxelWorld(7);
        var cords = new CordEpochs();
        cords.Cut(7, 0, 0);
        cords.Cut(7, 0, 0);
        for (int rx = -2; rx <= 2; rx++)
            for (int rz = -2; rz <= 2; rz++)
            {
                var a = new DungeonMap(world.Generator, cords).GetSite(rx, rz);
                var b = new DungeonMap(world.Generator, cords).GetSite(rx, rz);
                if (a is null) { Assert.Null(b); continue; }
                Assert.Equal(a.FloorCount, b!.FloorCount);
                Assert.Equal(a.OriginX, b.OriginX);
            }
    }
}
