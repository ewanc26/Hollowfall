using Hollowfall.Core.Combat;
using Hollowfall.Core.Dungeon;
using Hollowfall.Core.Portals;

namespace Hollowfall.Core.Agents;

/// <summary>Where a route stands this tick.</summary>
public enum RouteState
{
    /// <summary>Walking to the next spot.</summary>
    Walking,

    /// <summary>Firing the two portals of a gap hop.</summary>
    Firing,

    /// <summary>Walking into the violet portal of a gap hop.</summary>
    Crossing,

    /// <summary>Standing on the goal.</summary>
    Arrived,

    /// <summary>No route to the goal exists with the hops that have not failed.</summary>
    NoRoute,
}

/// <summary>What the route asks of the player this tick.</summary>
/// <param name="WalkTo">A point to walk toward, or null when standing still.</param>
/// <param name="Look">The aim to fire or cross with, or null to keep the agent's own look.</param>
/// <param name="FireTeal">Fire the teal portal along <paramref name="Look"/>.</param>
/// <param name="FireViolet">Fire the violet portal along <paramref name="Look"/>.</param>
/// <param name="State">Where the route stands.</param>
/// <param name="Remaining">Steps still to take, which shrinks as the agent makes progress.</param>
public readonly record struct RouteCommand(Vec3? WalkTo, Vec3? Look, bool FireTeal, bool FireViolet, RouteState State, int Remaining);

/// <summary>
/// Follows a route from <see cref="DungeonReach.Route"/>: walking steps, and gap hops that the agent performs with its own portals.
/// A hop is fired from its stand point with the aims <see cref="GapPlan"/> gives, then the agent walks into the violet portal. A hop
/// that does not work within <see cref="HopBudgetTicks"/> is banned for the rest of the run, and the route is planned again around it.
/// The route is replanned on a fixed cadence, or when the goal moves, so the search does not run every tick.
/// </summary>
public sealed class RouteFollower
{
    /// <summary>Ticks a route is kept before it is planned again.</summary>
    public const int RepathTicks = 60;

    /// <summary>Ticks a hop may take (firing and crossing) before it is banned.</summary>
    public const int HopBudgetTicks = 240;

    private readonly DungeonSite _site;
    private readonly IReadOnlyList<Hop> _hops;
    private readonly HashSet<Spot> _known;
    private readonly bool _flat;
    private readonly HashSet<Hop> _banned = [];
    private List<DungeonReach.Step>? _route;
    private int _index;
    private Spot _goal;
    private int _plannedAt = int.MinValue;
    private int _hopStart;
    private int _fireStage;

    /// <param name="site">The dungeon the route is planned in.</param>
    /// <param name="hops">Every gap hop the dungeon has (<see cref="DungeonReach.Hops"/>).</param>
    /// <param name="reached">The spots reachable from the start (<see cref="DungeonReach.Analyse"/>), which anchor a body that has left the graph.</param>
    /// <param name="flat">Use only flat routes (<see cref="IsFlat"/>): no gap hops and no drops, so a chase never leaves the ground it is on.</param>
    public RouteFollower(DungeonSite site, IReadOnlyList<Hop> hops, IReadOnlyDictionary<Spot, int> reached, bool flat = false)
    {
        _site = site;
        _hops = hops;
        _flat = flat;
        _known = [.. reached.Keys];
    }

    /// <summary>The command for this tick, toward <paramref name="goal"/> from the feet.</summary>
    public RouteCommand Next(Vec3 feet, Spot goal, PortalSystem portals, int tick)
    {
        var here = Anchor(DungeonReach.SpotOf(feet.X, feet.Y, feet.Z));
        goal = Anchor(goal);
        if (_plannedAt == int.MinValue || goal != _goal || tick - _plannedAt >= RepathTicks) Plan(here, goal, tick);
        if (_route is null) return NoRoute;

        // Steps the body has already completed are passed over, so a walk that landed on a later spot skips the earlier ones.
        while (_index < _route.Count && here == _route[_index].To)
        {
            _index++;
            _fireStage = 0;
            _hopStart = tick;
        }
        int remaining = _route.Count - _index;
        if (_index >= _route.Count) return new RouteCommand(null, null, false, false, RouteState.Arrived, 0);

        var step = _route[_index];
        if (step.Via is not { } hop) return Walk(step.To, remaining);
        if (here != hop.Stand) return Walk(hop.Stand, remaining);

        if (_fireStage == 0)
        {
            _fireStage = 1;
            _hopStart = tick;
            return new RouteCommand(null, hop.Plan.FarAim, FireTeal: true, FireViolet: false, RouteState.Firing, remaining);
        }
        if (_fireStage == 1)
        {
            _fireStage = 2;
            return new RouteCommand(null, hop.Plan.NearAim, FireTeal: false, FireViolet: true, RouteState.Firing, remaining);
        }

        if (portals.Violet is { } violet && portals.Linked)
            return new RouteCommand(Flat(violet.Frame.Center), null, false, false, RouteState.Crossing, remaining);

        if (tick - _hopStart > HopBudgetTicks)
        {
            _banned.Add(hop);
            Plan(here, goal, tick);
            return NoRoute;
        }
        return new RouteCommand(null, hop.Plan.NearAim, false, false, RouteState.Firing, remaining);
    }

