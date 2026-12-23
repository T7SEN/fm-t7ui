// SPDX-License-Identifier: GPL-3.0-only
using Il2CppInterop.Runtime;

using SI.Bindable;

using T7UI.Core;
using T7UI.Core.MatchTiles;
using T7UI.Settings;

using UnityEngine.UIElements;

namespace T7UI.Features.MatchTiles;

/// <summary>
/// The squad bar lists T7UI follows and the texts it added to their tiles (REQ-MATCH-01). A list
/// is recognised once by its list binding and kept while it is on screen; every other object list
/// is remembered by pointer only, so later calls for it return after one lookup (REQ-PERF-01). A
/// tile gets its text when the list makes it ready or binds it, or when a walk finds it; a tile
/// whose content is not there yet is looked at again at each frame step for about ten seconds
/// (D-050). A list that leaves the screen has its texts taken out at the next frame step and is
/// let go, so no element of a closed screen is kept (REQ-CORE-08); a row the list stops showing
/// while it stays on screen has its text taken out at the periodic check. Main thread only.
/// </summary>
internal static class MatchTileLists
{
    // Object lists remembered as "not a squad bar list" by pointer; the cache is emptied when full.
    private const int KnownLimit = 512;
    private const int MaxPending = 128;
    private const int MaxBindQueue = 128;
    private const int MaxWalkNodes = 8192;

    // Rows whose tile already has a linked text, by the row element's pointer; emptied when full.
    private const int RowsLimit = 256;

    // Tiles remembered per reason between two reports of the reasons tiles kept the game's look.
    private const int LeftKeyLimit = 256;

    private static readonly Dictionary<IntPtr, bool> Known = new();
    private static readonly Dictionary<IntPtr, MatchListState> Lists = new();
    private static readonly Dictionary<IntPtr, MatchTileLink> Links = new();
    private static readonly Dictionary<IntPtr, IntPtr> Rows = new();
    private static readonly List<PendingRow> PendingRows = new();

    // Moves only while a tile waits (InsertPending).
    private static float s_pendingClock;
    private static readonly List<MatchTileLink> BindQueue = new();
    private static readonly List<MatchTileLink> SoonQueue = new(MatchTileRules.SoonLimit);
    private static readonly List<IntPtr> LeftLists = new();
    private static readonly List<IntPtr> WalkQueue = new();
    private static readonly List<IntPtr> Scratch = new();
    private static readonly List<MatchTileLink> LinkScratch = new();
    private static readonly List<MatchListState> StateScratch = new();
    private static readonly List<VisualElement> Stack = new();
    private static readonly List<int> Depths = new();
    private static readonly bool[] ListLogged = new bool[3];
    private static readonly MatchTileLeftCounts LeftCounts = new(LeftKeyLimit);

    private static bool s_iconPathLogged;
    private static bool s_boundLogged;
    private static bool s_lateBindLogged;
    private static bool s_listLeftLogged;
    private static bool s_rowsLetGoLogged;

    private enum TileResult
    {
        Done,
        WaitForContent,
        WaitForIcon,
    }

    /// <summary>Tiles the last walk looked at.</summary>
    internal static int Visits { get; private set; }

    /// <summary>Texts the last walk added.</summary>
    internal static int Added { get; private set; }

    /// <summary>Texts the last walk bound at once.</summary>
    internal static int Bound { get; private set; }

    /// <summary>Tiles or steps the last walk or removal could not finish.</summary>
    internal static int Failed { get; private set; }

    /// <summary>The squad bar lists followed now.</summary>
    internal static int ListCount => Lists.Count;

    /// <summary>The texts linked now.</summary>
    internal static int LinkCount => Links.Count;

    internal static bool HasPending => PendingRows.Count > 0;

    internal static bool HasBindQueue => BindQueue.Count > 0;

    internal static bool HasLeft => LeftLists.Count > 0;

    internal static bool HasWalkQueue => WalkQueue.Count > 0;

    internal static bool HasSoon => SoonQueue.Count > 0;

    /// <summary>Resets the walk counts before a walk.</summary>
    internal static void ResetCounts()
    {
        Visits = 0;
        Added = 0;
        Bound = 0;
        Failed = 0;
    }

    /// <summary>The link of a T7UI text, or false.</summary>
    internal static bool TryGetLink(IntPtr text, out MatchTileLink link)
    {
        return Links.TryGetValue(text, out link!);
    }

