using Hollowfall.Core.Combat;
using Hollowfall.Core.Replay;

namespace Hollowfall.Tests;

public class GhostNoteTests
{
    private static RunReplay Replay(int frameCount, int respawns, double seconds, int version = RunReplay.SimVersion)
    {
        var frames = new List<ReplayFrame>();
        for (int t = 0; t < frameCount; t++)
            frames.Add(new ReplayFrame(2048 + t, 1024, -4096, 0, 1659, 0, 0, 0, 32767, 0, t == frameCount - 1 ? respawns : 0));
        return new RunReplay("ghost", 0, 0, 0, 3599, new FloorRecord(OverallGrade.B, 9, seconds), frames, version);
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
