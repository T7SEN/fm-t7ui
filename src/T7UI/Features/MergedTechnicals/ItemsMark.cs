// SPDX-License-Identifier: GPL-3.0-only
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;

using T7UI.Core.MergedTechnicals;

using Il2CppList = Il2CppSystem.Collections.IList;

namespace T7UI.Features.MergedTechnicals;

/// <summary>
/// The key of one of the game's item lists (its count and its first and last items, ItemsKey),
/// with the first and last items held: an interop wrapper keeps its IL2CPP object alive through
/// its own GC handle until the wrapper is collected, so an address in the key cannot be reused by
/// another object while the mark holds it. Items that are values (boxed afresh on every read, so
/// their addresses tell nothing) are marked by the list itself and its count instead. The item
/// wrappers come from the interop's pool while the mark holds them, so a read of unchanged items
/// allocates nothing. Read only at a bind, a merge and the 15-frame change check, never per row
/// or per frame. Main thread only.
/// </summary>
internal sealed class ItemsMark
{
    private Il2CppObjectBase? _first;
    private Il2CppObjectBase? _last;

    internal ItemsKey Key { get; private set; } = ItemsKey.None;

    /// <summary>True when the list holds the same items as the mark; reads the list, keeps the mark.</summary>
    internal bool Matches(Il2CppList? items)
    {
        return Key.SameItems(KeyOf(items, out _, out _));
    }

    /// <summary>Takes the list's key and holds its first and last items.</summary>
    internal void Take(Il2CppList? items)
    {
        Key = KeyOf(items, out _first, out _last);
    }

    /// <summary>Takes the list's key; true when it differs from the mark held before (new data).</summary>
    internal bool TakeIfChanged(Il2CppList? items)
    {
        ItemsKey key = KeyOf(items, out Il2CppObjectBase? first, out Il2CppObjectBase? last);
        if (Key.SameItems(key))
        {
            return false;
        }

        Key = key;
        _first = first;
        _last = last;
        return true;
    }

    private static ItemsKey KeyOf(Il2CppList? items, out Il2CppObjectBase? first, out Il2CppObjectBase? last)
    {
        first = null;
        last = null;
        int count = MergedLists.CountOf(items);
        if (count < 0)
        {
            return ItemsKey.None;
        }

        if (count > 0)
        {
            Il2CppSystem.Object? item = items![0];
            if (item is not null && IL2CPP.il2cpp_class_is_valuetype(item.ObjectClass))
            {
                first = items;
                return new ItemsKey(count, AddressOf(items), 0L);
            }

            first = item;
            last = items[count - 1];
        }

        return new ItemsKey(count, AddressOf(first), AddressOf(last));
    }

    private static long AddressOf(Il2CppObjectBase? item)
    {
        return item is null ? 0L : item.Pointer.ToInt64();
    }
}