    /// <summary>True when the pointer is an object list already known not to be a squad bar list.</summary>
    internal static bool IsKnownOther(IntPtr list)
    {
        return Known.TryGetValue(list, out bool ours) && !ours;
    }

    /// <summary>True when the pointer is a squad bar list T7UI follows.</summary>
    internal static bool IsTracked(IntPtr list)
    {
        return Lists.ContainsKey(list);
    }

    /// <summary>True when the pointer was classified, either way.</summary>
    internal static bool IsKnown(IntPtr list)
    {
        return Known.ContainsKey(list);
    }

    /// <summary>
    /// The followed state of a squad bar list, recognised by its list binding (and, for the
    /// substitutes' own lists, its element name) the first time; null for any other list, which
    /// is remembered by pointer only.
    /// </summary>
    internal static MatchListState? Classify(StreamedObjectList list)
    {
        IntPtr pointer = list.Pointer;
        if (Lists.TryGetValue(pointer, out MatchListState? state))
        {
            return state;
        }

        if (Known.TryGetValue(pointer, out bool ours) && !ours)
        {
            return null;
        }

        string? path = list.m_binding?.Direct?.Path?.Path;
        MatchListKind kind = MatchTileRules.ListKindOf(path, list.name);
        if (Known.Count >= KnownLimit)
        {
            Known.Clear();
        }

        Known[pointer] = kind != MatchListKind.None;
        if (kind == MatchListKind.None)
        {
            return null;
        }

        if (Lists.Count >= MatchTileRules.ListLimit)
        {
            NoteLeft(MatchTileLeft.BookFull, pointer);
            return null;
        }

        state = new MatchListState(list, kind, path);
        Lists.Add(pointer, state);
        LogListOnce(state);
        return state;
    }

    /// <summary>
    /// A row the list made ready or bound, inside the game's method: its tile gets its text, or
    /// waits for its content. The tree may change here (as when P4 adds a cell's text); binds
    /// wait for the frame step.
    /// </summary>
    internal static void OnRow(MatchTileRowCall call)
    {
        MatchListState? state = Classify(call.List);
        if (state is null)
        {
            return;
        }

        // A tile that already has its text (a rebind, or the bind after the row was made ready)
        // costs one lookup; the game's bind reaches the text itself.
        IntPtr rowKey = call.Row.Pointer;
        if (Rows.TryGetValue(rowKey, out IntPtr known) && Links.ContainsKey(known))
        {
            return;
        }

        VisualElement? root = MatchTileParts.FindRowRoot(call.Row);
        IntPtr text = IntPtr.Zero;
        TileResult result = root is null ? TileResult.WaitForContent : Visit(state, root, inGame: true, out text);
        if (result != TileResult.Done)
        {
            AddPending(state.Pointer, call.Row);
            return;
        }

        if (text != IntPtr.Zero)
        {
            if (Rows.Count >= RowsLimit)
            {
                Rows.Clear();
            }

            Rows[rowKey] = text;
        }
    }

    /// <summary>A list came onto the screen, inside the game's event: it is walked at the next frame step.</summary>
    internal static void OnAttached(StreamedObjectList list)
    {
        IntPtr pointer = list.Pointer;
        if (Lists.ContainsKey(pointer))
        {
            // Came back before the frame step that would have taken its texts out.
            _ = LeftLists.Remove(pointer);
            return;
        }

        MatchListState? state = Classify(list);
        if (state is not null && !WalkQueue.Contains(pointer))
        {
            WalkQueue.Add(pointer);
        }
    }

    /// <summary>A list left the screen, inside the game's event: its texts come out at the next frame step.</summary>
    internal static void OnDetached(IntPtr list)
    {
        if (Lists.ContainsKey(list))
        {
            if (!LeftLists.Contains(list))
            {
                LeftLists.Add(list);
            }

            return;
        }

        // Its pointer may be reused by another list later.
        _ = Known.Remove(list);
    }

    /// <summary>Frame step: walks the lists that came onto the screen, then reports the tiles that kept the game's look.</summary>
    internal static void WalkQueued()
    {
        try
        {
            foreach (IntPtr pointer in WalkQueue)
            {
                if (Lists.TryGetValue(pointer, out MatchListState? state))
                {
                    WalkGuarded(state);
                }
            }
        }
        finally
        {
            WalkQueue.Clear();
        }

        ReportLeft();
    }

