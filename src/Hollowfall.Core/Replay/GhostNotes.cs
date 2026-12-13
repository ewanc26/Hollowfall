using System.Globalization;
using Hollowfall.Core.Story;

namespace Hollowfall.Core.Replay;

/// <summary>A note written by a recorded run: where its ghost ended, and what that run says of itself.</summary>
public sealed record GhostNote(string Text, double X, double Y, double Z);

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
        string returns = last.Respawns == 1 ? "1 return" : $"{last.Respawns} returns";

        string text = $"Someone stood where you stand now and looked back. They reached the cord's end in {seconds} seconds, with {returns}. "
            + (replay.IsVerifiable ? "They were you." : "The Hollow does not keep the rest of their account.");

        return new GhostNote(text, last.Fx / (double)ReplayFrame.PositionScale, last.Fy / (double)ReplayFrame.PositionScale, last.Fz / (double)ReplayFrame.PositionScale);
    }

    /// <summary>The same note as a lore note the existing reader can show: the id names the floor and the seed-free replay, and its title is the one the game gives it.</summary>
    public static StoryNote AsStoryNote(RunReplay replay, GhostNote note) =>
        new($"ghost-{replay.Floor}", replay.Floor, 0, "Your own back", note.Text);
}
