// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MergedTechnicals;

using Xunit;

namespace T7UI.Core.Tests.MergedTechnicals;

public sealed class PairRuleTests
{
    private const string Technical = "Person.AttributesTechnical";
    private const string SetPieces = "Person.AttributesSetPieces";

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void TheProfileColumnPairsTechnicalWithTheNextContainer()
    {
        // #Frame: #Technical, #Setpieces (the profile dump).
        string?[] siblings = { Technical, SetPieces };

        PairSearch search = PairRule.FindPartner(Technical, 0, siblings, 2, out int partner);

        Assert.Equal(PairSearch.Found, search);
        Assert.Equal(1, partner);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-02")]
    public void ASetPiecesListFindsTheTechnicalContainerBeforeIt()
    {
        string?[] siblings = { "player.AttributesTechnical", "player.AttributesSetPieces" };

        PairSearch search = PairRule.FindPartner("player.AttributesSetPieces", 1, siblings, 2, out int partner);

        Assert.Equal(PairSearch.Found, search);
        Assert.Equal(0, partner);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-02")]
    public void ContainersWithoutAListOrWithOtherListsAreSkipped()
    {
        string?[] siblings = { null, Technical, "Person.AttributesMental", SetPieces, null };

        Assert.Equal(PairSearch.Found, PairRule.FindPartner(Technical, 1, siblings, 5, out int partner));
        Assert.Equal(3, partner);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-02")]
    public void TheCarouselColumnHasNoPartner()
    {
        // #NonGK: the heading row, then the Technical list's own container; Set Pieces is in another column.
        string?[] siblings = { null, "SelectedPerson.AttributesTechnical" };

        PairSearch search = PairRule.FindPartner("SelectedPerson.AttributesTechnical", 1, siblings, 2, out int partner);

        Assert.Equal(PairSearch.NoPartner, search);
        Assert.Equal(-1, partner);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-02")]
    public void SetPiecesBeforeTechnicalIsNoPair()
    {
        string?[] siblings = { SetPieces, Technical };

        Assert.Equal(PairSearch.NoPartner, PairRule.FindPartner(Technical, 1, siblings, 2, out _));
        Assert.Equal(PairSearch.NoPartner, PairRule.FindPartner(SetPieces, 0, siblings, 2, out _));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-02")]
    public void APartnerOfAnotherObjectIsNoPair()
    {
        string?[] siblings = { Technical, "player.AttributesSetPieces" };

        Assert.Equal(PairSearch.NoPartner, PairRule.FindPartner(Technical, 0, siblings, 2, out _));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-02")]
    public void TwoPartnersAreAmbiguous()
    {
        string?[] siblings = { Technical, SetPieces, SetPieces };

        PairSearch search = PairRule.FindPartner(Technical, 0, siblings, 3, out int partner);

        Assert.Equal(PairSearch.Ambiguous, search);
        Assert.Equal(-1, partner);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void GoalkeeperListsNeverPair()
    {
        string?[] siblings = { "Person.AttributesGoalkeeping", "Person.AttributesTechnicalGoalkeeping" };

        Assert.Equal(PairSearch.NoPartner, PairRule.FindPartner("Person.AttributesTechnicalGoalkeeping", 1, siblings, 2, out _));
        Assert.Equal(PairSearch.NoPartner, PairRule.FindPartner("Person.AttributesGoalkeeping", 0, siblings, 2, out _));
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void BadArgumentsFindNothing()
    {
        string?[] siblings = { Technical, SetPieces };

        Assert.Equal(PairSearch.NoPartner, PairRule.FindPartner(Technical, -1, siblings, 2, out _));
        Assert.Equal(PairSearch.NoPartner, PairRule.FindPartner(Technical, 2, siblings, 2, out _));
        Assert.Equal(PairSearch.NoPartner, PairRule.FindPartner(Technical, 0, siblings, 3, out _));
        Assert.Equal(PairSearch.NoPartner, PairRule.FindPartner(null, 0, siblings, 2, out _));
    }

    [Fact]
    [Trait("req", "REQ-PERF-01")]
    public void OnlyTheFirstCountEntriesAreRead()
    {
        // A reused array may hold stale entries past the count.
        string?[] siblings = { Technical, null, SetPieces };

        Assert.Equal(PairSearch.NoPartner, PairRule.FindPartner(Technical, 0, siblings, 2, out _));
    }
}