    /// <summary>Frame step: one walk of a list's tiles, as a switch-on does.</summary>
    internal static void WalkGuarded(MatchListState state)
    {
        try
        {
            Walk(state);
        }
        catch (Exception)
        {
            // A list of a closed screen; its tiles follow at their next bind.
            Failed++;
        }
    }

    /// <summary>
    /// Frame step: lists that left the screen and did not come back have their texts taken out
    /// (texts hidden, unbound and removed, the game's icon given back) and are let go;
    /// then the tiles that kept the game's look are reported.
    /// </summary>
    internal static void ProcessLeft()
    {
        ForgetLeft();
        ReportLeft();
    }

    private static void ForgetLeft()
    {
        int removed = 0;
        try
        {
            foreach (IntPtr pointer in LeftLists)
            {
                if (!Lists.TryGetValue(pointer, out MatchListState? state))
                {
                    continue;
                }

                if (IsOnScreen(state))
                {
                    // Attached again in the same frame without the attach event reaching T7UI.
                    continue;
                }

                removed += Forget(pointer);
            }
        }
        finally
        {
            LeftLists.Clear();
        }

        if (!s_listLeftLogged && removed > 0)
        {
            s_listLeftLogged = true;
            Plugin.L.LogInfo(MatchTileLines.ListLeft(removed));
        }
    }

    /// <summary>
    /// Frame step, every MatchTileRules.ValidityFrames frames while lists are followed, whatever
    /// the detach events did: a followed list no longer on any panel is treated as having left the
    /// screen.
    /// </summary>
    internal static void CheckOnScreen()
    {
        StateScratch.Clear();
        foreach (MatchListState state in Lists.Values)
        {
            StateScratch.Add(state);
        }

        foreach (MatchListState state in StateScratch)
        {
            bool onScreen;
            try
            {
                onScreen = IsOnScreen(state);
            }
            catch (Exception)
            {
                onScreen = false;
            }

            if (!onScreen && !LeftLists.Contains(state.Pointer))
            {
                LeftLists.Add(state.Pointer);
            }
        }

        StateScratch.Clear();
    }

    /// <summary>Frame step: tiles whose content was not there get their text once it is; after about ten seconds they are left as the game shows them.</summary>
    internal static void InsertPending()
    {
        s_pendingClock = PendingWait.Advance(s_pendingClock, UnityEngine.Time.unscaledDeltaTime);
        for (int i = PendingRows.Count - 1; i >= 0; i--)
        {
            PendingRow pending = PendingRows[i];

            // Each row leaves the list once: the catch removes it only if nothing above did.
            bool removed = false;
            try
            {
                if (!Lists.TryGetValue(pending.List, out MatchListState? state))
                {
                    PendingRows.RemoveAt(i);
                    removed = true;
                    continue;
                }

                VisualElement? root = MatchTileParts.FindRowRoot(pending.Row);
                TileResult result = root is null ? TileResult.WaitForContent : Visit(state, root, inGame: false, out _);
                if (result == TileResult.Done)
                {
                    PendingRows.RemoveAt(i);
                    removed = true;
                }
                else if (PendingWait.IsOver(pending.Born, s_pendingClock))
                {
                    PendingRows.RemoveAt(i);
                    removed = true;
                    NoteLeft(result == TileResult.WaitForIcon ? MatchTileLeft.NoIcon : MatchTileLeft.NoContent, pending.Row.Pointer);
                }
            }
            catch (Exception)
            {
                // A row of a closed screen; the others still get their text.
                if (!removed)
                {
                    PendingRows.RemoveAt(i);
                }

                Failed++;
            }
        }
    }

    /// <summary>Frame step: binds texts that were added to tiles already bound, while they are still unbound.</summary>
    internal static void BindQueued()
    {
        int bound = 0;
        try
        {
            foreach (MatchTileLink link in BindQueue)
            {
                try
                {
                    if (Links.ContainsKey(link.Pointer) && BindIfTileBound(link))
                    {
                        bound++;
                    }
                }
                catch (Exception)
                {
                    // A text of a closed screen; the others still bind.
                }
            }
        }
        finally
        {
            BindQueue.Clear();
        }

        if (bound > 0 && !s_boundLogged && T7UISettings.DebugLogOn)
        {
            s_boundLogged = true;
            Plugin.L.LogInfo(MatchTileLines.BoundAtFrameStep(bound));
        }
    }

