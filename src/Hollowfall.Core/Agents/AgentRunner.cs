using Hollowfall.Core.Combat;
using Hollowfall.Core.Dungeon;
using Hollowfall.Core.Physics;
using Hollowfall.Core.Replay;
using Hollowfall.Core.World;

namespace Hollowfall.Core.Agents;

/// <summary>How an agent run ended.</summary>
public enum AgentOutcome
{
    /// <summary>The floor was completed. The run carries a replay that verifies.</summary>
    Cleared,

    /// <summary>The player died before the floor was completed.</summary>
    Died,

    /// <summary>The run used all its ticks without finishing or dying.</summary>
    TimedOut,

    /// <summary>Something threw, or an invariant broke. <see cref="AgentRunResult.Failure"/> says what.</summary>
    Failed,
}

/// <summary>
/// What one agent run produced. Everything here is a function of the seed, the run length and the rules, so the same arguments
/// always give the same result: a failure can be reproduced from its seed alone.
/// </summary>
/// <param name="Seed">The seed name the world was built from.</param>
/// <param name="RegionX">The region of the dungeon the run was played in.</param>
/// <param name="RegionZ">The region of the dungeon the run was played in.</param>
/// <param name="Outcome">How the run ended.</param>
/// <param name="Ticks">How many fixed steps were played.</param>
/// <param name="Kills">Enemies the player killed on the floor.</param>
/// <param name="RoomsVisited">Distinct rooms of the floor the player stood in.</param>
/// <param name="FinalHash">The state fingerprint after the last step (see <see cref="ReplayRunner.StateHash"/>).</param>
/// <param name="Frames">Every step as recorded, quantised exactly as a replay stores them. Replaying them reproduces <paramref name="FinalHash"/>.</param>
/// <param name="Replay">The replay of the cleared floor, or null when the floor was not cleared or the run was too long to save.</param>
/// <param name="Failure">What went wrong, when <paramref name="Outcome"/> is <see cref="AgentOutcome.Failed"/>.</param>
/// <param name="FailureTick">The step the failure happened on, when there was one.</param>
public sealed record AgentRunResult(
    string Seed, int RegionX, int RegionZ, AgentOutcome Outcome, int Ticks, int Kills, int RoomsVisited,
    ulong FinalHash, IReadOnlyList<ReplayFrame> Frames, RunReplay? Replay, string? Failure = null, int? FailureTick = null)
{
    /// <summary>Game time the run covered, in seconds.</summary>
    public double Seconds => Ticks * RunReplay.Dt;
}

/// <summary>
/// Notices when a walking agent has stopped getting closer to where it is going, which happens when its path runs into a wall the
/// search did not know about. The runner then explores for a while instead of pushing into the wall for the rest of the run.
/// </summary>
public sealed class StuckWatch
{
    /// <summary>Ticks without getting closer before the agent counts as stuck.</summary>
    public const int StuckTicks = 60;

    /// <summary>How much closer (blocks) the goal must get within <see cref="StuckTicks"/> to count as progress.</summary>
    public const double ProgressBlocks = 1.0;

    /// <summary>How long (ticks) a stuck agent explores before it walks its goal again.</summary>
    public const int FreeTicks = 90;

    private double _bestDistance = double.PositiveInfinity;
    private int _progressTick = -1;
    private int _freeUntil = -1;

    /// <summary>
    /// Records this step and returns true while the agent should explore instead of walking its intent. The progress clock restarts
    /// when a free beat ends, so the agent always gets a full window to walk its goal again.
    /// </summary>
    public bool Update(int tick, AgentAction movement, double goalDistance)
    {
        if (tick < _freeUntil) return true;
        if (movement is not (AgentAction.Chase or AgentAction.Descend or AgentAction.Seek))
        {
            _bestDistance = double.PositiveInfinity;
            _progressTick = tick;
        }
        else if (_progressTick < 0 || goalDistance < _bestDistance - ProgressBlocks)
        {
            _bestDistance = goalDistance;
            _progressTick = tick;
        }
        else if (tick - _progressTick >= StuckTicks)
        {
            _freeUntil = tick + FreeTicks;
            _bestDistance = double.PositiveInfinity;
            _progressTick = _freeUntil;
            return true;
        }
        return false;
    }
}

