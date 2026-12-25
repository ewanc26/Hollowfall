using Hollowfall.Core.Combat;
using Hollowfall.Core.Story;

namespace Hollowfall.Tests;

public class PactLedgerTests
{
    [Fact]
    public void EveryPactHasAnEntry()
    {
        foreach (var pact in Enum.GetValues<PactKind>())
            Assert.False(string.IsNullOrWhiteSpace(PactLedger.Entry(pact)), pact.ToString());
    }

    [Fact]
    public void EveryEntryIsPlainAsciiWithinTheLimitAndTwoToFourSentences()
    {
        foreach (var pact in Enum.GetValues<PactKind>())
        {
            string text = PactLedger.Entry(pact);
            Assert.True(text.Length <= PactLedger.MaxLength, $"{pact} is {text.Length} characters");
            Assert.All(text, c => Assert.InRange((int)c, 32, 126));
            int sentences = text.Count(c => c == '.');
            Assert.InRange(sentences, 2, 4);
        }
    }

    [Fact]
    public void EveryEntryStatesItsLoanAndItsInterest()
    {
        foreach (var pact in Enum.GetValues<PactKind>())
        {
            string text = PactLedger.Entry(pact);
            Assert.StartsWith("Lent:", text);
            Assert.Contains("Interest:", text);
        }
    }

    [Fact]
    public void TheEntriesAreTheSameEveryTime()
    {
        foreach (var pact in Enum.GetValues<PactKind>())
            Assert.Equal(PactLedger.Entry(pact), PactLedger.Entry(pact));
    }

    [Fact]
    public void AnEntryReadsAsAJournalNote()
    {
        var note = PactLedger.AsStoryNote(PactKind.Showman, "Showman");
        Assert.Equal("ledger-Showman", note.Id);
        Assert.Equal("Showman", note.Title);
        Assert.Equal(PactLedger.Entry(PactKind.Showman), note.Text);
    }
}
