// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using UnityEngine.UIElements;

using Il2CppArrayList = Il2CppSystem.Collections.ArrayList;
using Il2CppCollection = Il2CppSystem.Collections.ICollection;
using Il2CppList = Il2CppSystem.Collections.IList;

namespace T7UI.Features.MergedTechnicals;

/// <summary>
/// The list operations of the merged-technicals feature: reading a list's binding path, the
/// counts and types of the game's item lists, building the merged list from the game's own item
/// objects, handing a list to the game's own SetList behind a re-entrancy flag, and hiding or
/// showing the Set Pieces container with an inline style T7UI clears again. Nothing here writes
/// game data: the items are the game's, only the list the Technical list shows changes. Main
/// thread only.
/// </summary>
internal static class MergedLists
{
    // The merged lists T7UI made most recently, so a list that still shows one is never taken
    // for the game's own list. The wrappers are held, not only their addresses: a wrapper keeps
    // its IL2CPP object alive through its GC handle (Il2CppInterop 1.5.3), so a remembered
    // address can never be reused by another object, such as the game's next attribute list.
    // The IL2CPP heap does not move objects, so the address read once stays the object's.
    private const int OursKept = 32;

    private static readonly Il2CppArrayList?[] OursHeld = new Il2CppArrayList?[OursKept];
    private static readonly IntPtr[] Ours = new IntPtr[OursKept];
    private static int s_oursNext;

    private static StyleEnum<DisplayStyle>? s_hidden;
    private static StyleEnum<DisplayStyle>? s_cleared;

    /// <summary>True while T7UI's own SetList call runs, so the patch body ignores it.</summary>
    internal static bool OwnCall { get; private set; }

    /// <summary>Makes the two styles once, at install, so a later call never meets them missing.</summary>
    internal static void Prepare()
    {
        s_hidden ??= new StyleEnum<DisplayStyle>(DisplayStyle.None);
        s_cleared ??= new StyleEnum<DisplayStyle>(StyleKeyword.Null);
    }

    /// <summary>The list's direct binding path, as the UI dumps read it, or null for any other binding kind.</summary>
    internal static string? PathOf(StreamedListView list)
    {
        BindingMethod<StreamedListView> method = list.m_binding;
        return method.Kind == BindingMethodKind.Direct ? method.Direct.Path.Path : null;
    }

    /// <summary>The number of items in one of the game's lists, -1 when there is no list.</summary>
    internal static int CountOf(Il2CppList? items)
    {
        return items is null ? -1 : items.Cast<Il2CppCollection>().Count;
    }

    /// <summary>The runtime type name of a game list, for the fact lines.</summary>
    internal static string TypeOf(Il2CppList? items)
    {
        return items is null ? "null" : items.Cast<Il2CppSystem.Object>().GetIl2CppType()?.FullName ?? "?";
    }

    /// <summary>The runtime type name of the first item, for the fact lines.</summary>
    internal static string ItemTypeOf(Il2CppList? items)
    {
        if (items is null || CountOf(items) <= 0)
        {
            return "none";
        }

        Il2CppSystem.Object? item = items[0];
        return item is null ? "null" : item.GetIl2CppType()?.FullName ?? "?";
    }

    /// <summary>
    /// One list of the game's items: the Technical items then the Set Pieces items, in the given
    /// order of those positions (null keeps them as they are).
    /// </summary>
    internal static Il2CppArrayList Build(Il2CppList technical, int technicalCount, Il2CppList setPieces, int setPiecesCount, int[]? order)
    {
        int count = technicalCount + setPiecesCount;
        Il2CppArrayList merged = new(count);
        for (int k = 0; k < count; k++)
        {
            int index = order is null ? k : order[k];
            Il2CppSystem.Object? item = index < technicalCount ? technical[index] : setPieces[index - technicalCount];
            _ = merged.Add(item);
        }

        Remember(merged);
        return merged;
    }

    /// <summary>True when the pointer is one of the merged lists T7UI made lately (and still holds).</summary>
    internal static bool IsOurs(IntPtr pointer)
    {
        if (pointer == IntPtr.Zero)
        {
            return false;
        }

        for (int i = 0; i < OursKept; i++)
        {
            if (Ours[i] == pointer)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Hands the list the items through the game's own SetList; the patch body ignores this call.</summary>
    internal static void SetList(StreamedObjectList list, Il2CppList items)
    {
        OwnCall = true;
        try
        {
            list.SetList(items);
        }
        finally
        {
            OwnCall = false;
        }
    }

    /// <summary>Hands the list a merged list T7UI built.</summary>
    internal static void SetMerged(StreamedObjectList list, Il2CppArrayList merged)
    {
        SetList(list, merged.Cast<Il2CppList>());
    }

    /// <summary>Hides the Set Pieces container (heading, divider and list) with an inline style.</summary>
    internal static void Hide(VisualElement container)
    {
        container.style.display = s_hidden ??= new StyleEnum<DisplayStyle>(DisplayStyle.None);
    }

    /// <summary>Clears T7UI's inline style, so the container takes the game's own look again.</summary>
    internal static void Show(VisualElement container)
    {
        container.style.display = s_cleared ??= new StyleEnum<DisplayStyle>(StyleKeyword.Null);
    }

    private static void Remember(Il2CppArrayList merged)
    {
        OursHeld[s_oursNext] = merged;
        Ours[s_oursNext] = merged.Pointer;
        s_oursNext = (s_oursNext + 1) % OursKept;
    }
}