    /// <summary>
    /// Frame step: every linked tile with a value decides again (an injury during the match
    /// changes the switch, not the value). A text with no value yet that is still unbound while
    /// its tile's icon is bound is queued for the next frame step's bind: a text added inside the
    /// game's bind before the switch bound its icon (the switch binds a child when it shows it)
    /// waits for a tile bind the game does not repeat. In the P5 recheck 9 of 10 expanded tiles
    /// made at a mid-match expand kept empty texts that way (D-056).
    /// </summary>
    internal static void Recheck()
    {
        int late = 0;
        foreach (MatchTileLink link in Links.Values)
        {
            try
            {
                if (link.HasValue)
                {
                    MatchTileGuard.Recheck(link);
                }
                else if (!MatchTileParts.IsTextBound(link.Text) && MatchTileParts.IsIconBound(link.Icon))
                {
                    QueueBind(link);
                    late++;
                }
            }
            catch (Exception)
            {
                // A tile of a closing screen; it is let go when its list leaves.
                Failed++;
            }
        }

        if (late > 0 && !s_lateBindLogged && T7UISettings.DebugLogOn)
        {
            s_lateBindLogged = true;
            Plugin.L.LogInfo(MatchTileLines.LateBind(late));
        }
    }

    /// <summary>
    /// Inside the game's callbacks: a value or a bind reached a text, so its tile looks at its
    /// switch again at the next MatchTileRules.SoonChecks frame steps (the resolved styles can lag
    /// a frame behind a rebind). A list append only, within a bounded queue made once.
    /// </summary>
    internal static void QueueSoon(MatchTileLink link)
    {
        if (link.SoonChecks == 0)
        {
            if (SoonQueue.Count >= MatchTileRules.SoonLimit)
            {
                // The periodic check still reaches this tile.
                return;
            }

            SoonQueue.Add(link);
        }

        link.SoonChecks = MatchTileRules.SoonChecks;
    }

    /// <summary>Frame step: the queued tiles decide again; each leaves the queue after its last early look, or at once when it is no longer linked.</summary>
    internal static void RecheckSoon()
    {
        for (int i = SoonQueue.Count - 1; i >= 0; i--)
        {
            MatchTileLink link = SoonQueue[i];
            bool linked = Links.TryGetValue(link.Pointer, out MatchTileLink? current) && ReferenceEquals(current, link);
            link.SoonChecks = linked ? link.SoonChecks - 1 : 0;
            if (link.SoonChecks <= 0)
            {
                link.SoonChecks = 0;
                SoonQueue.RemoveAt(i);
            }

            if (!linked)
            {
                continue;
            }

            try
            {
                MatchTileGuard.Recheck(link);
            }
            catch (Exception)
            {
                // A tile of a closing screen; it is let go when its list leaves.
                Failed++;
            }
        }
    }

    /// <summary>
    /// Frame step, every MatchTileRules.ValidityFrames frames: texts whose row the list no longer
    /// shows (the text is on no panel while its list is) are taken out of the book first, then
    /// out of their tile, at most MatchTileRules.PrunePerStep a check, so rows the list destroys
    /// do not fill its text limit. A row the list shows again gets its text at its next bind.
    /// </summary>
    internal static void PruneLetGo()
    {
        LinkScratch.Clear();
        foreach (MatchTileLink link in Links.Values)
        {
            if (LinkScratch.Count >= MatchTileRules.PrunePerStep)
            {
                break;
            }

            bool letGo;
            try
            {
                letGo = link.Text.panel is null && IsListShown(link.List);
            }
            catch (Exception)
            {
                // Read again at the next check.
                letGo = false;
                Failed++;
            }

            if (letGo)
            {
                LinkScratch.Add(link);
            }
        }

        int removed = 0;
        foreach (MatchTileLink link in LinkScratch)
        {
            _ = Links.Remove(link.Pointer);
            _ = MatchTileEngine.Book.Remove(link.Pointer);
            Failed += MatchTileParts.Remove(link);
            removed++;
        }

        LinkScratch.Clear();
        if (removed > 0 && !s_rowsLetGoLogged && T7UISettings.DebugLogOn)
        {
            s_rowsLetGoLogged = true;
            Plugin.L.LogInfo(MatchTileLines.RowsLetGo(removed));
        }
    }

