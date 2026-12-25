using System.Text.Json;
using System.Text.Json.Nodes;

namespace Hollowfall.Core.Dungeon;

/// <summary>
/// How many times a delver has cut a cord in each dungeon region of a seed. Each cut is one reshuffle: the next time that region's
/// dungeon is built, its rooms come out differently, while its site, the surface and the terrain stay exactly where they were.
/// Kept by seed, saved as JSON beside the other progress, bounded in size, and read defensively: a damaged file loses only its bad
/// entries (a file that is not valid JSON, or repeats a key, loads as empty), and nothing here can stop the game from loading.
/// </summary>
public sealed class CordEpochs
{
    public const int MaxSeeds = 100;
    public const int MaxRegionsPerSeed = 256;
    /// <summary>Must stay above the largest file the two limits above allow (under 1 MB), or a full store would not load again.</summary>
    public const int MaxFileBytes = 1024 * 1024;

    private readonly Dictionary<long, Dictionary<string, int>> _bySeed = [];

    /// <summary>How many cords have been cut in the region: zero for a region never reshuffled.</summary>
    public int Get(long seed, int regionX, int regionZ) =>
        _bySeed.TryGetValue(seed, out var regions) && regions.TryGetValue(Key(regionX, regionZ), out int n) ? n : 0;

    /// <summary>Cuts one cord in the region and returns the new count. Past the limits, nothing is recorded and the count stays.</summary>
    public int Cut(long seed, int regionX, int regionZ)
    {
        if (!_bySeed.TryGetValue(seed, out var regions))
        {
            if (_bySeed.Count >= MaxSeeds) return 0;
            regions = _bySeed[seed] = [];
        }
        string key = Key(regionX, regionZ);
        if (!regions.ContainsKey(key) && regions.Count >= MaxRegionsPerSeed) return regions.GetValueOrDefault(key);
        regions[key] = regions.GetValueOrDefault(key) + 1;
        return regions[key];
    }

    /// <summary>
    /// The cut a delver can make where they stand: one for the dungeon as it was built, so holding or repeating the key does
    /// nothing until the rooms have been rebuilt. True when a cord was cut.
    /// </summary>
    public bool TryDrop(long seed, DungeonSite site)
    {
        ArgumentNullException.ThrowIfNull(site);
        if (Get(seed, site.RegionX, site.RegionZ) != site.CordsCut) return false;
        return Cut(seed, site.RegionX, site.RegionZ) > site.CordsCut;
    }

    /// <summary>A store holding only the given count, to rebuild the rooms a recorded run was played in.</summary>
    public static CordEpochs Holding(long seed, int regionX, int regionZ, int count)
    {
        var cords = new CordEpochs();
        if (count > 0) cords._bySeed[seed] = new Dictionary<string, int> { [Key(regionX, regionZ)] = count };
        return cords;
    }

    /// <summary>A copy that later cuts do not change: a world is built from the counts it started with.</summary>
    public CordEpochs Snapshot()
    {
        var copy = new CordEpochs();
        foreach (var (seed, regions) in _bySeed) copy._bySeed[seed] = new Dictionary<string, int>(regions);
        return copy;
    }

    public string ToJson()
    {
        var root = new JsonObject();
        foreach (var (seed, regions) in _bySeed)
        {
            var node = new JsonObject();
            foreach (var (key, n) in regions) node[key] = n;
            root[seed.ToString(System.Globalization.CultureInfo.InvariantCulture)] = node;
        }
        return root.ToJsonString();
    }

    /// <summary>Reads the JSON, keeping every entry that is well formed and within the limits. Anything else is dropped.</summary>
    public static CordEpochs FromJson(string? json)
    {
        var cords = new CordEpochs();
        if (string.IsNullOrEmpty(json)) return cords;
        try
        {
            if (JsonNode.Parse(json, documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = false, MaxDepth = 4 }) is not JsonObject root) return cords;
            foreach (var (seedKey, regionsNode) in root)
            {
                if (cords._bySeed.Count >= MaxSeeds) break;
                if (!long.TryParse(seedKey, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long seed)) continue;
                if (regionsNode is not JsonObject regions) continue;
                var kept = new Dictionary<string, int>();
                foreach (var (key, countNode) in regions)
                {
                    if (kept.Count >= MaxRegionsPerSeed) break;
                    if (!IsKey(key) || countNode is not JsonValue value || !value.TryGetValue(out int n) || n <= 0) continue;
                    kept[key] = n;
                }
                if (kept.Count > 0) cords._bySeed[seed] = kept;
            }
        }
        catch (Exception e) when (e is JsonException or ArgumentException or InvalidOperationException or FormatException)
        {
            return new CordEpochs();
        }
        return cords;
    }

    /// <summary>Writes the file atomically (a temporary file, then a move), so a crash never leaves half a file.</summary>
    public bool TrySave(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            string temp = path + ".tmp";
            File.WriteAllText(temp, ToJson());
            File.Move(temp, path, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Loads the file, or an empty store when there is none or it is too large.</summary>
    public static CordEpochs Load(string path)
    {
        try
        {
            if (!File.Exists(path) || new FileInfo(path).Length > MaxFileBytes) return new CordEpochs();
            return FromJson(File.ReadAllText(path));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new CordEpochs();
        }
    }

    private static string Key(int regionX, int regionZ) => regionX.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + regionZ.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static bool IsKey(string key)
    {
        var parts = key.Split(',');
        return parts.Length == 2 && int.TryParse(parts[0], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out _)
            && int.TryParse(parts[1], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out _);
    }
}