/// <summary>
/// Whether an enemy can be walked to, checked with the same A* the chase uses. Each enemy is checked once every
/// <see cref="Interval"/> ticks, so a crowd does not turn every step into a search.
/// </summary>
public sealed class RouteCache
{
    public const int Interval = 60;
    private readonly Dictionary<int, (int Tick, bool Reachable)> _known = [];

    public bool Reachable(Func<int, int, int, BlockType> blockAt, Vec3 feet, Enemy enemy, int tick)
    {
        if (_known.TryGetValue(enemy.Id, out var k) && tick - k.Tick < Interval) return k.Reachable;
        bool reachable = Navigation.FindPath(blockAt, PathFollower.CellOf(feet), PathFollower.CellOf(enemy.Feet), PathFollower.WithinReach(feet)) is not null;
        _known[enemy.Id] = (tick, reachable);
        return reachable;
    }
}

/// <summary>
/// Plays the first floor of a dungeon with <see cref="AgentPolicy"/> through the same path a live game takes: the body moves with
/// <see cref="PlayerBody.Step"/>, every step is quantised by <see cref="ReplayRecorder"/> before the sim sees it, and a cleared
/// floor is saved as a replay that <see cref="ReplayRunner.Verify"/> accepts. Only the first floor is played; descending to
/// later floors is not recorded yet, because a replay has to start at the run's own start.
/// </summary>
public static class AgentRunner
{
    /// <summary>Three minutes of game time: long enough to clear a floor with room to spare, short enough for a batch.</summary>
    public const int DefaultMaxTicks = RunReplay.TicksPerSecond * 180;

