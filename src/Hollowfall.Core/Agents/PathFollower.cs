using Hollowfall.Core.Combat;
using Hollowfall.Core.Physics;
using Hollowfall.Core.World;

namespace Hollowfall.Core.Agents;

/// <summary>
/// Walks an agent along an A* path over the voxel cells (<see cref="Navigation.FindPath"/>). The path is recomputed on a fixed
/// cadence or when the goal has moved, so the agent does not search every step. When no path exists (the agent is in the air, or
/// the goal is out of reach) it heads straight for the goal, which is what a player would do with no map.
/// </summary>
public sealed class PathFollower
{
    /// <summary>Ticks a path is kept before it is searched again.</summary>
    public const int RepathTicks = 30;

    /// <summary>How far (blocks) the goal may move before the path is searched again.</summary>
    public const double GoalTolerance = 2;

    /// <summary>How far (blocks) a path search may reach from its start. Beyond this the agent walks straight at the goal.</summary>
    public const int SearchReach = 40;

    /// <summary>Distance (blocks) at which a waypoint counts as reached.</summary>
    private const double WaypointRadius = 0.45;

    private List<Navigation.Cell>? _path;
    private int _next;
    private Vec3 _goal;
    private int _searchedAt = int.MinValue;

    /// <summary>The horizontal unit direction to walk this step, or null when already at the goal.</summary>
    public (double X, double Z)? Direction(Func<int, int, int, BlockType> blockAt, Vec3 feet, Vec3 goal, Func<int, int, bool> inBounds, int tick)
    {
        // A failed search is not retried every step (it can explore a lot of cells): it is kept until the cadence or the goal says to search again.
        bool stale = tick - _searchedAt >= RepathTicks || _goal.DistanceTo(goal) > GoalTolerance || (_path is not null && _next >= _path.Count);
        if (stale)
        {
            _path = Navigation.FindPath(blockAt, CellOf(feet), CellOf(goal), inBounds);
            _next = 1;
            _goal = goal;
            _searchedAt = tick;
        }

        var waypoint = goal;
        if (_path is { } path)
        {
            while (_next < path.Count && HorizontalDistance(CellCentre(path[_next]), feet) < WaypointRadius) _next++;
            if (_next < path.Count) waypoint = CellCentre(path[_next]);
        }

        var step = new Vec3(waypoint.X - feet.X, 0, waypoint.Z - feet.Z);
        return step.Length < 1e-6 ? null : (step.X / step.Length, step.Z / step.Length);
    }

    /// <summary>The voxel cell a point stands in.</summary>
    public static Navigation.Cell CellOf(Vec3 p) => new((int)Math.Floor(p.X), (int)Math.Floor(p.Y), (int)Math.Floor(p.Z));

    /// <summary>The search box: cells within <see cref="SearchReach"/> of the start on the ground plane.</summary>
    public static Func<int, int, bool> WithinReach(Vec3 start)
    {
        int cx = (int)Math.Floor(start.X), cz = (int)Math.Floor(start.Z);
        return (x, z) => Math.Abs(x - cx) <= SearchReach && Math.Abs(z - cz) <= SearchReach;
    }

    private static Vec3 CellCentre(Navigation.Cell c) => new(c.X + 0.5, c.Y, c.Z + 0.5);

    private static double HorizontalDistance(Vec3 a, Vec3 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
}
