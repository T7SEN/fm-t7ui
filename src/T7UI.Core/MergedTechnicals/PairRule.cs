// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MergedTechnicals;

/// <summary>The result of looking for a list's partner among its container's siblings.</summary>
public enum PairSearch
{
    /// <summary>Exactly one partner container.</summary>
    Found,

    /// <summary>No sibling container holds the partner list, as in the recruitment carousel, where Set Pieces sits in another column.</summary>
    NoPartner,

    /// <summary>More than one sibling container holds a partner list; T7UI cannot tell which belongs to this list.</summary>
    Ambiguous,
}

/// <summary>
/// The sibling-pair rule over plain data (REQ-PLAYER-02). In every template where the two
/// lists sit in one column, the Technical list and the Set Pieces list each sit directly in
/// their own heading container (heading, divider, list), and the two containers are siblings
/// under one parent, Technical first. The caller describes the parent's children: for each
/// child container, the binding path of the one list directly inside it, or null when it holds
/// no list or more than one.
/// </summary>
public static class PairRule
{
    /// <summary>
    /// Finds the partner of the list with <paramref name="ownPath"/>, whose container is child
    /// <paramref name="ownIndex"/>: for a Technical list a later sibling holding the Set Pieces
    /// list of the same object, for a Set Pieces list an earlier sibling holding the Technical
    /// list. <paramref name="partnerIndex"/> is the partner's child index when found, else -1.
    /// </summary>
    public static PairSearch FindPartner(string? ownPath, int ownIndex, IReadOnlyList<string?> siblingPaths, int count, out int partnerIndex)
    {
        partnerIndex = -1;
        ListRole role = MergePaths.RoleOf(ownPath);
        if (role == ListRole.None || siblingPaths is null || ownIndex < 0 || count > siblingPaths.Count || ownIndex >= count)
        {
            return PairSearch.NoPartner;
        }

        int found = 0;
        int first = role == ListRole.Technical ? ownIndex + 1 : 0;
        int end = role == ListRole.Technical ? count : ownIndex;
        for (int i = first; i < end; i++)
        {
            bool pair = role == ListRole.Technical
                ? MergePaths.IsPair(ownPath, siblingPaths[i])
                : MergePaths.IsPair(siblingPaths[i], ownPath);
            if (pair)
            {
                found++;
                partnerIndex = i;
            }
        }

        if (found == 1)
        {
            return PairSearch.Found;
        }

        partnerIndex = -1;
        return found == 0 ? PairSearch.NoPartner : PairSearch.Ambiguous;
    }
}