    /// <summary>
    /// Plays one run. <paramref name="world"/> must be built from <paramref name="seedName"/> and not used by anything else, because the
    /// sim edits blocks (doors).
    /// </summary>
    public static AgentRunResult Play(string seedName, VoxelWorld world, DungeonSite site, int regionX, int regionZ, int maxTicks = DefaultMaxTicks,
        Action<int, Vec3, AgentIntent>? onTick = null)
    {
        var sim = new CombatSim(world, site);
        sim.EnableRelations();
        var rec = new ReplayRecorder();
        var visited = new HashSet<int>();
        var done = new HashSet<int>(); // rooms reached or given up on: seeking skips them
        var follower = new PathFollower();
        var routes = new RouteCache();
        const int floor = 0;
        var layout = site.Floors[floor];

        var (startX, startY, startZ) = site.ArrivalFeet(floor);
        var body = new PlayerBody(startX, startY, startZ);
        long seed = world.Seed;
        RunReplay? replay = null;
        AgentOutcome outcome = AgentOutcome.TimedOut;
        int ticks = 0;
        var watch = new StuckWatch();
        string? failure = null;

        try
        {
            for (int t = 0; t < maxTicks; t++)
            {
                ticks = t + 1;
                var feet = Feet(body);
                var eye = feet + new Vec3(0, GapCrossing.EyeHeight, 0);
                var seekPoint = NextRoom(site, floor, feet, done)?.Point;
                var intent = AgentPolicy.Decide(sim, world.GetBlock, feet, eye, t, seed, site, floor, sim.Vitals.Health / sim.Vitals.Max,
                    seekPoint, e => routes.Reachable(world.GetBlock, feet, e, t));

                bool stuck = watch.Update(t, intent.Movement, intent.Goal is { } g ? feet.DistanceTo(g) : double.PositiveInfinity);
                // A room the agent cannot reach is given up on for the rest of the run, rather than retried each time the watch frees it.
                if (stuck && intent.Movement == AgentAction.Seek && NextRoom(site, floor, feet, done) is { } target) done.Add(target.Room);
                var (moveX, moveZ) = stuck
                    ? Heading(seed, t)
                    : Walk(intent, feet, follower, world, t);
                body.Step(RunReplay.Dt, moveX, moveZ, stuck && body.OnGround, world.GetBlock);
                onTick?.Invoke(t, Feet(body), intent);

                feet = Feet(body);
                eye = feet + new Vec3(0, GapCrossing.EyeHeight, 0);
                var view = new PlayerView(feet, eye, intent.Look, !body.OnGround, false, new Vec3(body.VelocityX, body.VelocityY, body.VelocityZ));
                var actions = new PlayerActions(intent.Fire, intent.Shotgun, intent.Parry);
                (view, actions) = rec.Capture(view, actions);
                sim.Tick(RunReplay.Dt, view, actions);
                if (AgentInvariants.Check(sim, feet, site.LowestY) is { } broken)
                {
                    failure = broken;
                    break;
                }

                int room = RoomAt(layout, site, feet);
                if (room >= 0)
                {
                    visited.Add(room);
                    done.Add(room);
                }

                foreach (var e in sim.DrainEvents())
                {
                    if (e is FloorCompleted c && c.Floor == floor)
                    {
                        // The floor is done on this very tick, so the run so far is the replay.
                        replay = rec.Finish(seedName, regionX, regionZ, floor, new FloorRecord(c.Result.Overall, c.Result.Points, c.Seconds));
                        outcome = AgentOutcome.Cleared;
                    }
                }
                if (outcome == AgentOutcome.Cleared) break;
                if (sim.Dead)
                {
                    outcome = AgentOutcome.Died;
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            failure = $"{ex.GetType().Name}: {ex.Message}";
        }

        // A failed run keeps its frames and the step it failed on, so the failure can be replayed up to that point.
        if (failure is not null)
            return new AgentRunResult(seedName, regionX, regionZ, AgentOutcome.Failed, ticks, sim.KillsOn(floor), visited.Count,
                ReplayRunner.StateHash(sim, site.FloorCount, ticks), [.. rec.Frames], null, failure, ticks - 1);

        return new AgentRunResult(seedName, regionX, regionZ, outcome, ticks, sim.KillsOn(floor), visited.Count,
            ReplayRunner.StateHash(sim, site.FloorCount, ticks), [.. rec.Frames], replay);
    }

    private static Vec3 Feet(PlayerBody body) => new(body.X, body.Y, body.Z);

    /// <summary>The nearest monster room on the floor the run has not reached yet: its point to walk to and its room id.</summary>
    private static (Vec3 Point, int Room)? NextRoom(DungeonSite site, int floor, Vec3 feet, HashSet<int> done)
    {
        (Vec3 Point, int Room)? best = null;
        double bestDistance = double.PositiveInfinity;
        foreach (var sp in site.Spawns)
        {
            if (sp.Floor != floor || sp.Kind != SpawnKind.Monster || done.Contains(sp.RoomId)) continue;
            var point = new Vec3(sp.X + 0.5, sp.Y, sp.Z + 0.5);
            double d = feet.DistanceTo(point);
            if (d < bestDistance) (best, bestDistance) = ((point, sp.RoomId), d);
        }
        return best;
    }

    /// <summary>
    /// The horizontal input for the body this step. Holding still gives nothing. Exploring and retreating walk straight at their point,
    /// which is open-ended and needs no map. Chasing and descending follow the A* path, falling back to a straight walk when none exists.
    /// </summary>
    private static (double X, double Z) Walk(AgentIntent intent, Vec3 feet, PathFollower follower, VoxelWorld world, int tick)
    {
        if (intent.Movement == AgentAction.Hold || intent.Goal is not { } goal) return (0, 0);
        bool pathed = intent.Movement is AgentAction.Chase or AgentAction.Descend or AgentAction.Seek;
        var direction = pathed
            ? follower.Direction(world.GetBlock, feet, goal, PathFollower.WithinReach(feet), tick)
            : Toward(feet, goal);
        return direction is { } d ? (d.X, d.Z) : (0, 0);
    }

    /// <summary>The walk for a stuck agent: the explore heading for this beat, which changes when the beat does.</summary>
    private static (double X, double Z) Heading(long seed, int tick)
    {
        var h = AgentPolicy.ExploreHeading(seed, tick);
        return (h.X, h.Z);
    }

    private static (double X, double Z)? Toward(Vec3 feet, Vec3 goal)
    {
        double x = goal.X - feet.X, z = goal.Z - feet.Z, len = Math.Sqrt(x * x + z * z);
        return len < 1e-6 ? null : (x / len, z / len);
    }

    /// <summary>The room of the floor the feet stand in, or -1 outside the floor's layout.</summary>
    private static int RoomAt(FloorLayout layout, DungeonSite site, Vec3 feet) =>
        layout.RoomIdAt((int)Math.Floor(feet.X) - site.OriginX, (int)Math.Floor(feet.Z) - site.OriginZ);
}
