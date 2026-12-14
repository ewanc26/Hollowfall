using Hollowfall.Core.Combat;

namespace Hollowfall.Core.Agents;

/// <summary>
/// Checks that the simulation is still in a state the game can be in. Each check returns a short reason, or null when the state is
/// fine. A broken invariant ends the run as <see cref="AgentOutcome.Failed"/> with the seed, so the failure can be replayed.
/// </summary>
public static class AgentInvariants
{
    /// <summary>How far (blocks) below the lowest floor a player may fall before it counts as having left the dungeon.</summary>
    public const double FallMargin = 16;

    /// <summary>The first broken invariant after one step, or null.</summary>
    public static string? Check(CombatSim sim, Vec3 feet, double lowestY)
    {
        if (!IsFinite(feet)) return $"player position is not finite ({feet.X}, {feet.Y}, {feet.Z})";
        if (feet.Y < lowestY - FallMargin) return $"player fell out of the dungeon (y {feet.Y:F1}, lowest floor {lowestY:F1})";
        if (!double.IsFinite(sim.Vitals.Health) || sim.Vitals.Health > sim.Vitals.Max + 1e-9) return $"player health is out of range ({sim.Vitals.Health})";
        foreach (var e in sim.Enemies)
            if (!IsFinite(e.Feet)) return $"enemy {e.Id} position is not finite";
        return null;
    }

    private static bool IsFinite(Vec3 v) => double.IsFinite(v.X) && double.IsFinite(v.Y) && double.IsFinite(v.Z);
}
