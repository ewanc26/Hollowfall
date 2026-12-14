using Hollowfall.Core.Combat;
using Hollowfall.Core.Dungeon;
using Hollowfall.Core.Terrain;
using Hollowfall.Core.World;

namespace Hollowfall.Core.Agents;

/// <summary>What an agent is doing with its movement this step.</summary>
public enum AgentAction
{
    /// <summary>Stand still and face the enemy, ready to parry.</summary>
    Hold,

    /// <summary>Back off from an enemy when hurt.</summary>
    Retreat,

    /// <summary>Walk the shortest path to the nearest enemy.</summary>
    Chase,

    /// <summary>Walk to the next floor once the room is clear.</summary>
    Descend,

    /// <summary>Walk the shortest path to the nearest monster room that has not been reached yet.</summary>
    Seek,

    /// <summary>Wander in a direction that changes on a fixed beat (used when stuck, and when there is nothing else to do).</summary>
    Explore,
}

/// <summary>
/// What an agent asks of the player this step. <see cref="Goal"/> is a world point the movement should head for (null when the
/// agent holds still or wanders); the runner turns it into a path and then into body input.
/// </summary>
public readonly record struct AgentIntent(AgentAction Movement, Vec3? Goal, bool Fire, bool Shotgun, bool Parry, Vec3 Look);

/// <summary>
/// A utility-scored policy in the style of Dave Mark's utility AI (GDC 2010, "Behavioral Mathematics for Game AI"): each option has
/// a score from the situation, and the highest score wins. Scores here are fixed linear considerations rather than response
/// curves, which keeps the policy small enough to read and test. It reads the simulation only to choose inputs; it never writes to it.
/// </summary>
public static class AgentPolicy
{
    /// <summary>Distance (blocks) inside which the agent fires its revolver.</summary>
    public const double AttackRange = 14;

    /// <summary>Distance inside which a telegraphing enemy is worth a parry (the sim's reach is larger, so this is a safe margin).</summary>
    public const double ParryRange = 3.0;

    /// <summary>Health fraction below which the agent backs off instead of pressing on.</summary>
    public const double RetreatHealth = 0.35;

    /// <summary>Distance inside which a hurt agent retreats.</summary>
    public const double RetreatRange = 4;

    /// <summary>Distance beyond which the agent closes the gap rather than shooting.</summary>
    public const double ChaseRange = 6;

    /// <summary>Ticks between revolver shots, and between shotgun blasts at close range.</summary>
    public const int RevolverEvery = 17, ShotgunEvery = 50;

    /// <summary>Where on its height the agent aims: the middle of the body, so short folk and tall creatures are both hit.</summary>
    public const double AimHeight = 0.6;

    /// <summary>Ticks an explore heading is kept before a new one is drawn.</summary>
    public const int ExploreBeat = 90;

    /// <summary>Distance of the point an explore heading aims for.</summary>
    public const double ExploreStride = 4;

    /// <summary>Hash salt that keeps explore headings independent of other seeded draws.</summary>
    private const int ExploreSalt = 0x41;

    // Base utilities. Movement picks the highest of these; parry and firing are separate buttons.
    private const double HoldUtility = 0.9, RetreatUtility = 0.8, DescendUtility = 0.7, ChaseUtility = 0.5, SearchUtility = 0.6, StandUtility = 0.55;

