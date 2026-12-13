using Hollowfall.Core.Agents;
using Hollowfall.Core.Combat;
using Hollowfall.Core.Dungeon;
using Hollowfall.Core.Physics;
using Hollowfall.Core.Replay;
using Hollowfall.Core.Terrain;
using Hollowfall.Core.World;

namespace Hollowfall.Tests;

/// <summary>The headless agent harness (docs/ai.md): determinism, replay agreement, valid decisions and the stuck watchdog.</summary>
public class AgentTests
{
    // Seed "1" has a three-floor dungeon in region (0, 1) with monster rooms on its first floor.
    private const string SeedName = "1";
    private const int RegionX = 0, RegionZ = 1;

    /// <summary>Short enough to keep the suite quick, long enough for the agent to fight.</summary>
    private const int TestTicks = 2400;

    private static (VoxelWorld World, DungeonSite Site) Fresh()
    {
        var world = new VoxelWorld(TerrainGenerator.SeedFromString(SeedName));
        return (world, world.Generator.Dungeons!.GetSite(RegionX, RegionZ)!);
    }

    private static AgentRunResult Run(Action<int, Vec3, AgentIntent>? onTick = null)
    {
        var (world, site) = Fresh();
        return AgentRunner.Play(SeedName, world, site, RegionX, RegionZ, TestTicks, onTick);
    }

    [Fact]
    public void TheSeedHasAFloorToPlay()
    {
        var (_, site) = Fresh();
        Assert.True(site.FloorCount >= 2);
        Assert.Contains(site.Spawns, sp => sp.Floor == 0 && sp.Kind == SpawnKind.Monster);
    }

    [Fact]
    public void TheSameSeedPlaysTheSameRun()
    {
        var a = Run();
        var b = Run();
        Assert.Equal(a.Outcome, b.Outcome);
        Assert.Equal(a.Ticks, b.Ticks);
        Assert.Equal(a.Kills, b.Kills);
        Assert.Equal(a.RoomsVisited, b.RoomsVisited);
        Assert.Equal(a.FinalHash, b.FinalHash);
        Assert.Equal(a.Frames, b.Frames);
    }

    [Fact]
    public void ARecordedRunReplaysToTheSameState()
    {
        var live = Run();
        Assert.NotEqual(AgentOutcome.Failed, live.Outcome);
        Assert.Equal(live.Ticks, live.Frames.Count);

        // The frames are the quantised inputs the live sim saw, so feeding them back must land on the same fingerprint.
        var replay = new RunReplay(SeedName, RegionX, RegionZ, 0, live.Frames.Count - 1, default, live.Frames);
        var (world, site) = Fresh();
        var sim = new CombatSim(world, site);
        sim.EnableRelations();
        Assert.Equal(live.FinalHash, ReplayRunner.Play(replay, sim, site).Hash);
    }

    [Fact]
    public void EveryDecisionIsAFiniteInputAndALookDirection()
    {
        int steps = 0;
        Run((_, feet, intent) =>
        {
            steps++;
            Assert.True(double.IsFinite(feet.X) && double.IsFinite(feet.Y) && double.IsFinite(feet.Z));
            Assert.InRange(intent.Look.Length, 0.999, 1.001);
            if (intent.Goal is { } goal) Assert.True(double.IsFinite(goal.X) && double.IsFinite(goal.Y) && double.IsFinite(goal.Z));
        });
        Assert.InRange(steps, 1, TestTicks); // every step is observed; the run may end early on a death or a clear
    }

    [Fact]
    public void ExploreHeadingIsAUnitDirectionThatIsFixedWithinABeat()
    {
        const long seed = 12345;
        var first = AgentPolicy.ExploreHeading(seed, 0);
        Assert.InRange(new Vec3(first.X, 0, first.Z).Length, 0.999, 1.001);
        Assert.Equal(first, AgentPolicy.ExploreHeading(seed, AgentPolicy.ExploreBeat - 1));
        Assert.NotEqual(first, AgentPolicy.ExploreHeading(seed, AgentPolicy.ExploreBeat));
        Assert.NotEqual(first, AgentPolicy.ExploreHeading(seed + 1, 0));
    }

    [Fact]
    public void StuckWatchFreesAnAgentThatGetsNoCloser()
    {
        var watch = new StuckWatch();
        bool freed = false;
        for (int t = 0; t < StuckWatch.StuckTicks + 1; t++) freed |= watch.Update(t, AgentAction.Chase, 10);
        Assert.True(freed);
        // It stays free for the whole beat, then walks its goal again.
        Assert.True(watch.Update(StuckWatch.StuckTicks + 1, AgentAction.Chase, 10));
        Assert.False(watch.Update(StuckWatch.StuckTicks + StuckWatch.FreeTicks + 5, AgentAction.Chase, 10));
    }

    [Fact]
    public void StuckWatchDoesNotFreeAnAgentThatIsGettingCloser()
    {
        var watch = new StuckWatch();
        for (int t = 0; t < 10 * StuckWatch.StuckTicks; t++)
            Assert.False(watch.Update(t, AgentAction.Chase, 20 - t * 0.05));
    }

