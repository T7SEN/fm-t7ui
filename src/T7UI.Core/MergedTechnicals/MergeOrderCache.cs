// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MergedTechnicals;

/// <summary>
/// The order worked out for a source signature (the counts of the Technical and Set Pieces
/// lists), so later binds of the same signature go straight to the ordered list without
/// showing the unmerged order again. The game gives every outfield player the same attributes
/// in the same order, so one order fits every player while the language stays the same; the
/// caller clears the cache when the language changes, and checks the rows after every bind.
/// Bounded: the cache starts again when full.
/// </summary>
public sealed class MergeOrderCache
{
    /// <summary>The most signatures kept at once.</summary>
    public const int MaxEntries = 8;

    private readonly Dictionary<long, int[]> _orders = new();

    /// <summary>The signatures held.</summary>
    public int Count => _orders.Count;

    /// <summary>The order for the signature, or false.</summary>
    public bool TryGet(int technical, int setPieces, out int[] order)
    {
        if (_orders.TryGetValue(Key(technical, setPieces), out int[]? found))
        {
            order = found;
            return true;
        }

        order = Array.Empty<int>();
        return false;
    }

    /// <summary>Keeps a copy of the first technical + setPieces entries; anything that is not a permutation is refused.</summary>
    public bool Set(int technical, int setPieces, int[] order)
    {
        int count = technical + setPieces;
        if (technical <= 0 || setPieces <= 0 || !AttributeOrder.IsPermutation(order, count))
        {
            return false;
        }

        if (_orders.Count >= MaxEntries && !_orders.ContainsKey(Key(technical, setPieces)))
        {
            _orders.Clear();
        }

        int[] copy = new int[count];
        Array.Copy(order, copy, count);
        _orders[Key(technical, setPieces)] = copy;
        return true;
    }

    /// <summary>Forgets every order, for example after the game's language changed.</summary>
    public void Clear()
    {
        _orders.Clear();
    }

    private static long Key(int technical, int setPieces)
    {
        return ((long)technical << 32) | (uint)setPieces;
    }
}
