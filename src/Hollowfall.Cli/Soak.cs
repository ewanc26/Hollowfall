using Hollowfall.Core.Agents;
using Hollowfall.Core.Dungeon;
using Hollowfall.Core.Terrain;
using Hollowfall.Core.World;

/// <summary>
/// <c>--soak &lt;runs&gt; [--seed-prefix &lt;text&gt;] [--out &lt;dir&gt;] [--ticks &lt;n&gt;]</c>: plays the headless agent on the first floor of
/// <c>&lt;prefix&gt;-0</c> .. <c>&lt;prefix&gt;-(runs-1)</c> and writes <c>runs.jsonl</c> (one line per run), <c>summary.json</c>, and
/// <c>failures/&lt;seed&gt;.share</c> for every failed run. Exits 1 if any run failed and 2 on bad arguments. Each run depends only on its seed, so a failure reproduces from the seed alone.
/// </summary>
internal static class Soak
{
    private const int SearchRegions = 2;

    public static void Run(string[] args)
    {
        if (!TryParse(args, out int runs, out string prefix, out string outDir, out int ticks, out string? error))
        {
            Console.Error.WriteLine(error);
            Console.Error.WriteLine("usage: --soak <runs> [--seed-prefix <text>] [--out <dir>] [--ticks <n>]");
            Environment.ExitCode = 2;
            return;
        }

        Directory.CreateDirectory(Path.Combine(outDir, "failures"));
        var results = new List<AgentRunResult>();
        var failures = new List<SoakLine>();
        int skipped = 0;
        var sw = System.Diagnostics.Stopwatch.StartNew();

        using (var jsonl = new StreamWriter(Path.Combine(outDir, "runs.jsonl"), append: false))
        {
            for (int i = 0; i < runs; i++)
            {
                string seed = $"{prefix}-{i}";
                var world = new VoxelWorld(TerrainGenerator.SeedFromString(seed));
                if (NearestSite(world) is not { } site)
                {
                    skipped++;
                    continue;
                }

                var run = AgentRunner.Play(seed, world, site, site.RegionX, site.RegionZ, ticks);
                results.Add(run);

                string? replayPath = null;
                if (run.Outcome == AgentOutcome.Failed)
                {
                    replayPath = Path.Combine("failures", $"{seed}.share");
                    File.WriteAllText(Path.Combine(outDir, replayPath), SoakReport.FailureShare(run) + Environment.NewLine);
                }

                var line = SoakReport.Line(run, replayPath);
                if (replayPath is not null) failures.Add(line);
                jsonl.WriteLine(SoakReport.ToJsonLine(line));
                jsonl.Flush();
                Console.WriteLine($"[{i + 1}/{runs}] {seed}  {run.Outcome,-9} {run.Seconds,6:F1}s  kills {run.Kills}  rooms {run.RoomsVisited}" + (run.Failure is null ? "" : $"  {run.Failure}"));
            }
        }

        var summary = SoakReport.Summarise(results, skipped, failures);
        File.WriteAllText(Path.Combine(outDir, "summary.json"), SoakReport.ToJson(summary) + Environment.NewLine);
        Console.WriteLine($"\n{summary.Runs} runs in {sw.Elapsed.TotalSeconds:F0} s: {summary.Cleared} cleared, {summary.Died} died, {summary.TimedOut} timed out, {summary.Failed} failed, {summary.Skipped} skipped (no dungeon).");
        Console.WriteLine($"Written to {Path.GetFullPath(outDir)}");
        if (summary.Failed > 0) Environment.ExitCode = 1;
    }

    /// <summary>The first dungeon found by searching outward from the origin's regions, or null when there is none in range.</summary>
    private static DungeonSite? NearestSite(VoxelWorld world)
    {
        for (int r = 0; r <= SearchRegions; r++)
            for (int rx = -r; rx <= r; rx++)
                for (int rz = -r; rz <= r; rz++)
                    if (Math.Max(Math.Abs(rx), Math.Abs(rz)) == r && world.Generator.Dungeons!.GetSite(rx, rz) is { FloorCount: >= 1 } site) return site;
        return null;
    }

    private static bool TryParse(string[] args, out int runs, out string prefix, out string outDir, out int ticks, out string? error)
    {
        runs = 0; prefix = "soak"; outDir = "soak-out"; ticks = AgentRunner.DefaultMaxTicks; error = null;
        int at = Array.IndexOf(args, "--soak");
        if (at + 1 >= args.Length || !int.TryParse(args[at + 1], out runs) || runs < 1 || runs > 100_000)
        {
            error = "--soak needs a run count from 1 to 100000";
            return false;
        }
        for (int i = 0; i + 1 < args.Length; i++)
        {
            switch (args[i])
            {
                case "--seed-prefix": prefix = args[++i]; break;
                case "--out": outDir = args[++i]; break;
                case "--ticks":
                    if (!int.TryParse(args[++i], out ticks) || ticks < 1 || ticks > Hollowfall.Core.Replay.RunReplay.MaxTicks) { error = $"--ticks needs a count from 1 to {Hollowfall.Core.Replay.RunReplay.MaxTicks}"; return false; }
                    break;
            }
        }
        if (prefix.Length == 0 || prefix.Length > 40) { error = "--seed-prefix needs 1 to 40 characters"; return false; }
        return true;
    }
}