    [Fact]
    public void StuckWatchNeverFreesAHoldingOrExploringAgent()
    {
        var watch = new StuckWatch();
        for (int t = 0; t < 10 * StuckWatch.StuckTicks; t++)
        {
            Assert.False(watch.Update(t, AgentAction.Hold, double.PositiveInfinity));
            Assert.False(watch.Update(t, AgentAction.Explore, double.PositiveInfinity));
        }
    }

    [Fact]
    public void TheArrivalPointStandsOnTheFloorAndNotInAPillar()
    {
        var (world, site) = Fresh();
        var (x, y, z) = site.ArrivalFeet(0);
        Assert.True(Navigation.CanStand(world.GetBlock, (int)Math.Floor(x), (int)Math.Floor(y), (int)Math.Floor(z)));
    }
}

/// <summary>The monitoring around the agent: invariants, the soak summary and the failure share strings.</summary>
public class AgentMonitoringTests
{
    private static CombatSim FreshSim()
    {
        var world = new VoxelWorld(TerrainGenerator.SeedFromString("1"));
        return new CombatSim(world, world.Generator.Dungeons!.GetSite(0, 1)!);
    }

    [Fact]
    public void AHealthyStepBreaksNoInvariant()
    {
        Assert.Null(AgentInvariants.Check(FreshSim(), new Vec3(10, 39, 10), lowestY: 0));
    }

    [Fact]
    public void ANonFinitePositionBreaksTheInvariant()
    {
        Assert.Contains("not finite", AgentInvariants.Check(FreshSim(), new Vec3(double.NaN, 39, 10), lowestY: 0));
    }

    [Fact]
    public void FallingOutOfTheDungeonBreaksTheInvariant()
    {
        Assert.Contains("fell out", AgentInvariants.Check(FreshSim(), new Vec3(10, -100, 10), lowestY: 0));
        // Just below the lowest floor is still in the dungeon's margin.
        Assert.Null(AgentInvariants.Check(FreshSim(), new Vec3(10, -AgentInvariants.FallMargin + 1, 10), lowestY: 0));
    }

    [Fact]
    public void TheSummaryCountsEachOutcomeAndAveragesTheRuns()
    {
        static AgentRunResult Run(AgentOutcome o, int ticks, int kills, int rooms) =>
            new("s", 0, 0, o, ticks, kills, rooms, 0, [], null);

        var runs = new[]
        {
            Run(AgentOutcome.Cleared, 600, 4, 3),
            Run(AgentOutcome.Died, 300, 1, 1),
            Run(AgentOutcome.TimedOut, 1200, 0, 2),
            Run(AgentOutcome.Failed, 60, 0, 1),
        };
        var s = SoakReport.Summarise(runs, skipped: 2);
        Assert.Equal(4, s.Runs);
        Assert.Equal(2, s.Skipped);
        Assert.Equal((1, 1, 1, 1), (s.Cleared, s.Died, s.TimedOut, s.Failed));
        Assert.Equal(0.25, s.ClearRate, 6);
        Assert.Equal(1.25, s.MeanKills, 6);
        Assert.Equal(1.75, s.MeanRoomsVisited, 6);
        Assert.Equal((600 + 300 + 1200 + 60) / 4.0 * RunReplay.Dt, s.MeanSeconds, 6);
    }

    [Fact]
    public void AnEmptyBatchSummarisesToZeros()
    {
        var s = SoakReport.Summarise([]);
        Assert.Equal((0, 0.0, 0.0), (s.Runs, s.ClearRate, s.MeanSeconds));
    }

    [Fact]
    public void ALineIsOneJsonObjectWithTheOutcomeAndTheHash()
    {
        var run = new AgentRunResult("seed-a", 2, -1, AgentOutcome.Died, 120, 3, 2, 0xABCDEFUL, [], null);
        var line = SoakReport.ToJsonLine(SoakReport.Line(run));
        Assert.DoesNotContain('\n', line);
        Assert.Contains("\"Outcome\":\"died\"", line);
        Assert.Contains("\"FinalHash\":\"0000000000abcdef\"", line);
    }

    [Fact]
    public void AFailureShareReplaysToTheStateItFailedIn()
    {
        var (world, site) = Fresh();
        var live = AgentRunner.Play("1", world, site, 0, 1, 900);

        // A failure keeps its frames, so the share string it writes must decode and replay to the same fingerprint.
        var failed = live with { Outcome = AgentOutcome.Failed, Failure = "test", FailureTick = live.Ticks - 1 };
        Assert.True(ShareString.TryDecode(SoakReport.FailureShare(failed), out var replay));
        var (world2, site2) = Fresh();
        var sim = new CombatSim(world2, site2);
        sim.EnableRelations();
        Assert.Equal(live.FinalHash, ReplayRunner.Play(replay!, sim, site2).Hash);
    }

    private static (VoxelWorld World, DungeonSite Site) Fresh()
    {
        var world = new VoxelWorld(TerrainGenerator.SeedFromString("1"));
        return (world, world.Generator.Dungeons!.GetSite(0, 1)!);
    }
}
