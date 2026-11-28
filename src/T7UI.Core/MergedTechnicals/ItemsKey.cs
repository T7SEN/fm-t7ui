// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MergedTechnicals;

/// <summary>
/// What tells two of the game's item lists apart cheaply (REQ-PLAYER-01): the item count and the
/// addresses of the first and last items (for items that are values, which have no lasting
/// address, the list's own address and 0). The caller keeps the objects alive while it holds a key,
/// so an address cannot be reused by another object in the meantime. A key that was never taken
/// matches nothing, itself included, so an unknown list always counts as new data.
/// </summary>
public readonly struct ItemsKey
{
    /// <summary>The key of a list that was never read.</summary>
    public static readonly ItemsKey None = new(-1, 0, 0);

    public ItemsKey(int count, long first, long last)
    {
        Count = count;
        First = first;
        Last = last;
    }

    /// <summary>The item count, -1 when there is no list.</summary>
    public int Count { get; }

    /// <summary>The first item's address, 0 for none.</summary>
    public long First { get; }

    /// <summary>The last item's address, 0 for none.</summary>
    public long Last { get; }

    /// <summary>True when both keys come from a list and show the same count, first item and last item.</summary>
    public bool SameItems(ItemsKey other)
    {
        return Count >= 0 && Count == other.Count && First == other.First && Last == other.Last;
    }
}