    /// <summary>Recolours every shown number; returns how many changed colour.</summary>
    internal static int Recolour()
    {
        int changed = 0;
        foreach (MatchTileLink link in Links.Values)
        {
            if (MatchTileGuard.Recolour(link))
            {
                changed++;
            }
        }

        return changed;
    }

    /// <summary>
    /// Frame step: takes every text out (switch-off, fail-safe), gives every tile back the game's
    /// look and lets go of every list, row and element. Every text leaves the book and the links
    /// before any is unbound, so a value the game sends during an unbind finds no link and cannot
    /// hide the game's icon again. Returns how many texts were removed.
    /// </summary>
    internal static int RemoveAll()
    {
        LinkScratch.Clear();
        foreach (MatchTileLink link in Links.Values)
        {
            LinkScratch.Add(link);
        }

        Links.Clear();
        Rows.Clear();
        MatchTileEngine.Book.Clear();
        foreach (MatchTileLink link in SoonQueue)
        {
            link.SoonChecks = 0;
        }

        SoonQueue.Clear();
        int removed = 0;
        foreach (MatchTileLink link in LinkScratch)
        {
            Failed += MatchTileParts.Remove(link);
            removed++;
        }

        LinkScratch.Clear();
        PendingRows.Clear();
        BindQueue.Clear();
        LeftLists.Clear();
        WalkQueue.Clear();
        Lists.Clear();
        Known.Clear();
        LeftCounts.Clear();
        return removed;
    }

    /// <summary>
    /// Frame step, at the end of a walk, when lists leave the screen and before a switch-off:
    /// one line for each reason tiles kept the game's look since the last report, with the real
    /// number of tiles; nothing when there is none.
    /// </summary>
    internal static void ReportLeft()
    {
        if (!LeftCounts.HasAny)
        {
            return;
        }

        for (MatchTileLeft reason = MatchTileLeft.NoContent; reason <= MatchTileLeft.BookFull; reason++)
        {
            // Taken either way, so a report covers only the tiles since the last one.
            int count = LeftCounts.Take(reason);
            if (count > 0 && T7UISettings.DebugLogOn)
            {
                Plugin.L.LogInfo(MatchTileLines.Left(reason, count));
            }
        }
    }

    // One list's tiles: the binding roots under the list element, bounded in depth and count.
    private static void Walk(MatchListState state)
    {
        Stack.Clear();
        Depths.Clear();
        Stack.Add(state.List);
        Depths.Add(0);
        int nodes = 0;
        while (Stack.Count > 0 && nodes < MaxWalkNodes)
        {
            int last = Stack.Count - 1;
            VisualElement element = Stack[last];
            int depth = Depths[last];
            Stack.RemoveAt(last);
            Depths.RemoveAt(last);
            nodes++;
            try
            {
                if (depth > 0 && MatchTileParts.IsRowRoot(element))
                {
                    Visits++;
                    if (Visit(state, element, inGame: false, out _) != TileResult.Done)
                    {
                        AddPending(state.Pointer, element);
                    }

                    continue;
                }
            }
            catch (Exception)
            {
                Failed++;
                continue;
            }

            if (depth >= MatchTileRules.MaxListDepth)
            {
                continue;
            }

            VisualElement.Hierarchy hierarchy = element.hierarchy;
            int children = hierarchy.childCount;
            for (int i = 0; i < children; i++)
            {
                VisualElement? child = hierarchy[i];
                if (child is not null)
                {
                    Stack.Add(child);
                    Depths.Add(depth + 1);
                }
            }
        }

        Stack.Clear();
        Depths.Clear();
    }

