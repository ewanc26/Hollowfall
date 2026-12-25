using Hollowfall.Core.Combat;

namespace Hollowfall.Core.Story;

/// <summary>
/// The Hollow's terms, written as ledger entries: each pact is a loan, its boon the credit and its burden the interest. One entry
/// per pact, plain English lore like the notes, not interface text. The switch covers every pact, and the tests fail if one is
/// missing. Every entry is two to four sentences of plain ASCII under <see cref="MaxLength"/>, checked by the tests.
/// </summary>
public static class PactLedger
{
    /// <summary>Longest entry, the same limit as the other lore notes.</summary>
    public const int MaxLength = 300;

    /// <summary>A taken pact's entry as a note the journal can list, under the title the interface gives the pact.</summary>
    public static StoryNote AsStoryNote(PactKind pact, string title) => new($"{IdPrefix}{pact}", 0, 0, title, Entry(pact));

    /// <summary>The heading the journal lists entries under, in English like the other lore.</summary>
    public const string Heading = "The Hollow's ledger";

    /// <summary>Whether a journal note is a ledger entry rather than a note read in the dungeon.</summary>
    public static bool IsEntry(StoryNote note) => note.Id.StartsWith(IdPrefix, StringComparison.Ordinal);

    private const string IdPrefix = "ledger-";

    public static string Entry(PactKind pact) => pact switch
    {
        PactKind.Bloodsworn =>
            "Lent: twenty more health from each parry, and the parry window's cooldown given back. Interest: hard damage takes half of the blow, up from thirty-five in a hundred. The Hollow keeps the tally and does not read it out.",
        PactKind.HollowHeart =>
            "Lent: blood heals one and a half times over. Interest: the ceiling of your health is thirty lower, and you were never told what it was before. Pay it back in the usual coin.",
        PactKind.Gravedigger =>
            "Lent: slam shockwaves reach a block and a half further, and a floor breaks at one blow. Interest: your style goes stale a fifth faster. A debt you took on the floor's own terms.",
        PactKind.Showman =>
            "Lent: every style point counts a quarter higher. Interest: weapons go stale two fifths faster, so the crowd sees you tire first. The Hollow watches the crowd, and so does the Hollow's ledger.",
        PactKind.TwinGate =>
            "Lent: a third opening, so the newest rotates in and the oldest rotates out. Interest: each new opening costs five health below Brutal. The Wardens counted this debt too, and wrote it down as a warning.",
        PactKind.OpenHand =>
            "Lent: a moment of extra speed when you leave a gate. Interest: the revolver hits a quarter softer. Nobody is told what the hand was open for, only that it was.",
        _ => throw new ArgumentOutOfRangeException(nameof(pact), pact, "every pact has a ledger entry"),
    };
}
