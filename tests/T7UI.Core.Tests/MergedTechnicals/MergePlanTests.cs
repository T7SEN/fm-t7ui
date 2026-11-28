// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.MergedTechnicals;

using Xunit;

namespace T7UI.Core.Tests.MergedTechnicals;

public sealed class MergePlanTests
{
    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void WithoutAnOrderThePlanWaitsForStableNamesThenMerges()
    {
        MergePlan plan = new();

        Assert.Equal(MergeAction.None, plan.OnBound(orderKnown: false, now: 0f));
        Assert.Equal(MergeStep.Waiting, plan.Step);
        Assert.Equal(MergeAction.None, plan.OnSourceRows(allShown: false, sameAsLast: false, now: 0.1f));
        Assert.Equal(MergeAction.None, plan.OnSourceRows(allShown: true, sameAsLast: false, now: 0.2f));
        Assert.Equal(MergeAction.Merge, plan.OnSourceRows(allShown: true, sameAsLast: true, now: 0.3f));
        Assert.Equal(MergeStep.Merged, plan.Step);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void NamesThatChangeBetweenPollsAreNotStable()
    {
        MergePlan plan = new();
        _ = plan.OnBound(false, 0f);

        Assert.Equal(MergeAction.None, plan.OnSourceRows(true, false, 0.1f));
        Assert.Equal(MergeAction.None, plan.OnSourceRows(true, false, 0.2f));
        Assert.Equal(MergeAction.None, plan.OnSourceRows(false, true, 0.3f));
        Assert.Equal(MergeAction.None, plan.OnSourceRows(true, true, 0.4f));
        Assert.Equal(MergeAction.Merge, plan.OnSourceRows(true, true, 0.5f));
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void AKnownOrderMergesAtOnceAndAnOrderedListConfirms()
    {
        MergePlan plan = new();

        Assert.Equal(MergeAction.Merge, plan.OnBound(orderKnown: true, now: 0f));
        Assert.Equal(MergeAction.None, plan.OnMergedRows(true, false, true, 0.1f));
        Assert.Equal(MergeAction.Confirm, plan.OnMergedRows(true, true, true, 0.2f));
        Assert.Equal(MergeStep.Shown, plan.Step);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-03")]
    public void AWrongOrderIsCorrectedOnceThenGivenUp()
    {
        MergePlan plan = new();
        _ = plan.OnBound(true, 0f);
        _ = plan.OnMergedRows(true, false, false, 0.1f);

        Assert.Equal(MergeAction.Reorder, plan.OnMergedRows(true, true, false, 0.2f));
        Assert.True(plan.Corrected);
        Assert.Equal(MergeStep.Merged, plan.Step);
        _ = plan.OnMergedRows(true, false, false, 0.3f);
        Assert.Equal(MergeAction.Restore, plan.OnMergedRows(true, true, false, 0.4f));
        Assert.Equal(MergeStep.GivenUp, plan.Step);
        Assert.Equal(MergePlan.OrderReason, plan.Reason);
        Assert.True(plan.Final);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void RowsThatNeverShowAreGivenBackAfterTheWait()
    {
        MergePlan plan = new();
        _ = plan.OnBound(true, 0f);

        Assert.Equal(MergeAction.None, plan.OnMergedRows(false, false, false, MergePlan.WaitSeconds - 0.1f));
        Assert.Equal(MergeAction.Restore, plan.OnMergedRows(false, false, false, MergePlan.WaitSeconds + 0.1f));
        Assert.Equal(MergePlan.RowsReason, plan.Reason);
        Assert.Equal(MergeAction.None, plan.OnBound(true, 20f));
        Assert.Equal(MergeStep.GivenUp, plan.Step);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void SlowNamesGiveUpOnlyUntilTheNextBind()
    {
        MergePlan plan = new();
        _ = plan.OnBound(false, 0f);

        Assert.Equal(MergeAction.Restore, plan.OnSourceRows(false, false, MergePlan.WaitSeconds + 1f));
        Assert.Equal(MergePlan.NamesReason, plan.Reason);
        Assert.False(plan.Final);
        Assert.Equal(MergeAction.Merge, plan.OnBound(true, 20f));
        Assert.Equal(MergeStep.Merged, plan.Step);
        Assert.Null(plan.Reason);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void ANewBindStartsAgainAndClearsTheCorrection()
    {
        MergePlan plan = new();
        _ = plan.OnBound(true, 0f);
        _ = plan.OnMergedRows(true, false, false, 0.1f);
        _ = plan.OnMergedRows(true, true, false, 0.2f);
        Assert.True(plan.Corrected);

        Assert.Equal(MergeAction.Merge, plan.OnBound(true, 1f));
        Assert.False(plan.Corrected);
    }

    [Fact]
    [Trait("req", "REQ-PLAYER-01")]
    public void PollsOutOfTheirStepDoNothing()
    {
        MergePlan plan = new();
        _ = plan.OnBound(false, 0f);

        Assert.Equal(MergeAction.None, plan.OnMergedRows(true, true, true, 0.1f));
        _ = plan.OnBound(true, 1f);
        Assert.Equal(MergeAction.None, plan.OnSourceRows(true, true, 1.1f));
    }

    [Fact]
    [Trait("req", "REQ-CORE-05")]
    public void TheCallerCanGiveUpForGood()
    {
        MergePlan plan = new();

        Assert.Equal(MergeAction.Restore, plan.GiveUp("the game itself hides the Set Pieces list here"));
        Assert.Equal(MergeStep.GivenUp, plan.Step);
        Assert.True(plan.Final);
        Assert.Equal(MergeAction.None, plan.OnBound(true, 1f));
    }
}