    /// <summary>How far (blocks) to look for a reachable spot when the body has left the graph.</summary>
    public const int AnchorRadius = 10;

    /// <summary>
    /// The spot a body is planned from. A body can leave the graph: a trap room's floor is spikes, which the planner never stands on, so a
    /// walk across it can end in a pocket with no spot of its own. Then the nearest reachable spot is used, and the body walks over the
    /// hazard to it, so the agent can plan its way out.
    /// </summary>
    private Spot Anchor(Spot here)
    {
        if (_known.Contains(here)) return here;
        Spot? best = null;
        int bestDistance = int.MaxValue;
        for (int dx = -AnchorRadius; dx <= AnchorRadius; dx++)
            for (int dz = -AnchorRadius; dz <= AnchorRadius; dz++)
                for (int dy = -2; dy <= 2; dy++)
                {
                    int d = dx * dx + dy * dy + dz * dz;
                    if (d >= bestDistance) continue;
                    var c = new Spot(here.X + dx, here.Y + dy, here.Z + dz);
                    if (_known.Contains(c)) (best, bestDistance) = (c, d);
                }
        return best ?? here;
    }

    private void Plan(Spot here, Spot goal, int tick)
    {
        _goal = goal;
        _plannedAt = tick;
        _index = 0;
        _fireStage = 0;
        _hopStart = tick;
        var open = _banned.Count == 0 ? _hops : _hops.Where(h => !_banned.Contains(h)).ToList();
        _route = DungeonReach.Route(_site, here, goal, open);
        if (_flat && _route is not null && !IsFlat(here, _route)) _route = null;
    }

    /// <summary>
    /// No way forward. Its remaining count is unbounded, so the stuck watch never reads it as progress.
    /// </summary>
    private static readonly RouteCommand NoRoute = new(null, null, false, false, RouteState.NoRoute, int.MaxValue);

    private static RouteCommand Walk(Spot to, int remaining) =>
        new(Centre(to), null, false, false, RouteState.Walking, remaining);

    /// <summary>The middle of a spot's cell, at its feet height.</summary>
    public static Vec3 Centre(Spot s) => new(s.X + 0.5, s.Y, s.Z + 0.5);

    private static Vec3 Flat(Vec3 p) => new(p.X, p.Y, p.Z);

    /// <summary>
    /// Whether a route stays on its ground: no gap hop, and no step that rises or drops more than one block from the one before it.
    /// A route that is not flat would have the agent jump, fall or cross a gap to reach its goal.
    /// </summary>
    public static bool IsFlat(Spot start, IReadOnlyList<DungeonReach.Step> route)
    {
        var previous = start;
        foreach (var step in route)
        {
            if (step.Via is not null || Math.Abs(step.To.Y - previous.Y) > 1) return false;
            previous = step.To;
        }
        return true;
    }

    /// <summary>
    /// The cheapest reached spot on <paramref name="floor"/>'s next floor, by fewest gap hops and then distance to the stairs. Null when the
    /// floor is the last one, has no stairs, or the next floor cannot be reached.
    /// </summary>
    public static Spot? DescentSpot(DungeonSite site, int floor, IReadOnlyDictionary<Spot, int> reached)
    {
        if (floor + 1 >= site.FloorCount || site.Floors[floor].ExitStairs is not { } exit) return null;
        double stairsX = site.OriginX + exit.X, stairsZ = site.OriginZ + exit.Z;

        Spot? best = null;
        (int Cost, double Distance) bestKey = (int.MaxValue, double.MaxValue);
        foreach (var (spot, cost) in reached)
        {
            if (site.FloorIndexAt(spot.X + 0.5, spot.Y, spot.Z + 0.5) != floor + 1) continue;
            double dx = spot.X - stairsX, dz = spot.Z - stairsZ;
            var key = (cost, dx * dx + dz * dz);
            if (key.CompareTo(bestKey) < 0)
            {
                best = spot;
                bestKey = key;
            }
        }
        return best;
    }
}
