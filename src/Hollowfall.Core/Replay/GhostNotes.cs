using System.Globalization;
using Hollowfall.Core.Dungeon;
using Hollowfall.Core.Story;

namespace Hollowfall.Core.Replay;

/// <summary>A note written by a recorded run: where its ghost ended, and what that run says of itself.</summary>
public sealed record GhostNote(string Text, double X, double Y, double Z)
{
    /// <summary>Whether a player standing here can read the note: the same reach as a scroll's.</summary>
    public bool InReach(double x, double y, double z) =>
        Math.Abs(y - Y) <= NotePlacer.ReachHeight && (x - X) * (x - X) + (z - Z) * (z - Z) <= NotePlacer.Reach * NotePlacer.Reach;
}

/// <summary>
/// Turns a recorded floor into a note, the way Ansel "saw his own back": the place your best run ended is marked with what it did,
/// as if someone had stood there and looked back at you. Pure and deterministic: the same replay always gives the same note, and
/// nothing is written to a save. A replay with no frames has no place to stand, so it gives no note.
/// </summary>
public static class GhostNotes
{
    /// <summary>Longest text a note may carry, the same limit as the other lore notes.</summary>
    public const int MaxLength = 300;

    public static GhostNote? From(RunReplay replay)
    {
        ArgumentNullException.ThrowIfNull(replay);
        if (replay.Frames.Count == 0) return null;

        ReplayFrame last = replay.Frames[^1];
        string seconds = replay.Result.Seconds.ToString("F1", CultureInfo.InvariantCulture);
        // Each step records the respawns that happened just before it, so the floor's total is their sum.
        int respawns = 0;
        for (int i = replay.StartTick; i <= Math.Min(replay.EndTick, replay.Frames.Count - 1); i++) respawns += replay.Frames[i].Respawns;
        string returns = respawns == 1 ? "1 return" : $"{respawns} returns";

        string text = $"Someone stood where you stand now and looked back. They reached the cord's end in {seconds} seconds, with {returns}. "
            + (replay.IsVerifiable ? "They were you." : "The Hollow does not keep the rest of their account.");

        return new GhostNote(text, last.Fx / (double)ReplayFrame.PositionScale, last.Fy / (double)ReplayFrame.PositionScale, last.Fz / (double)ReplayFrame.PositionScale);
    }

    /// <summary>
    /// The note where it can lie in the dungeon: the latest step of the floor on which the run stood on open floor, clear of doors,
    /// anything spawned and every scroll, so that one press of Interact never does two things. Null when there was no such step.
    /// </summary>
    public static GhostNote? Place(RunReplay replay, DungeonSite site, IReadOnlyList<NoteSpot> notes)
    {
        ArgumentNullException.ThrowIfNull(site);
        if (From(replay) is not { } note || replay.Floor < 0 || replay.Floor >= site.FloorCount) return null;
        var layout = site.Floors[replay.Floor];
        var spawns = site.Spawns.Where(s => s.Floor == replay.Floor).ToList();

        for (int i = Math.Min(replay.EndTick, replay.Frames.Count - 1); i >= replay.StartTick; i--)
        {
            ReplayFrame frame = replay.Frames[i];
            if ((frame.Flags & ReplayFrame.AirborneBit) != 0) continue;
            var feet = frame.Feet;
            if (site.FloorIndexAt(feet.X, feet.Y, feet.Z) != replay.Floor) continue;
            int x = (int)Math.Floor(feet.X) - site.OriginX, z = (int)Math.Floor(feet.Z) - site.OriginZ;
            if (layout.CellAt(x, z) != CellKind.Floor || NotePlacer.NearDoor(layout, x, z) || NotePlacer.NearSpawn(spawns, x, z, site)) continue;
            // Twice the reach apart, so no spot is in range of both a scroll and this note.
            if (notes.Any(n => n.Floor == replay.Floor && Math.Abs(n.X - feet.X) <= 2 * NotePlacer.Reach && Math.Abs(n.Z - feet.Z) <= 2 * NotePlacer.Reach)) continue;
            return note with { X = feet.X, Y = feet.Y, Z = feet.Z };
        }
        return null;
    }

    /// <summary>The same note as a lore note the existing reader can show: the id names the floor and the seed-free replay, and its title is the one the game gives it.</summary>
    public static StoryNote AsStoryNote(RunReplay replay, GhostNote note) =>
        new($"ghost-{replay.Floor}", replay.Floor, 0, "Your own back", note.Text);
}