    // One tile to the feature's state: its text added (or found again and linked).
    private static TileResult Visit(MatchListState state, VisualElement root, bool inGame, out IntPtr linked)
    {
        linked = IntPtr.Zero;
        VisualElement? conditionSwitch = MatchTileParts.FindSwitch(root);
        if (conditionSwitch is null)
        {
            return TileResult.WaitForContent;
        }

        SIImage? icon = MatchTileParts.FindIcon(conditionSwitch);
        if (icon is null)
        {
            return TileResult.WaitForIcon;
        }

        MatchTileKind kind = MatchTileParts.Shape(conditionSwitch, out VisualElement? line);
        if (kind == MatchTileKind.None || line is null)
        {
            NoteLeft(MatchTileLeft.UnknownShape, root.Pointer);
            return TileResult.Done;
        }

        // In both tile shapes the text goes right after the switch, in the icon's place (D-056).
        VisualElement anchor = conditionSwitch;
        SIText? text = MatchTileParts.FindText(anchor);
        if (text is not null)
        {
            if (!Links.ContainsKey(text.Pointer))
            {
                // Found again (a tile of a list that came back): linked with an unknown state, so
                // the next value or bind sets it, and T7UI's icon styles are cleared on removal.
                if (!MatchTileEngine.Book.Add(state.Pointer, text.Pointer, kind))
                {
                    NoteLeft(MatchTileLeft.BookFull, root.Pointer);
                    return TileResult.Done;
                }

                MatchTileLink found = new(text, icon, conditionSwitch, line, root, kind, state.Pointer, state.Kind, MatchTileLink.Unknown);
                Links[found.Pointer] = found;
                Settle(found, inGame);
            }

            linked = text.Pointer;
            return TileResult.Done;
        }

        string? path = MatchTileIconPath.Read(icon, out string how);
        bool isCondition = MatchTileRules.IsConditionPath(path);
        if (!s_iconPathLogged && T7UISettings.DebugLogOn)
        {
            s_iconPathLogged = true;
            Plugin.L.LogInfo(MatchTileLines.IconPath(path, how, isCondition));
        }

        if (path is null)
        {
            NoteLeft(MatchTileLeft.IconPathUnread, root.Pointer);
            return TileResult.Done;
        }

        if (!isCondition)
        {
            NoteLeft(MatchTileLeft.NotConditionPath, root.Pointer);
            return TileResult.Done;
        }

        text = MatchTileParts.Create(kind, MatchTileIconPath.BindingFor(path));
        if (!MatchTileEngine.Book.Add(state.Pointer, text.Pointer, kind))
        {
            NoteLeft(MatchTileLeft.BookFull, root.Pointer);
            return TileResult.Done;
        }

        // Linked before the insert, so a value the game sends while the text joins the tile finds
        // its link instead of dropping the text from the book (as the squad cells do).
        MatchTileLink link = new(text, icon, conditionSwitch, line, root, kind, state.Pointer, state.Kind, MatchTileLink.Hidden);
        Links[link.Pointer] = link;
        try
        {
            MatchTileParts.InsertAfter(anchor, text);
        }
        catch (Exception)
        {
            Unlink(link);
            throw;
        }

        Added++;
        Settle(link, inGame);
        linked = text.Pointer;
        return TileResult.Done;
    }

    // A text whose insert failed: out of the links and the book first, then the game's icon back
    // where a value already hid it. Style writes only, so it is safe inside the game's methods.
    private static void Unlink(MatchTileLink link)
    {
        _ = Links.Remove(link.Pointer);
        _ = MatchTileEngine.Book.Remove(link.Pointer);
        try
        {
            MatchTileGuard.ShowGameIcon(link);
        }
        catch (Exception)
        {
            // The insert's own failure is the one the guard counts.
        }
    }

    // A linked text in its tile, bound when its tile already is.
    private static void Settle(MatchTileLink link, bool inGame)
    {
        // A text added to a tile that is already bound would wait for the tile's next bind; it is
        // bound at the frame step instead (inside a game method nothing is bound).
        if (inGame)
        {
            if (MatchTileParts.IsIconBound(link.Icon) && !MatchTileParts.IsTextBound(link.Text))
            {
                QueueBind(link);
            }
        }
        else if (BindIfTileBound(link))
        {
            Bound++;
        }
    }

    private static bool BindIfTileBound(MatchTileLink link)
    {
        if (MatchTileParts.IsTextBound(link.Text) || !MatchTileParts.IsIconBound(link.Icon))
        {
            return false;
        }

        MatchTileGuard.OwnBind = true;
        try
        {
            link.Text.BindToData();
        }
        finally
        {
            MatchTileGuard.OwnBind = false;
        }

        return true;
    }

    private static void QueueBind(MatchTileLink link)
    {
        if (BindQueue.Count < MaxBindQueue)
        {
            BindQueue.Add(link);
        }
    }

