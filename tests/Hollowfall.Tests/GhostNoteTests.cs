using Hollowfall.Core.Combat;
using Hollowfall.Core.Dungeon;
using Hollowfall.Core.Story;
using Hollowfall.Core.Replay;

namespace Hollowfall.Tests;

public class GhostNoteTests
{
    private static RunReplay Replay(int frameCount, int respawns, double seconds, int version = RunReplay.SimVersion)
    {
        var frames = new List<ReplayFrame>();
        for (int t = 0; t < frameCount; t++)
            frames.Add(new ReplayFrame(2048 + t, 1024, -4096, 0, 1659, 0, 0, 0, 32767, 0, t == frameCount - 1 ? respawns : 0));
        return new RunReplay("ghost", 0, 0, 0, Math.Max(0, frameCount - 1), new FloorRecord(OverallGrade.B, 9, seconds), frames, version);
    }

    [Fact]
    public void AReplayWithNoFramesHasNoPlaceToStand()
    {
        Assert.Null(GhostNotes.From(Replay(0, 0, 12.0)));
    }

    [Fact]
    public void TheNoteStandsWhereTheRunEndedAndNamesItsTime()
    {
        var note = GhostNotes.From(Replay(120, 0, 12.34))!;
        Assert.Equal(2048 + 119, note.X * ReplayFrame.PositionScale, 6);
        Assert.Equal(1.0, note.Y, 9);
        Assert.Equal(-4.0, note.Z, 9);
        Assert.Contains("12.3 seconds", note.Text);
        Assert.Contains("with 0 returns", note.Text);
        Assert.Contains("They were you.", note.Text);
    }

    [Fact]
    public void ReturnsAreCountedAsOneOrMany()
    {
        Assert.Contains("with 1 return.", GhostNotes.From(Replay(10, 1, 3.0))!.Text);
        Assert.Contains("with 3 returns.", GhostNotes.From(Replay(10, 3, 3.0))!.Text);
    }

    [Fact]
    public void ReturnsAreSummedOverTheFloorAndNotEarlierFloors()
    {
        // Respawns are recorded on the step they happen, not as a running total.
        var frames = Enumerable.Range(0, 301)
            .Select(t => new ReplayFrame(t, 1024, 0, 0, 1659, 0, 0, 0, 32767, 0, t is 10 or 200 or 250 ? 1 : 0))
            .ToList();
        var replay = new RunReplay("ghost", 0, 0, 0, 300, new FloorRecord(OverallGrade.B, 9, 3), frames);
        Assert.Contains("with 2 returns.", GhostNotes.From(replay)!.Text);
    }

    [Fact]
    public void ThePlacedNoteStandsOnOpenFloorWhereNothingElseAnswersInteract()
    {
        var (seed, site) = NotePlacerTests.AllSites.First(s => NotePlacer.Place(s.Site, s.Seed).Any(n => n.Floor == 0));
        var notes = NotePlacer.Place(site, seed);
        var scroll = notes.First(n => n.Floor == 0);
        var clear = ClearSpot(site, notes);
        var chest = site.Spawns.First(s => s.Floor == 0 && s.Kind == SpawnKind.Loot);
        // Walk: an open spot, then in the air, then onto a chest, then onto a scroll, ending a floor below.
        var frames = new List<ReplayFrame>
        {
            Frame(clear.X, clear.Y, clear.Z),
            Frame(clear.X, clear.Y + 2, clear.Z) with { Flags = ReplayFrame.AirborneBit },
            Frame(chest.X + 0.5, chest.Y, chest.Z + 0.5),
            Frame(scroll.X, scroll.Y, scroll.Z),
            Frame(clear.X, DungeonSite.FloorY(1) + 1, clear.Z),
        };
        var replay = new RunReplay("ghost", site.RegionX, site.RegionZ, 0, frames.Count - 1, new FloorRecord(OverallGrade.B, 9, 100), frames);

        var note = GhostNotes.Place(replay, site, notes)!;

        Assert.Equal(clear.X, note.X, 2);
        Assert.Equal(clear.Y, note.Y, 2);
        Assert.Equal(clear.Z, note.Z, 2);
        Assert.True(note.InReach(clear.X, clear.Y, clear.Z));
        Assert.False(note.InReach(clear.X + NotePlacer.Reach + 0.1, clear.Y, clear.Z));
    }