    /// <summary>
    /// Chooses this step's intent. Only enemies <paramref name="reachable"/> accepts are targets: an enemy behind a wall with no route is not chased. <paramref name="seek"/> is the point of the nearest monster room the run has not reached yet, or
    /// null when every one has been reached; the agent gets it from the floor's spawn list, which a player would learn by looking around.
    /// <paramref name="descent"/> is the spot on the next floor to head for, or null when the agent cannot go down.
    /// </summary>
    public static AgentIntent Decide(CombatSim sim, Func<int, int, int, BlockType> blockAt, Vec3 feet, Vec3 eye, int tick, long seed, double healthFraction, Vec3? seek, Vec3? descent, Func<Enemy, bool> reachable)
    {
        var target = Nearest(sim, feet, reachable);
        double distance = target is null ? double.PositiveInfinity : feet.DistanceTo(target.Feet);
        bool telegraphing = target?.Telegraphing ?? false;
        bool roomsLeft = seek is not null;

        // Each movement option scores 0 when it does not apply, and the highest score wins. Descending waits until the rooms are done.
        double hold = telegraphing && distance <= ParryRange ? HoldUtility : 0;
        double retreat = target is not null && healthFraction < RetreatHealth && distance < RetreatRange ? RetreatUtility : 0;
        double descend = target is null && !roomsLeft && descent is not null ? DescendUtility : 0;
        var heading = ExploreHeading(seed, tick);
        // Shots only go out when the line is clear, so the agent does not waste ammunition on walls it has not got round yet.
        var look = target is not null
            ? (target.Feet + new Vec3(0, target.Spec.Height * AimHeight, 0) - eye).Normalized()
            : new Vec3(heading.X, -0.1, heading.Z).Normalized();
        bool inRange = target is not null && distance <= AttackRange;
        bool clear = inRange && RayCast.FirstSolid(blockAt, eye, look, distance - 0.3) is null;

        // Without a clear shot the agent closes in on its target. Inside the chase range it stands and fires rather than wandering off.
        double chase = target is not null && (distance > ChaseRange || !clear) ? ChaseUtility : 0;
        double stand = target is not null && clear && !telegraphing ? StandUtility : 0;
        double search = target is null && roomsLeft ? SearchUtility : 0;

        var exploreGoal = feet + new Vec3(heading.X, 0, heading.Z) * ExploreStride;
        var movement = AgentAction.Explore;
        Vec3? goal = exploreGoal;
        if (hold > 0 && hold >= Math.Max(Math.Max(retreat, descend), Math.Max(chase, search))) (movement, goal) = (AgentAction.Hold, null);
        else if (retreat > 0 && retreat >= Math.Max(descend, Math.Max(chase, search))) (movement, goal) = (AgentAction.Retreat, target is null ? null : Away(feet, target.Feet));
        else if (descend > 0 && descend >= Math.Max(chase, search)) (movement, goal) = (AgentAction.Descend, descent);
        else if (stand > 0 && stand >= Math.Max(chase, search)) (movement, goal) = (AgentAction.Hold, null);
        else if (chase > 0 && chase >= search) (movement, goal) = (AgentAction.Chase, target?.Feet);
        else if (search > 0) (movement, goal) = (AgentAction.Seek, seek);

        bool fire = clear && tick % RevolverEvery == 0;
        bool shotgun = clear && distance < ChaseRange && tick % ShotgunEvery == 0;
        bool parry = telegraphing && distance <= ParryRange;
        return new AgentIntent(movement, goal, fire, shotgun, parry, look);
    }

    /// <summary>The living enemy nearest the feet that <paramref name="reachable"/> allows, or null when there is none.</summary>
    public static Enemy? Nearest(CombatSim sim, Vec3 feet, Func<Enemy, bool> reachable)
    {
        Enemy? best = null;
        double bestDistance = double.PositiveInfinity;
        foreach (var e in sim.Enemies)
        {
            if (!e.Targetable || e.Mind is { Species.Pacifist: true } || !reachable(e)) continue; // the agent does not hunt the pacifist folk
            double d = feet.DistanceTo(e.Feet);
            if (d < bestDistance) (best, bestDistance) = (e, d);
        }
        return best;
    }

    /// <summary>A unit heading on the ground plane for the current explore beat. A pure function of the seed and the beat.</summary>
    public static Vec3 ExploreHeading(long seed, int tick)
    {
        double angle = 2 * Math.PI * SeedHash.ToUnit(SeedHash.Hash(seed, tick / ExploreBeat, 0, ExploreSalt));
        return new Vec3(Math.Cos(angle), 0, Math.Sin(angle));
    }

    /// <summary>A point a few blocks from the feet, directly away from <paramref name="threat"/>.</summary>
    private static Vec3 Away(Vec3 feet, Vec3 threat)
    {
        var away = feet - threat;
        away = new Vec3(away.X, 0, away.Z);
        return away.Length < 1e-6 ? feet : feet + away.Normalized() * RetreatRange;
    }
}
