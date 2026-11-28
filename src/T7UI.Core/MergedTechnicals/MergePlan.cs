// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MergedTechnicals;

/// <summary>Where a pair is in its merge.</summary>
public enum MergeStep
{
    /// <summary>Waiting for the game's two lists to show their names, to work out the order.</summary>
    Waiting,

    /// <summary>T7UI gave the Technical list the merged items; waiting for its rows to show them in order.</summary>
    Merged,

    /// <summary>The merged list showed in order on screen.</summary>
    Shown,

    /// <summary>
    /// Left as the game shows it, with a reason, for as long as the pair is on screen; a pair the
    /// loop guard stopped may start again with a fresh plan after a quiet spell (MergeLoopGuard).
    /// </summary>
    GivenUp,
}

/// <summary>What the caller does next for a pair.</summary>
public enum MergeAction
{
    /// <summary>Nothing this frame.</summary>
    None,

    /// <summary>Give the Technical list the merged items in the known order and hide the Set Pieces container.</summary>
    Merge,

    /// <summary>Work the order out again from the merged rows' names and give the list the items in that order once.</summary>
    Reorder,

    /// <summary>The merged list shows in order: the feature has applied (MarkOk).</summary>
    Confirm,

    /// <summary>Give the game's two lists back exactly as the game showed them.</summary>
    Restore,
}

/// <summary>
/// The per-pair state machine of the merged-technicals feature (REQ-PLAYER-01 to
/// REQ-PLAYER-03, rule A11). Pure: the caller reads the rows and passes what it saw, with the
/// time in seconds. Names count as shown only when every row has one and the same names show in
/// two polls in a row, so a recycled row still holding an earlier name is not taken for the new
/// one. Every wait is bounded (about ten seconds, as D-050): a pair whose rows never show is
/// given back to the game with a reason. The order is corrected at most once per bind.
/// </summary>
public sealed class MergePlan
{
    /// <summary>The longest wait for rows to show their names.</summary>
    public const float WaitSeconds = 10f;

    /// <summary>Polls in a row that must show the same names.</summary>
    public const int StablePolls = 2;

    /// <summary>The reason when the game's rows never all showed a name.</summary>
    public const string NamesReason = "the game's rows did not all show a name within ten seconds";

    /// <summary>The reason when the merged list's rows never all showed.</summary>
    public const string RowsReason = "the merged list did not show every row within ten seconds";

    /// <summary>The reason when the order was still wrong after one correction.</summary>
    public const string OrderReason = "the rows were still out of order after one correction";

    private float _deadline;
    private int _stable;

    /// <summary>Where the pair is.</summary>
    public MergeStep Step { get; private set; } = MergeStep.Waiting;

    /// <summary>True once the order was corrected in this bind.</summary>
    public bool Corrected { get; private set; }

    /// <summary>Why the pair was given up, else null.</summary>
    public string? Reason { get; private set; }

    /// <summary>
    /// True when the pair stays given up for as long as it is on screen; false when the next bind
    /// may try again (the game's rows were only slow to show their names).
    /// </summary>
    public bool Final { get; private set; }

    /// <summary>
    /// The game gave either list new data, or T7UI found the pair on screen: start again. With a
    /// known order the merge is due at once; otherwise the pair waits for the game's names. A pair
    /// given up for good stays given up.
    /// </summary>
    public MergeAction OnBound(bool orderKnown, float now)
    {
        if (Step == MergeStep.GivenUp && Final)
        {
            return MergeAction.None;
        }

        Corrected = false;
        Reason = null;
        Final = false;
        Restart(now);
        if (orderKnown)
        {
            Step = MergeStep.Merged;
            return MergeAction.Merge;
        }

        Step = MergeStep.Waiting;
        return MergeAction.None;
    }

    /// <summary>A poll of the game's two lists while waiting: all names shown, and the same names as the last poll.</summary>
    public MergeAction OnSourceRows(bool allShown, bool sameAsLast, float now)
    {
        if (Step != MergeStep.Waiting)
        {
            return MergeAction.None;
        }

        if (IsStable(allShown, sameAsLast))
        {
            Step = MergeStep.Merged;
            Restart(now);
            return MergeAction.Merge;
        }

        return now > _deadline ? GiveUp(NamesReason, final: false) : MergeAction.None;
    }

    /// <summary>A poll of the merged list: all rows shown, the same names as the last poll, and in order.</summary>
    public MergeAction OnMergedRows(bool allShown, bool sameAsLast, bool ordered, float now)
    {
        if (Step != MergeStep.Merged)
        {
            return MergeAction.None;
        }

        if (IsStable(allShown, sameAsLast))
        {
            if (ordered)
            {
                Step = MergeStep.Shown;
                return MergeAction.Confirm;
            }

            if (!Corrected)
            {
                Corrected = true;
                Restart(now);
                return MergeAction.Reorder;
            }

            return GiveUp(OrderReason);
        }

        return now > _deadline ? GiveUp(RowsReason) : MergeAction.None;
    }

    /// <summary>
    /// Gives the pair up with a reason; the caller gives the game's lists back. Final unless the
    /// caller says the next bind may try again.
    /// </summary>
    public MergeAction GiveUp(string reason, bool final = true)
    {
        Step = MergeStep.GivenUp;
        Reason = reason;
        Final = final;
        return MergeAction.Restore;
    }

    private void Restart(float now)
    {
        _stable = 0;
        _deadline = now + WaitSeconds;
    }

    private bool IsStable(bool allShown, bool sameAsLast)
    {
        if (!allShown)
        {
            _stable = 0;
            return false;
        }

        _stable = sameAsLast && _stable > 0 ? _stable + 1 : 1;
        return _stable >= StablePolls;
    }
}
