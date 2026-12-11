using System.Text.Json;
using System.Text.Json.Nodes;

namespace Hollowfall.Core.Donation;

/// <summary>What the support notice remembers: when you first played, when it last appeared, and whether you opted out.</summary>
public sealed record DonationState(long? FirstSeenMs, long? LastShownMs, bool OptOut);

/// <summary>
/// An occasional, dismissible support card. Pure rules with no engine dependency, so they are unit tested directly.
/// Nothing shows until two weeks after the first launch, it appears at most once every 180 days, dismissing is one press, and
/// "don't show again" is a permanent opt-out. Saved as <c>donation.json</c> in the data folder: read defensively, saved atomically.
/// </summary>
public static class DonationNotice
{
    public const long FirstLaunchDelayMs = 14L * 24 * 60 * 60 * 1000;
    public const long ShowIntervalMs = 180L * 24 * 60 * 60 * 1000;
    public const int MaxFileBytes = 512;

    public static DonationState Empty { get; } = new(null, null, false);

    public static DonationState RecordLaunch(DonationState state, long nowMs) =>
        state.FirstSeenMs is null ? state with { FirstSeenMs = nowMs } : state;

    public static bool ShouldShow(DonationState state, long nowMs)
    {
        if (state.OptOut || state.FirstSeenMs is not long first) return false;
        if (nowMs - first < FirstLaunchDelayMs) return false;
        if (state.LastShownMs is long last && nowMs - last < ShowIntervalMs) return false;
        return true;
    }

    public static DonationState MarkShown(DonationState state, long nowMs) => state with { LastShownMs = nowMs };

    public static DonationState OptOut(DonationState state) => state with { OptOut = true };

    public static string ToJson(DonationState state)
    {
        var root = new JsonObject
        {
            ["firstSeenMs"] = state.FirstSeenMs,
            ["lastShownMs"] = state.LastShownMs,
            ["optOut"] = state.OptOut,
        };
        return root.ToJsonString();
    }

    /// <summary>Parses the file. Anything malformed or out of range gives the empty state; it never throws.</summary>
    public static DonationState FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Empty;
        try
        {
            if (JsonNode.Parse(json) is not JsonObject root) return Empty;
            return new DonationState(Millis(root, "firstSeenMs"), Millis(root, "lastShownMs"), root["optOut"] is JsonValue v && v.TryGetValue<bool>(out var b) && b);
        }
        catch (JsonException)
        {
            return Empty;
        }
    }

    public static DonationState Load(string path)
    {
        try
        {
            if (!File.Exists(path) || new FileInfo(path).Length > MaxFileBytes) return Empty;
            return FromJson(File.ReadAllText(path));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return Empty; }
    }

    public static bool TrySave(DonationState state, string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            string temp = path + ".tmp";
            File.WriteAllText(temp, ToJson(state));
            File.Move(temp, path, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static long? Millis(JsonObject root, string name) =>
        root[name] is JsonValue v && v.TryGetValue<double>(out var d) && double.IsFinite(d) && d >= 0 && d < 4e12 ? (long)d : null;
}