    private static void AddPending(IntPtr list, VisualElement row)
    {
        IntPtr pointer = row.Pointer;
        for (int i = 0; i < PendingRows.Count; i++)
        {
            if (PendingRows[i].Row.Pointer == pointer)
            {
                return;
            }
        }

        if (PendingRows.Count >= MaxPending)
        {
            NoteLeft(MatchTileLeft.BookFull, pointer);
            return;
        }

        PendingRows.Add(new PendingRow(list, row, s_pendingClock));
    }

    // Takes a list's texts out and lets go of the list, its rows and its waiting binds.
    private static int Forget(IntPtr list)
    {
        _ = MatchTileEngine.Book.DropList(list, Scratch);
        int removed = 0;
        foreach (IntPtr text in Scratch)
        {
            if (Links.Remove(text, out MatchTileLink? link))
            {
                Failed += MatchTileParts.Remove(link);
                removed++;
            }
        }

        Scratch.Clear();

        // Row pointers of a closed screen may be reused; the cache fills again at the next binds.
        Rows.Clear();
        for (int i = PendingRows.Count - 1; i >= 0; i--)
        {
            if (PendingRows[i].List == list)
            {
                PendingRows.RemoveAt(i);
            }
        }

        for (int i = BindQueue.Count - 1; i >= 0; i--)
        {
            if (BindQueue[i].List == list)
            {
                BindQueue.RemoveAt(i);
            }
        }

        for (int i = SoonQueue.Count - 1; i >= 0; i--)
        {
            MatchTileLink queued = SoonQueue[i];
            if (queued.List == list)
            {
                queued.SoonChecks = 0;
                SoonQueue.RemoveAt(i);
            }
        }

        _ = WalkQueue.Remove(list);
        _ = Lists.Remove(list);
        _ = Known.Remove(list);
        return removed;
    }

    private static bool IsOnScreen(MatchListState state)
    {
        return state.List.panel is not null;
    }

    // A followed list that is on screen and not waiting to be let go.
    private static bool IsListShown(IntPtr list)
    {
        return Lists.TryGetValue(list, out MatchListState? state) && !LeftLists.Contains(list) && IsOnScreen(state);
    }

    // A tile kept the game's look, counted once per reason by its element (or list) pointer until the next report.
    private static void NoteLeft(MatchTileLeft reason, IntPtr tile)
    {
        _ = LeftCounts.Note(reason, tile);
    }

    // The runtime list and item types, once per list kind: the decisive facts for the in-game round.
    private static void LogListOnce(MatchListState state)
    {
        int kind = (int)state.Kind;
        if (!T7UISettings.DebugLogOn || kind < 0 || kind >= ListLogged.Length || ListLogged[kind])
        {
            return;
        }

        ListLogged[kind] = true;
        string? sourceType = null;
        string? itemType = null;
        int count = -1;
        try
        {
            Il2CppSystem.Collections.IList? source = state.List.SourceData;
            if (source is not null)
            {
                sourceType = ClassName(source.Pointer);
                Il2CppSystem.Collections.ICollection? collection = source.TryCast<Il2CppSystem.Collections.ICollection>();
                count = collection?.Count ?? -1;
                if (count > 0)
                {
                    Il2CppSystem.Object? first = source[0];
                    itemType = first is null ? null : ClassName(first.Pointer);
                }
            }
        }
        catch (Exception ex)
        {
            itemType = "not readable: " + LogText.OneLine(ex.GetType().Name + ": " + ex.Message, 60);
        }

        Plugin.L.LogInfo(MatchTileLines.ListSeen(state.Kind, state.Path, sourceType, itemType, count));
    }

    private static string? ClassName(IntPtr instance)
    {
        if (instance == IntPtr.Zero)
        {
            return null;
        }

        IntPtr type = IL2CPP.il2cpp_object_get_class(instance);
        if (type == IntPtr.Zero)
        {
            return null;
        }

        string? space = IL2CPP.il2cpp_class_get_namespace_(type);
        string? name = IL2CPP.il2cpp_class_get_name_(type);
        return string.IsNullOrEmpty(space) ? name : space + "." + name;
    }

    private readonly struct PendingRow
    {
        internal PendingRow(IntPtr list, VisualElement row, float born)
        {
            List = list;
            Row = row;
            Born = born;
        }

        internal IntPtr List { get; }

        internal VisualElement Row { get; }

        internal float Born { get; }
    }
}
