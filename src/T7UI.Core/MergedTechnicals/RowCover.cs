// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MergedTechnicals;

/// <summary>What one realised element of a virtualised list is for the row check.</summary>
public enum RowSlot
{
    /// <summary>An item index in range seen for the first time: its name is read.</summary>
    Take,

    /// <summary>An index out of range (an extra or spare element): ignored.</summary>
    Extra,

    /// <summary>An index in range seen before: the rows are not settled yet.</summary>
    Duplicate,
}

/// <summary>
/// The rule for reading a list's rows (REQ-PLAYER-03): every item index 0 to count - 1 must be
/// realised exactly once; elements whose index is out of range, such as spare or extra
/// elements the virtualised list keeps, are ignored. Allocation free for the caller, which
/// classifies each element as it walks them and counts the ones taken.
/// </summary>
public static class RowCover
{
    /// <summary>The slot of an element with this index, for a list of <paramref name="count"/> items.</summary>
    public static RowSlot Classify(int index, int count, bool seen)
    {
        if (index < 0 || index >= count)
        {
            return RowSlot.Extra;
        }

        return seen ? RowSlot.Duplicate : RowSlot.Take;
    }

    /// <summary>True when the elements taken cover every item index.</summary>
    public static bool IsComplete(int taken, int count)
    {
        return count > 0 && taken == count;
    }

    /// <summary>True when the indices cover 0 to count - 1 exactly once each, ignoring out-of-range ones.</summary>
    public static bool IsCovered(IReadOnlyList<int> indices, int count)
    {
        ArgumentNullException.ThrowIfNull(indices);
        if (count <= 0)
        {
            return false;
        }

        bool[] seen = new bool[count];
        int taken = 0;
        for (int i = 0; i < indices.Count; i++)
        {
            int index = indices[i];
            switch (Classify(index, count, index >= 0 && index < count && seen[index]))
            {
                case RowSlot.Take:
                    seen[index] = true;
                    taken++;
                    break;
                case RowSlot.Duplicate:
                    return false;
                default:
                    break;
            }
        }

        return IsComplete(taken, count);
    }
}
