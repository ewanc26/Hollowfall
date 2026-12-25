using Hollowfall.Core.Combat;
using Hollowfall.Core.Dungeon;
using Hollowfall.Core.Physics;
using Hollowfall.Core.Portals;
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
/// Notices when a walking agent has stopped getting closer to where it is going (its route steps left, or its goal distance), which happens when its path runs into a wall the
/// search did not know about. The runner then explores for a while instead of pushing into the wall for the rest of the run.
/// </summary>
public sealed class StuckWatch
{
    /// <summary>Ticks without getting closer before the agent counts as stuck.</summary>
    public const int StuckTicks = 60;

    /// <summary>How much closer (blocks, or steps) the goal must get within <see cref="StuckTicks"/> to count as progress.</summary>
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
    public bool Update(int tick, AgentAction movement, double progress)
    {
        if (tick < _freeUntil) return true;
        if (movement is not (AgentAction.Chase or AgentAction.Descend or AgentAction.Seek))
        {
            _bestDistance = double.PositiveInfinity;
            _progressTick = tick;
        }
        else if (_progressTick < 0 || progress < _bestDistance - ProgressBlocks)
        {
            _bestDistance = progress;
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
/// Whether an enemy can be walked to: a route exists from the feet to the enemy's spot, planned by the same <see cref="DungeonReach"/>
/// the chase uses. Each enemy is checked once every <see cref="Interval"/> ticks, so a crowd does not turn every step into a search.
/// </summary>
public sealed class Reachability
{
    public const int Interval = 60;
    private readonly DungeonSite _site;
    private readonly IReadOnlyList<Hop> _hops;
    private readonly Dictionary<int, (int Tick, bool Reachable)> _known = [];

    public Reachability(DungeonSite site, IReadOnlyList<Hop> hops)
    {
        _site = site;
        _hops = hops;
    }

    public bool Reachable(Vec3 feet, Enemy enemy, int tick)
    {
        if (_known.TryGetValue(enemy.Id, out var k) && tick - k.Tick < Interval) return k.Reachable;
        var start = DungeonReach.SpotOf(feet.X, feet.Y, feet.Z);
        var route = DungeonReach.Route(_site, start, DungeonReach.SpotOf(enemy.Feet.X, enemy.Feet.Y, enemy.Feet.Z), _hops);
        bool reachable = route is not null && RouteFollower.IsFlat(start, route);
        _known[enemy.Id] = (tick, reachable);
        return reachable;
    }
}

/// <summary>
/// Plays the first floor of a dungeon with <see cref="AgentPolicy"/> through the same path a live game takes: the body moves with
/// <see cref="PortalWalker.Step"/>, every step is quantised by <see cref="ReplayRecorder"/> before the sim sees it, and a cleared
/// floor is saved as a replay that <see cref="ReplayRunner.Verify"/> accepts. Walking goes by <see cref="DungeonReach"/> routes, which
/// include the portal hops over gaps; the agent fires its own portals for those hops.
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
        const int floor = 0;
        var sim = new CombatSim(world, site);
        sim.EnableRelations();
        var rec = new ReplayRecorder();
        var visited = new HashSet<int>();
        var done = new HashSet<int>(); // rooms reached or given up on: seeking skips them
        var layout = site.Floors[floor];

        var (startX, startY, startZ) = site.ArrivalFeet(floor);
        var body = new PlayerBody(startX, startY, startZ);
        var hops = DungeonReach.Hops(site);
        var reached = DungeonReach.Analyse(site, DungeonReach.SpotOf(startX, startY, startZ), hops);
        var descent = RouteFollower.DescentSpot(site, floor, reached);
        var routes = new RouteFollower(site, hops, reached);
        var chaseRoutes = new RouteFollower(site, hops, reached, flat: true);
        var reach = new Reachability(site, hops);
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
                var intent = AgentPolicy.Decide(sim, world.GetBlock, feet, eye, t, seed, sim.Vitals.Health / sim.Vitals.Max, seekPoint,
                    descent is { } d ? RouteFollower.Centre(d) : null, e => reach.Reachable(feet, e, t));

                RouteCommand? route = intent.Movement is AgentAction.Chase or AgentAction.Seek or AgentAction.Descend && intent.Goal is { } goal
                    ? (intent.Movement == AgentAction.Chase ? chaseRoutes : routes).Next(feet, DungeonReach.SpotOf(goal.X, goal.Y, goal.Z), sim.Portals, t)
                    : null;

                // A seek whose room has no route is given up on, so the agent moves on to the next room rather than waiting.
                if (route is { State: RouteState.NoRoute } && intent.Movement == AgentAction.Seek && NextRoom(site, floor, feet, done) is { } skipped)
                    done.Add(skipped.Room);

                bool stuck = watch.Update(t, intent.Movement, route is { } r ? r.Remaining : intent.Goal is { } g ? feet.DistanceTo(g) : double.PositiveInfinity);
                var (moveX, moveZ) = stuck ? Heading(seed, t, feet, world.GetBlock) : Input(intent, route, feet);
                var look = route?.Look ?? intent.Look;
                var crossing = PortalWalker.Step(body, sim.Portals, RunReplay.Dt, moveX, moveZ, stuck && body.OnGround, world.GetBlock, look, Pace(feet, route));
                onTick?.Invoke(t, Feet(body), intent);

                feet = Feet(body);
                eye = feet + new Vec3(0, GapCrossing.EyeHeight, 0);
                var view = new PlayerView(feet, eye, look, !body.OnGround, false, new Vec3(body.VelocityX, body.VelocityY, body.VelocityZ), crossing is not null);
                bool firing = route is { State: RouteState.Firing or RouteState.Crossing };
                var actions = new PlayerActions(
                    FireRevolver: intent.Fire && !firing, FireShotgun: intent.Shotgun && !firing, Parry: intent.Parry,
                    PortalTeal: route?.FireTeal ?? false, PortalViolet: route?.FireViolet ?? false);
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
                        replay = rec.Finish(seedName, regionX, regionZ, floor, new FloorRecord(c.Result.Overall, c.Result.Points, c.Seconds), cords: site.CordsCut);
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
    /// The horizontal input for the body this step. A route sets it while the agent chases, seeks or descends. Retreat and explore walk
    /// straight at their point. Holding still gives nothing.
    /// </summary>
    private static (double X, double Z) Input(AgentIntent intent, RouteCommand? route, Vec3 feet)
    {
        if (route is { WalkTo: { } to }) return Toward(feet, to) ?? (0, 0);
        if (route is null && intent.Goal is { } goal && intent.Movement is AgentAction.Retreat or AgentAction.Explore) return Toward(feet, goal) ?? (0, 0);
        return (0, 0);
    }

    /// <summary>
    /// The walking speed for this step. Momentum carries a body past the spot a route wants it on, which can put it on a spike, so the
    /// agent eases off as it closes on a waypoint. It stops at full stop distance, and never slower than a quarter of walking speed.
    /// </summary>
    private static double Pace(Vec3 feet, RouteCommand? route)
    {
        if (route is not { WalkTo: { } to }) return PlayerBody.WalkSpeed;
        double dx = to.X - feet.X, dz = to.Z - feet.Z;
        return PlayerBody.WalkSpeed * Math.Clamp(Math.Sqrt(dx * dx + dz * dz) / ArrivalRadius, MinPace, 1);
    }

    /// <summary>Distance (blocks) from a waypoint at which the agent starts to slow down.</summary>
    public const double ArrivalRadius = 1.0;

    /// <summary>The slowest pace near a waypoint, as a share of walking speed.</summary>
    public const double MinPace = 0.25;

    /// <summary>
    /// The walk for a stuck agent: the explore heading for this beat, turned away from spikes when it would take the agent onto one.
    /// A spike trap that a blind walk walks into is what strands the agent, so the heading is checked a step ahead.
    /// </summary>
    private static (double X, double Z) Heading(long seed, int tick, Vec3 feet, Func<int, int, int, BlockType> blockAt)
    {
        var h = AgentPolicy.ExploreHeading(seed, tick);
        double angle = Math.Atan2(h.Z, h.X);
        for (int k = 0; k < 8; k++)
        {
            double a = angle + (k % 2 == 0 ? 1 : -1) * (k + 1) / 2 * (Math.PI / 4);
            double x = Math.Cos(a), z = Math.Sin(a);
            if (blockAt((int)Math.Floor(feet.X + x), (int)Math.Floor(feet.Y) - 1, (int)Math.Floor(feet.Z + z)) != BlockType.Spikes) return (x, z);
        }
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
