// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MergedTechnicals;

/// <summary>
/// The alphabetical order of the merged list (REQ-PLAYER-01, REQ-PLAYER-03): a stable
/// permutation over the displayed names with an injected comparer, so names the comparer calls
/// equal keep the game's order. Insertion sort over an index array the caller owns: no LINQ and
/// no allocation, for lists of a few dozen rows.
/// </summary>
public static class AttributeOrder
{
    /// <summary>
    /// Fills <paramref name="order"/> so that <c>keys[order[0]]</c>, <c>keys[order[1]]</c> and so
    /// on are in the comparer's order; ties keep their original order.
    /// </summary>
    public static void Fill(IReadOnlyList<string> keys, int count, IComparer<string> comparer, int[] order)
    {
        Check(keys, count, comparer);
        if (order is null || order.Length < count)
        {
            throw new ArgumentException("the order array is shorter than the count", nameof(order));
        }

        for (int i = 0; i < count; i++)
        {
            order[i] = i;
        }

        for (int i = 1; i < count; i++)
        {
            int current = order[i];
            string key = keys[current];
            int j = i - 1;
            while (j >= 0 && comparer.Compare(keys[order[j]], key) > 0)
            {
                order[j + 1] = order[j];
                j--;
            }

            order[j + 1] = current;
        }
    }

    /// <summary>True when the first <paramref name="count"/> keys are already in the comparer's order.</summary>
    public static bool IsOrdered(IReadOnlyList<string> keys, int count, IComparer<string> comparer)
    {
        Check(keys, count, comparer);
        for (int i = 1; i < count; i++)
        {
            if (comparer.Compare(keys[i - 1], keys[i]) > 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>True when the first <paramref name="count"/> entries hold each index from 0 to count - 1 once.</summary>
    public static bool IsPermutation(int[]? order, int count)
    {
        if (order is null || count < 0 || order.Length < count)
        {
            return false;
        }

        bool[] seen = new bool[count];
        for (int i = 0; i < count; i++)
        {
            int index = order[i];
            if (index < 0 || index >= count || seen[index])
            {
                return false;
            }

            seen[index] = true;
        }

        return true;
    }

    private static void Check(IReadOnlyList<string> keys, int count, IComparer<string> comparer)
    {
        ArgumentNullException.ThrowIfNull(keys);
        ArgumentNullException.ThrowIfNull(comparer);

        if (count < 0 || count > keys.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }
    }
}