    [Fact]
    public void ARunThatNeverStoodSomewhereClearLeavesNoNote()
    {
        var (seed, site) = NotePlacerTests.AllSites.First();
        var frames = new List<ReplayFrame> { Frame(site.OriginX - 50, DungeonSite.FloorY(0) + 1, site.OriginZ - 50) };
        var replay = new RunReplay("ghost", site.RegionX, site.RegionZ, 0, 0, new FloorRecord(OverallGrade.B, 9, 1), frames);
        Assert.Null(GhostNotes.Place(replay, site, NotePlacer.Place(site, seed)));
    }

    private static ReplayFrame Frame(double x, double y, double z) => new(
        (int)Math.Round(x * ReplayFrame.PositionScale), (int)Math.Round(y * ReplayFrame.PositionScale), (int)Math.Round(z * ReplayFrame.PositionScale),
        0, 1659, 0, 0, 0, 32767, 0, 0);

    /// <summary>The middle of a first-floor cell well away from doors, anything spawned and every scroll.</summary>
    private static (double X, double Y, double Z) ClearSpot(DungeonSite site, IReadOnlyList<NoteSpot> notes)
    {
        var floor = site.Floors[0];
        for (int z = 0; z < FloorLayout.Size; z++)
            for (int x = 0; x < FloorLayout.Size; x++)
            {
                var (wx, wy, wz) = site.ToWorld(0, x, z);
                bool open = floor.CellAt(x, z) == CellKind.Floor
                    && Enumerable.Range(-3, 7).All(dx => Enumerable.Range(-3, 7).All(dz => floor.CellAt(x + dx, z + dz) is not (CellKind.Door or CellKind.SecretDoor)))
                    && site.Spawns.All(s => s.Floor != 0 || Math.Abs(s.X - wx) > 5 || Math.Abs(s.Z - wz) > 5)
                    && notes.All(n => Math.Abs(n.X - wx) > 6 || Math.Abs(n.Z - wz) > 6);
                if (open) return (wx + 0.5, wy, wz + 0.5);
            }
        throw new InvalidOperationException("no clear cell");
    }

    [Fact]
    public void AnUnverifiableReplayKeepsBackItsAccount()
    {
        var note = GhostNotes.From(Replay(10, 0, 3.0, version: RunReplay.SimVersion - 1))!;
        Assert.DoesNotContain("They were you.", note.Text);
        Assert.Contains("does not keep the rest of their account", note.Text);
    }

    [Fact]
    public void TheStoryNoteCarriesTheSameWordsAndTheFloor()
    {
        var replay = Replay(40, 1, 5.0);
        var note = GhostNotes.From(replay)!;
        var story = GhostNotes.AsStoryNote(replay, note);
        Assert.Equal("Your own back", story.Title);
        Assert.Equal(note.Text, story.Text);
        Assert.Equal(replay.Floor, story.Floor);
        Assert.Equal("ghost-0", story.Id);
    }

    [Fact]
    public void TheSameReplayAlwaysWritesTheSameNote()
    {
        Assert.Equal(GhostNotes.From(Replay(50, 2, 7.25)), GhostNotes.From(Replay(50, 2, 7.25)));
    }

    [Fact]
    public void EveryNoteIsPlainAsciiAndWithinTheLimit()
    {
        var note = GhostNotes.From(Replay(10, 40, 9999.9))!;
        Assert.True(note.Text.Length <= GhostNotes.MaxLength);
        Assert.All(note.Text, c => Assert.InRange((int)c, 32, 126));
    }
}
