using System.Text.Json;
using System.Text.Json.Serialization;
using Hollowfall.Core.Replay;

namespace Hollowfall.Core.Agents;

/// <summary>One line of a soak's <c>runs.jsonl</c>: a run without its frames, which are kept only for failures.</summary>
public sealed record SoakLine(
    string Seed, int RegionX, int RegionZ, string Outcome, int Ticks, double Seconds, int Kills, int RoomsVisited,
    string FinalHash, bool Cleared, string? Failure, int? FailureTick, string? FailureReplay);

/// <summary>The totals of a soak, for <c>summary.json</c>.</summary>
public sealed record SoakSummary(
    int Runs, int Skipped, int Cleared, int Died, int TimedOut, int Failed,
    double MeanSeconds, double MeanKills, double MeanRoomsVisited, double ClearRate,
    IReadOnlyList<SoakLine> Failures);

/// <summary>
/// Turns run results into the records a soak writes. The records hold numbers and names only, so a batch can be read by a script
/// without the game. Failures carry a share string, which replays up to the step they failed on.
/// </summary>
public static class SoakReport
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } };
    private static readonly JsonSerializerOptions Compact = new() { Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } };

    /// <summary>The line for one run. <paramref name="failureReplay"/> is the file the failure was saved to, if it was.</summary>
    public static SoakLine Line(AgentRunResult run, string? failureReplay = null) => new(
        run.Seed, run.RegionX, run.RegionZ, run.Outcome.ToString().ToLowerInvariant(), run.Ticks, run.Seconds, run.Kills, run.RoomsVisited,
        run.FinalHash.ToString("x16"), run.Outcome == AgentOutcome.Cleared, run.Failure, run.FailureTick, failureReplay);

    /// <summary>
    /// The totals over a batch. <paramref name="skipped"/> counts seeds whose world had no dungeon to play, and
    /// <paramref name="failureLines"/> are the failed runs' lines, with the file each failure replay was saved to.
    /// </summary>
    public static SoakSummary Summarise(IReadOnlyList<AgentRunResult> runs, int skipped = 0, IReadOnlyList<SoakLine>? failureLines = null)
    {
        int Count(AgentOutcome o) => runs.Count(r => r.Outcome == o);
        int n = runs.Count;
        return new SoakSummary(
            Runs: n,
            Skipped: skipped,
            Cleared: Count(AgentOutcome.Cleared),
            Died: Count(AgentOutcome.Died),
            TimedOut: Count(AgentOutcome.TimedOut),
            Failed: Count(AgentOutcome.Failed),
            MeanSeconds: n == 0 ? 0 : runs.Average(r => r.Seconds),
            MeanKills: n == 0 ? 0 : runs.Average(r => r.Kills),
            MeanRoomsVisited: n == 0 ? 0 : runs.Average(r => r.RoomsVisited),
            ClearRate: n == 0 ? 0 : (double)Count(AgentOutcome.Cleared) / n,
            Failures: failureLines ?? []);
    }

    /// <summary>One line of JSON with no line breaks, for <c>runs.jsonl</c>.</summary>
    public static string ToJsonLine(SoakLine line) => JsonSerializer.Serialize(line, Compact);

    public static string ToJson(SoakSummary summary) => JsonSerializer.Serialize(summary, Indented);

    /// <summary>A failed run as a replayable share string: its frames, and the rules and world it came from.</summary>
    public static string FailureShare(AgentRunResult run) =>
        ShareString.Encode(new RunReplay(run.Seed, run.RegionX, run.RegionZ, 0, Math.Max(0, run.Frames.Count - 1), default, run.Frames));
}
