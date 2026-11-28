// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.MergedTechnicals;

using UnityEngine.UIElements;

using Il2CppList = Il2CppSystem.Collections.IList;
using Screen = T7UI.Core.Settings.Screen;

namespace T7UI.Features.MergedTechnicals;

/// <summary>
/// One template instance's Technical and Set Pieces lists while they are on screen: the two
/// lists, the Set Pieces container T7UI hides, the game's own item lists (given back on
/// removal), what T7UI changed, and the pair's state machine. Forgotten when its lists leave the
/// panel (REQ-CORE-08). Main thread only.
/// </summary>
internal sealed class MergedPair
{
    /// <summary>The most rows a merged list may have; the game's two lists hold 10 and 4 on 27.1.1.</summary>
    internal const int MaxRows = 64;

    internal MergedPair(StreamedObjectList technical, StreamedObjectList setPieces, VisualElement container, string place, Screen screen)
    {
        Technical = technical;
        SetPieces = setPieces;
        Container = container;
        Place = place;
        Screen = screen;
        TechnicalPointer = technical.Pointer;
        SetPiecesPointer = setPieces.Pointer;
    }

    internal StreamedObjectList Technical { get; }

    internal StreamedObjectList SetPieces { get; }

    /// <summary>The Set Pieces heading container: heading, divider and list.</summary>
    internal VisualElement Container { get; }

    /// <summary>Where the pair sits, for log lines only.</summary>
    internal string Place { get; }

    /// <summary>The screen switch that gates the pair (PlayerProfile or PlayerTooltip), read once from its host when it was accepted.</summary>
    internal Screen Screen { get; }

    internal IntPtr TechnicalPointer { get; }

    internal IntPtr SetPiecesPointer { get; }

    /// <summary>The game's own Technical items, given back on removal.</summary>
    internal Il2CppList? TechnicalItems { get; set; }

    /// <summary>The game's own Set Pieces items.</summary>
    internal Il2CppList? SetPiecesItems { get; set; }

    internal int TechnicalCount { get; set; }

    internal int SetPiecesCount { get; set; }

    internal int Count => TechnicalCount + SetPiecesCount;

    /// <summary>True while the Technical list shows a merged list T7UI gave it.</summary>
    internal bool HoldsMerged { get; set; }

    /// <summary>True while T7UI's inline style hides the Set Pieces container.</summary>
    internal bool Hidden { get; set; }

    /// <summary>True when the game gave either list items since the last frame step.</summary>
    internal bool Bound { get; set; }

    /// <summary>True when one of those binds brought items the list did not already have.</summary>
    internal bool NewData { get; set; }

    /// <summary>True when the game handed the Technical list a merged list of T7UI's since the last frame step.</summary>
    internal bool OursBack { get; set; }

    /// <summary>True when either list left the panel since the last frame step.</summary>
    internal bool Detached { get; set; }

    /// <summary>True when both item lists have items, so the pair can be merged.</summary>
    internal bool Ready { get; set; }

    /// <summary>True when the current merge used an order remembered from an earlier pair.</summary>
    internal bool RememberedOrder { get; set; }

    /// <summary>The Technical list's item count once the merge showed, to see a change the game makes without SetList; -1 until then.</summary>
    internal int ShownItemCount { get; set; } = -1;

    /// <summary>When the merge last showed in order (realtime seconds).</summary>
    internal float ShownAt { get; set; }

    /// <summary>The key of the game's Technical items, with the first and last items held.</summary>
    internal ItemsMark TechnicalMark { get; } = new();

    /// <summary>The key of the game's Set Pieces items.</summary>
    internal ItemsMark SetPiecesMark { get; } = new();

    /// <summary>
    /// The Technical list's SourceData right after T7UI's last SetList, when it is not the game's
    /// own list (the merged list itself, or the list's own copy of it), held so its address stays its own.
    /// </summary>
    internal Il2CppList? MergedSource { get; private set; }

    internal IntPtr MergedSourcePointer { get; private set; }

    /// <summary>The Set Pieces list's SourceData at the last merge, held, to see the game change it without SetList.</summary>
    internal Il2CppList? SetPiecesSource { get; private set; }

    internal IntPtr SetPiecesSourcePointer { get; private set; }

    /// <summary>The loop guard, for as long as the pair is on screen (one panel visit).</summary>
    internal MergeLoopGuard Loop { get; } = new();

    internal MergePlan Plan { get; private set; } = new();

    /// <summary>The order of the merged list over the positions Technical first, then Set Pieces.</summary>
    internal int[] Order { get; } = new int[MaxRows];

    /// <summary>The names the last poll read.</summary>
    internal string[] Names { get; } = new string[MaxRows];

    /// <summary>The names the poll before read.</summary>
    internal string[] Last { get; } = new string[MaxRows];

    /// <summary>Names by position (Technical first, then Set Pieces), for working out an order.</summary>
    internal string[] ByPosition { get; } = new string[MaxRows];

    /// <summary>Keeps what the Technical list showed right after T7UI's SetList (null for the game's own list).</summary>
    internal void SetMergedSource(Il2CppList? source)
    {
        MergedSource = source;
        MergedSourcePointer = source is null ? IntPtr.Zero : source.Pointer;
    }

    /// <summary>Keeps the Set Pieces list's SourceData at a merge.</summary>
    internal void SetSetPiecesSource(Il2CppList? source)
    {
        SetPiecesSource = source;
        SetPiecesSourcePointer = source is null ? IntPtr.Zero : source.Pointer;
    }

    /// <summary>A fresh state machine, for a pair whose lists lost their items or that tries again after a loop stop.</summary>
    internal void ResetPlan()
    {
        Plan = new MergePlan();
    }

    /// <summary>
    /// Compares this poll's names with the last poll's and keeps them for the next; true when
    /// the same names showed in the same places.
    /// </summary>
    internal bool SameAsLast(int count)
    {
        bool same = true;
        for (int i = 0; i < count; i++)
        {
            if (!string.Equals(Names[i], Last[i], StringComparison.Ordinal))
            {
                same = false;
            }

            Last[i] = Names[i];
        }

        return same;
    }

    /// <summary>Forgets the names of earlier polls, after the list was given new items.</summary>
    internal void ClearLast()
    {
        Array.Clear(Last, 0, Last.Length);
    }
}
