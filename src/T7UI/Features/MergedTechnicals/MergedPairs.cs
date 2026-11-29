// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.MergedTechnicals;
using T7UI.Settings;

using UnityEngine.UIElements;

using Il2CppArrayList = Il2CppSystem.Collections.ArrayList;
using Il2CppList = Il2CppSystem.Collections.IList;
using Screen = T7UI.Core.Settings.Screen;

namespace T7UI.Features.MergedTechnicals;

/// <summary>
/// The bounded book of the merged-technicals feature (REQ-PLAYER-01 to REQ-PLAYER-03,
/// REQ-CORE-08): which lists are attribute lists (by binding path, read once per list), the
/// lists waiting to be paired, and the pairs on screen with their state. A pair is found by its
/// lists' binding paths and the sibling structure under one parent (PairRule), never by element
/// names or words. Every change to the tree or a list runs in the frame step, outside the game's
/// methods: the patch bodies only note what the game did. A pair whose lists leave the panel is
/// given back to the game and forgotten at the next frame step. Each pair keeps the screen switch
/// that gates it (REQ-SET-04), read once from its host when it is accepted; a list whose screen
/// is off is left as the game shows it and can come back when the screen is switched on. Main
/// thread only.
/// </summary>
internal static class MergedPairs
{
    private const int MaxPairs = 16;
    private const int MaxQueued = 32;
    private const int MaxPaths = 1024;
    private const int MaxIgnored = 256;
    private const int MaxSiblings = 32;
    private const float QueueSeconds = 10f;

    // How often a shown pair's item count is compared, and how often every pair's lists are
    // checked to be on a panel; frames, so a shown pair costs one native call every 15 frames.
    private const int ChangeCheckFrames = 15;
    private const int LiveCheckFrames = 120;

    private const string PairTool = "merged-technicals-pair";

    private const string HiddenByGame = "the game itself hides the Set Pieces list here";
    private const string TooManyRows = "the two lists hold more rows than T7UI merges";

    private static readonly Dictionary<IntPtr, string?> Paths = new();
    private static readonly HashSet<IntPtr> Ignored = new();
    private static readonly List<MergedPair> Pairs = new();
    private static readonly Dictionary<IntPtr, MergedPair> ByList = new();
    private static readonly List<QueuedList> Queue = new();
    private static readonly string?[] SiblingPaths = new string?[MaxSiblings];
    private static readonly string?[] HostNames = new string?[MergeHosts.MaxDepth];
    private static readonly MergeOrderCache Orders = new();
    private static readonly OnceKeys Once = new(64);

    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action PairBody = StepCurrent;

    // What the pair tool works on; the tool takes no state. Main thread only.
    private static MergedPair? s_pair;
    private static float s_now;
    private static bool s_forget;
    private static bool s_changeCheck;
    private static bool s_liveCheck;

    private static int s_frames;
    private static bool s_firstBindLogged;
    private static bool s_firstMergeLogged;
    private static bool s_pairsFullLogged;

    private enum Discovery
    {
        Done,
        Wait,
        NotPaired,
        Skip,
    }

    /// <summary>The pairs on screen.</summary>
    internal static int Count => Pairs.Count;

    /// <summary>The lists waiting for their partner.</summary>
    internal static int QueueCount => Queue.Count;

    /// <summary>Lists dropped from the queue after the bounded wait, for one fact line.</summary>
    internal static int NotFound { get; private set; }

    /// <summary>Pairs left as the game shows them because their screen was off, counted for the debug counts line.</summary>
    internal static int ScreenSkips { get; private set; }

    /// <summary>The pairs on screen that the given screen gates (debug counts line; at most 16 pairs).</summary>
    internal static int CountOn(Screen screen)
    {
        int count = 0;
        for (int i = 0; i < Pairs.Count; i++)
        {
            if (Pairs[i].Screen == screen)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>True when the list belongs to a pair on screen.</summary>
    internal static bool IsTracked(IntPtr pointer)
    {
        return ByList.Count > 0 && ByList.ContainsKey(pointer);
    }

    /// <summary>True for a list already found to have no partner.</summary>
    internal static bool IsIgnored(IntPtr pointer)
    {
        return Ignored.Count > 0 && Ignored.Contains(pointer);
    }

    /// <summary>True for a list already read and found to be no attribute list of ours.</summary>
    internal static bool IsKnownOther(IntPtr pointer)
    {
        return Paths.TryGetValue(pointer, out string? path) && MergePaths.RoleOf(path) == ListRole.None;
    }

    /// <summary>The list's role, its binding path read once and kept by pointer until it leaves the panel.</summary>
    internal static ListRole RoleOf(StreamedListView list)
    {
        return MergePaths.RoleOf(PathOf(list));
    }

    /// <summary>
    /// Patch body (inside the game's SetList, in the feature's fail-safe): notes the items the game
    /// gave a list. A pair's list takes the game's items as its own and merges again at the frame
    /// step, noting whether they were new data or the same items again (only the latter can feed a
    /// loop); a new attribute list is queued to be paired. Changes nothing on screen.
    /// </summary>
    internal static void OnGameBound(StreamedObjectList list, Il2CppList? items)
    {
        IntPtr pointer = list.Pointer;
        bool tracked = ByList.TryGetValue(pointer, out MergedPair? pair);

        // The game handing a list back a merged list of T7UI's is no new data and needs no work;
        // the frame step only counts it for the loop guard.
        if (items is not null && (MergedLists.IsOurs(items.Pointer) || (tracked && IsMergedSource(pair!, items.Pointer))))
        {
            if (tracked)
            {
                pair!.OursBack = true;
            }

            return;
        }

        if (tracked)
        {
            if (pointer == pair!.TechnicalPointer)
            {
                pair.NewData |= pair.TechnicalMark.TakeIfChanged(items);
                pair.TechnicalItems = items;
                pair.HoldsMerged = false;
            }
            else
            {
                pair.NewData |= pair.SetPiecesMark.TakeIfChanged(items);
                pair.SetPiecesItems = items;
            }

            pair.Bound = true;
            return;
        }

        ListRole role = RoleOf(list);
        if (role == ListRole.None)
        {
            return;
        }

        if (!s_firstBindLogged && T7UISettings.DebugLogOn)
        {
            s_firstBindLogged = true;
            Il2CppList? source = list.SourceData;
            bool same = source is not null && items is not null && source.Pointer == items.Pointer;
            Plugin.L.LogInfo(MergedLines.FirstBind(PathOf(list), MergedLists.TypeOf(items), MergedLists.CountOf(items), same));
        }

        _ = Enqueue(list);
    }

    /// <summary>Patch body (a list came onto a panel, in the feature's fail-safe): queues a returning attribute list.</summary>
    internal static void OnAttached(StreamedListView list)
    {
        if (RoleOf(list) == ListRole.None)
        {
            return;
        }

        StreamedObjectList? objectList = list.TryCast<StreamedObjectList>();
        if (objectList is not null)
        {
            _ = Enqueue(objectList);
        }
    }

    /// <summary>
    /// Patch body (a list left a panel): forgets what was read about it and marks its pair, which
    /// the frame step gives back to the game and forgets if it is still off the panel then. No
    /// allocation; never throws on its own.
    /// </summary>
    internal static void OnDetached(IntPtr pointer)
    {
        if (Paths.Count > 0)
        {
            _ = Paths.Remove(pointer);
        }

        if (Ignored.Count > 0)
        {
            _ = Ignored.Remove(pointer);
        }

        if (ByList.Count > 0 && ByList.TryGetValue(pointer, out MergedPair? pair))
        {
            pair.Detached = true;
        }
    }

    /// <summary>Queues a list to be paired at the frame step; false when it is known, ignored or already queued.</summary>
    internal static bool Enqueue(StreamedObjectList list)
    {
        IntPtr pointer = list.Pointer;
        if (IsTracked(pointer) || IsIgnored(pointer))
        {
            return false;
        }

        for (int i = 0; i < Queue.Count; i++)
        {
            if (Queue[i].Pointer == pointer)
            {
                return false;
            }
        }

        if (Queue.Count >= MaxQueued)
        {
            Queue.RemoveAt(0);
            NotFound++;
        }

        Queue.Add(new QueuedList(list, UnityEngine.Time.realtimeSinceStartup));
        return true;
    }

    /// <summary>Frame step (a tool): tries to pair every queued list; a list not yet on screen with its partner waits up to ten seconds.</summary>
    internal static void ProcessQueue()
    {
        float now = UnityEngine.Time.realtimeSinceStartup;
        for (int i = Queue.Count - 1; i >= 0; i--)
        {
            // Taken out first, so a list whose check throws is not checked again every frame.
            QueuedList entry = Queue[i];
            Queue.RemoveAt(i);
            Discovery result = Discover(entry.List, out string place, out PairSearch search);
            if (result == Discovery.Wait)
            {
                if (now - entry.Since <= QueueSeconds)
                {
                    Queue.Insert(i, entry);
                }
                else
                {
                    NotFound++;
                }
            }
            else if (result == Discovery.NotPaired)
            {
                Ignore(entry.Pointer);
                if (Once.First("unpaired " + place))
                {
                    Plugin.L.LogInfo(MergedLines.NotPaired(place, search));
                }
            }
        }
    }

    /// <summary>Frame step: one step of every pair, each in the pair tool; a pair whose step fails goes back to the game and is forgotten.</summary>
    internal static void StepAll(float now)
    {
        s_frames++;
        s_now = now;
        s_changeCheck = s_frames % ChangeCheckFrames == 0;
        s_liveCheck = s_frames % LiveCheckFrames == 0;
        for (int i = Pairs.Count - 1; i >= 0; i--)
        {
            MergedPair pair = Pairs[i];
            s_pair = pair;
            s_forget = false;
            if (!MergedTools.Run(PairTool, PairBody))
            {
                _ = Restore(pair);
                s_forget = true;
            }

            if (s_forget && i < Pairs.Count && ReferenceEquals(Pairs[i], pair))
            {
                ForgetAt(i);
            }
        }

        s_pair = null;
    }

    /// <summary>
    /// A screen switched off live while the feature stays on (REQ-SET-04): gives that screen's
    /// pairs back to the game and forgets them, as a failed step does. Their lists come back
    /// through the queue when the screen is on again. Never throws.
    /// </summary>
    internal static void RestoreScreen(Screen screen, out int restored, out int failed)
    {
        restored = 0;
        failed = 0;
        for (int i = Pairs.Count - 1; i >= 0; i--)
        {
            MergedPair pair = Pairs[i];
            if (pair.Screen != screen)
            {
                continue;
            }

            if (Restore(pair))
            {
                restored++;
            }
            else
            {
                failed++;
            }

            ForgetAt(i);
        }
    }

    /// <summary>Gives every pair back to the game and forgets everything held (switch-off, fail-safe, removal). Never throws.</summary>
    internal static void RestoreAll(out int restored, out int failed)
    {
        restored = 0;
        failed = 0;
        for (int i = 0; i < Pairs.Count; i++)
        {
            if (Restore(Pairs[i]))
            {
                restored++;
            }
            else
            {
                failed++;
            }
        }

        Pairs.Clear();
        ByList.Clear();
        Queue.Clear();
        Ignored.Clear();
        Paths.Clear();
    }

    // ---- Pairing ----

    private static Discovery Discover(StreamedObjectList list, out string place, out PairSearch search)
    {
        place = "?";
        search = PairSearch.NoPartner;
        if (IsTracked(list.Pointer))
        {
            return Discovery.Done;
        }

        if (list.panel is null)
        {
            return Discovery.Wait;
        }

        string? ownPath = PathOf(list);
        ListRole role = MergePaths.RoleOf(ownPath);
        if (role == ListRole.None)
        {
            return Discovery.Skip;
        }

        VisualElement? container = list.hierarchy.parent;
        VisualElement? column = container?.hierarchy.parent;
        if (container is null || column is null)
        {
            return Discovery.Wait;
        }

        place = MergePaths.PlaceKey(ownPath, container.name);
        VisualElement.Hierarchy siblings = column.hierarchy;
        int count = siblings.childCount;
        if (count > MaxSiblings)
        {
            return Discovery.NotPaired;
        }

        int own = -1;
        int partner;
        try
        {
            IntPtr containerPointer = container.Pointer;
            for (int i = 0; i < count; i++)
            {
                VisualElement? child = siblings[i];
                SiblingPaths[i] = child is null ? null : OneListPath(child);
                if (child is not null && child.Pointer == containerPointer)
                {
                    own = i;
                }
            }

            search = PairRule.FindPartner(ownPath, own, SiblingPaths, count, out partner);
        }
        finally
        {
            Array.Clear(SiblingPaths, 0, count);
        }

        if (search != PairSearch.Found)
        {
            return Discovery.NotPaired;
        }

        VisualElement? partnerContainer = siblings[partner];
        StreamedObjectList? partnerList = partnerContainer is null ? null : OneList(partnerContainer);
        if (partnerContainer is null || partnerList is null)
        {
            return Discovery.Wait;
        }

        bool technicalOwn = role == ListRole.Technical;
        StreamedObjectList technical = technicalOwn ? list : partnerList;
        StreamedObjectList setPieces = technicalOwn ? partnerList : list;
        VisualElement setPiecesContainer = technicalOwn ? partnerContainer : container;
        place = MergePaths.PlaceKey(PathOf(technical), (technicalOwn ? container : partnerContainer).name);
        return Track(technical, setPieces, setPiecesContainer, place);
    }

    private static Discovery Track(StreamedObjectList technical, StreamedObjectList setPieces, VisualElement setPiecesContainer, string place)
    {
        if (IsTracked(technical.Pointer) || IsTracked(setPieces.Pointer))
        {
            return Discovery.Done;
        }

        if (setPieces.panel is null)
        {
            return Discovery.Wait;
        }

        Il2CppList? technicalItems = technical.SourceData;
        Il2CppList? setPiecesItems = setPieces.SourceData;
        if (technicalItems is null || setPiecesItems is null)
        {
            return Discovery.Wait;
        }

        // A Technical list still showing a merged list of T7UI's is never taken for the game's.
        if (MergedLists.IsOurs(technicalItems.Pointer))
        {
            return Discovery.Skip;
        }

        // The host is read here, after the waits, so a pair still waiting for its items does not
        // walk its ancestors every frame. A screen that is off skips without ignoring, so the
        // lists come back when it is switched on.
        Screen screen = HostScreen(technical);
        if (!T7UISettings.ScreenOn(screen))
        {
            ScreenSkips++;
            return Discovery.Skip;
        }

        if (Pairs.Count >= MaxPairs)
        {
            DropDetached();
            if (Pairs.Count >= MaxPairs)
            {
                if (!s_pairsFullLogged)
                {
                    s_pairsFullLogged = true;
                    Plugin.L.LogWarning(MergedLines.PairsFull(MaxPairs));
                }

                return Discovery.Skip;
            }
        }

        MergedPair pair = new(technical, setPieces, setPiecesContainer, place, screen)
        {
            TechnicalItems = technicalItems,
            SetPiecesItems = setPiecesItems,
            Bound = true,
            NewData = true,
        };
        pair.TechnicalMark.Take(technicalItems);
        pair.SetPiecesMark.Take(setPiecesItems);
        Pairs.Add(pair);
        ByList[pair.TechnicalPointer] = pair;
        ByList[pair.SetPiecesPointer] = pair;
        return Discovery.Done;
    }

    // One bounded walk up the list's ancestors collects their names, nearest first, and
    // MergeHosts.ScreenOf decides, so the tested rule is the one the plugin runs: under the game's
    // floating element is the hover tooltip, anywhere else the profile. The buffer is made once
    // and emptied after each use, so no name outlives the walk. Once per accepted or skipped
    // pair, never per row.
    private static Screen HostScreen(VisualElement start)
    {
        VisualElement? element = start;
        int count = 0;
        try
        {
            while (element is not null && count < HostNames.Length)
            {
                HostNames[count++] = element.name;
                element = element.hierarchy.parent;
            }

            return MergeHosts.ScreenOf(HostNames);
        }
        finally
        {
            Array.Clear(HostNames, 0, count);
        }
    }

    // The binding path of the one list directly inside the element, or null for none or several.
    private static string? OneListPath(VisualElement element)
    {
        StreamedObjectList? list = OneList(element);
        return list is null ? null : PathOf(list);
    }

    private static StreamedObjectList? OneList(VisualElement element)
    {
        VisualElement.Hierarchy hierarchy = element.hierarchy;
        int children = hierarchy.childCount;
        StreamedObjectList? found = null;
        for (int i = 0; i < children; i++)
        {
            StreamedObjectList? list = hierarchy[i]?.TryCast<StreamedObjectList>();
            if (list is null)
            {
                continue;
            }

            if (found is not null)
            {
                return null;
            }

            found = list;
        }

        return found;
    }

    private static string? PathOf(StreamedListView list)
    {
        IntPtr pointer = list.Pointer;
        if (Paths.TryGetValue(pointer, out string? path))
        {
            return path;
        }

        path = list.TryCast<StreamedObjectList>() is null ? null : MergedLists.PathOf(list);
        if (Paths.Count >= MaxPaths)
        {
            Paths.Clear();
        }

        Paths[pointer] = path;
        return path;
    }

    private static void Ignore(IntPtr pointer)
    {
        if (Ignored.Count >= MaxIgnored)
        {
            Ignored.Clear();
        }

        _ = Ignored.Add(pointer);
    }

    // ---- The pair's steps (in the pair tool) ----

    private static void StepCurrent()
    {
        MergedPair pair = s_pair!;
        if (pair.Detached || s_liveCheck)
        {
            if (pair.Technical.panel is null || pair.SetPieces.panel is null)
            {
                _ = Restore(pair);
                s_forget = true;
                return;
            }

            pair.Detached = false;
        }

        if (pair.Bound)
        {
            // Only binds that brought no new data (the same items again, or T7UI's own list) count
            // toward the loop guard; browsing to the next player never does.
            bool repeat = !pair.NewData;
            pair.Bound = false;
            pair.NewData = false;
            pair.OursBack = false;
            if (pair.Loop.OnBind(repeat, s_now))
            {
                GiveUpLoop(pair);
            }
            else
            {
                StartBind(pair);
            }
        }
        else if (pair.OursBack)
        {
            pair.OursBack = false;
            if (pair.Loop.OnBind(repeat: true, s_now))
            {
                GiveUpLoop(pair);
            }
        }

        switch (pair.Plan.Step)
        {
            case MergeStep.Waiting:
                PollSource(pair);
                break;
            case MergeStep.Merged:
                PollMerged(pair);
                break;
            case MergeStep.Shown:
                if (s_changeCheck)
                {
                    CheckChanged(pair);
                }

                break;
            case MergeStep.GivenUp:
                if (pair.Loop.TryRetry(s_now))
                {
                    Retry(pair);
                }

                break;
            default:
                break;
        }
    }

    // A pair the loop guard stopped, after a quiet spell: a fresh plan from the game's latest
    // items, which every bind kept up to date while it was stopped.
    private static void Retry(MergedPair pair)
    {
        if (Once.First("retried " + pair.Place))
        {
            Plugin.L.LogInfo(MergedLines.Retried(pair.Place, pair.Loop.Retries, MergeLoopGuard.MaxRetries));
        }

        pair.ResetPlan();
        StartBind(pair);
    }

    // The game gave either list new items (or the pair was just found): with a remembered order
    // for these counts the merge happens now; otherwise the game's two lists show until their
    // names can be read.
    private static void StartBind(MergedPair pair)
    {
        pair.TechnicalCount = MergedLists.CountOf(pair.TechnicalItems);
        pair.SetPiecesCount = MergedLists.CountOf(pair.SetPiecesItems);
        pair.ClearLast();
        pair.ShownItemCount = -1;
        if (pair.TechnicalCount <= 0 || pair.SetPiecesCount <= 0)
        {
            // A list without items: the game's two lists show until the game gives items again.
            _ = Restore(pair);
            pair.Ready = false;
            if (pair.Plan.Step != MergeStep.GivenUp)
            {
                pair.ResetPlan();
            }

            return;
        }

        pair.Ready = true;
        if (pair.Count > MergedPair.MaxRows)
        {
            GiveUp(pair, TooManyRows);
            return;
        }

        // The language is read again before a remembered order is used (two static field reads),
        // so a merge after a language change never checks its rows with the old comparer.
        if (MergedCulture.Refresh())
        {
            Orders.Clear();
        }

        bool known = Orders.TryGet(pair.TechnicalCount, pair.SetPiecesCount, out int[] order);
        if (!known && (pair.HoldsMerged || pair.Hidden))
        {
            _ = Restore(pair);
        }

        if (pair.Plan.OnBound(known, s_now) == MergeAction.Merge)
        {
            Array.Copy(order, pair.Order, pair.Count);
            Merge(pair, remembered: true);
        }
    }

    private static void PollSource(MergedPair pair)
    {
        if (!pair.Ready)
        {
            return;
        }

        int technical = pair.TechnicalCount;
        bool shown = MergedRows.Read(pair.Technical, technical, pair.Names, 0)
            && MergedRows.Read(pair.SetPieces, pair.SetPiecesCount, pair.Names, technical);
        bool same = pair.SameAsLast(pair.Count);
        MergeAction action = pair.Plan.OnSourceRows(shown, same, s_now);
        if (action == MergeAction.Merge)
        {
            WorkOutOrder(pair, pair.Names);
            Merge(pair, remembered: false);
        }
        else if (action == MergeAction.Restore)
        {
            _ = Restore(pair);
            LogGivenUp(pair);
        }
    }

    private static void PollMerged(MergedPair pair)
    {
        int count = pair.Count;
        bool shown = MergedRows.Read(pair.Technical, count, pair.Names, 0);
        bool same = pair.SameAsLast(count);
        bool ordered = shown && AttributeOrder.IsOrdered(pair.Names, count, MergedCulture.Comparer);
        switch (pair.Plan.OnMergedRows(shown, same, ordered, s_now))
        {
            case MergeAction.Confirm:
                Confirmed(pair);
                break;
            case MergeAction.Reorder:
                // Row k shows the item at position Order[k], so its name is that position's name.
                for (int k = 0; k < count; k++)
                {
                    pair.ByPosition[pair.Order[k]] = pair.Names[k];
                }

                WorkOutOrder(pair, pair.ByPosition);
                Merge(pair, remembered: false);
                if (Once.First("corrected " + pair.Place))
                {
                    Plugin.L.LogInfo(MergedLines.Corrected(pair.Place));
                }

                break;
            case MergeAction.Restore:
                _ = Restore(pair);
                LogGivenUp(pair);
                break;
            default:
                break;
        }
    }

    // The order over the positions (Technical first, then Set Pieces) in the game language's
    // culture, kept for these counts; a language change drops every remembered order first.
    private static void WorkOutOrder(MergedPair pair, string[] byPosition)
    {
        if (MergedCulture.Refresh())
        {
            Orders.Clear();
        }

        AttributeOrder.Fill(byPosition, pair.Count, MergedCulture.Comparer, pair.Order);
        _ = Orders.Set(pair.TechnicalCount, pair.SetPiecesCount, pair.Order);
    }

    // The Technical list takes the game's items of both lists in the pair's order, through the
    // game's own SetList; the Set Pieces container is hidden. No row element is ever moved.
    private static void Merge(MergedPair pair, bool remembered)
    {
        if (!pair.Hidden && pair.Container.resolvedStyle.display == DisplayStyle.None)
        {
            GiveUp(pair, HiddenByGame);
            return;
        }

        Il2CppArrayList merged = MergedLists.Build(pair.TechnicalItems!, pair.TechnicalCount, pair.SetPiecesItems!, pair.SetPiecesCount, pair.Order);
        MergedLists.SetMerged(pair.Technical, merged);
        pair.HoldsMerged = true;

        // What the list keeps as its data after T7UI's SetList, held: the merged list itself, or
        // the list's own copy of it. Never the game's own list, which is never taken for T7UI's.
        Il2CppList? after = pair.Technical.SourceData;
        bool sourceIsMerged = after is not null && after.Pointer == merged.Pointer;
        pair.SetMergedSource(after is null || SamePointer(after, pair.TechnicalItems) ? null : after);
        pair.TechnicalMark.Take(pair.TechnicalItems);
        pair.SetPiecesMark.Take(pair.SetPiecesItems);
        if (!s_firstMergeLogged && T7UISettings.DebugLogOn)
        {
            // Logged at the first merge, shown or not, so the in-game round has the runtime types.
            s_firstMergeLogged = true;
            Plugin.L.LogInfo(MergedLines.FirstMerge(
                MergedLists.TypeOf(pair.TechnicalItems),
                pair.TechnicalCount,
                MergedLists.TypeOf(pair.SetPiecesItems),
                pair.SetPiecesCount,
                MergedLists.ItemTypeOf(pair.TechnicalItems),
                merged.GetIl2CppType()?.FullName,
                pair.Technical.ItemCount,
                sourceIsMerged));
        }

        if (!pair.Hidden)
        {
            MergedLists.Hide(pair.Container);
            pair.Hidden = true;
        }

        pair.RememberedOrder = remembered;
        pair.SetSetPiecesSource(pair.SetPieces.SourceData);
        pair.ClearLast();
        pair.ShownItemCount = -1;
    }

    // True when the list (held by the caller) is the given one.
    private static bool SamePointer(Il2CppList? list, Il2CppList? other)
    {
        return list is not null && other is not null && list.Pointer == other.Pointer;
    }

    // True when the address is what the pair's Technical list kept as its data after T7UI's SetList.
    private static bool IsMergedSource(MergedPair pair, IntPtr pointer)
    {
        return pair.MergedSource is not null && pointer == pair.MergedSourcePointer;
    }

    // True when the Technical list still shows a merged list of T7UI's. Every address compared
    // here belongs to a wrapper T7UI holds, so none can have been reused by another object.
    private static bool ShowsOurs(MergedPair pair, Il2CppList? source)
    {
        if (source is null)
        {
            return false;
        }

        IntPtr pointer = source.Pointer;
        return MergedLists.IsOurs(pointer) || IsMergedSource(pair, pointer);
    }

    // The merged list showed in order on screen: the feature has applied, and only then shows OK.
    private static void Confirmed(MergedPair pair)
    {
        pair.ShownItemCount = pair.Technical.ItemCount;
        pair.ShownAt = s_now;
        FeatureTable.MarkOk(FeatureTable.MergedTechnicals);
        if (Once.First("merged " + pair.Place))
        {
            Plugin.L.LogInfo(MergedLines.Merged(pair.Place, pair.TechnicalCount, pair.SetPiecesCount, pair.RememberedOrder));
        }
    }

    // Every 15 frames for a shown pair: did the game change anything by a route the patch does
    // not see? The Technical list no longer shows T7UI's list, or its item count changed; the
    // Set Pieces list has another list; or either of the game's own lists changed in place (its
    // count, first or last item differs from what was merged). Any of these takes the game's
    // lists again and merges again. Only a change without new data (the game put its own items
    // back, or changed T7UI's list) counts toward the loop guard. Bounded: a handful of native
    // reads, and item wrappers come from the interop's pool while the marks hold them.
    private static void CheckChanged(MergedPair pair)
    {
        Il2CppList? technical = pair.Technical.SourceData;
        Il2CppList? setPieces = pair.SetPieces.SourceData;
        bool stillOurs = ShowsOurs(pair, technical);
        bool setPiecesSame = SamePointer(setPieces, pair.SetPiecesSource);
        if (stillOurs
            && setPiecesSame
            && pair.Technical.ItemCount == pair.ShownItemCount
            && pair.TechnicalMark.Matches(pair.TechnicalItems)
            && pair.SetPiecesMark.Matches(pair.SetPiecesItems))
        {
            return;
        }

        if (T7UISettings.DebugLogOn && Once.First("changed " + pair.Place))
        {
            Plugin.L.LogInfo(MergedLines.Changed(pair.Place));
        }

        bool newData = false;
        if (!stillOurs && technical is not null)
        {
            newData |= pair.TechnicalMark.TakeIfChanged(technical);
            pair.TechnicalItems = technical;
        }
        else
        {
            newData |= pair.TechnicalMark.TakeIfChanged(pair.TechnicalItems);
        }

        if (!stillOurs)
        {
            pair.HoldsMerged = false;
        }

        if (!setPiecesSame && setPieces is not null)
        {
            newData |= pair.SetPiecesMark.TakeIfChanged(setPieces);
            pair.SetPiecesItems = setPieces;
        }
        else
        {
            newData |= pair.SetPiecesMark.TakeIfChanged(pair.SetPiecesItems);
        }

        if (pair.Loop.OnChange(newData, s_now, pair.ShownAt))
        {
            GiveUpLoop(pair);
            return;
        }

        StartBind(pair);
    }

    private static void GiveUp(MergedPair pair, string reason)
    {
        _ = pair.Plan.GiveUp(reason);
        _ = Restore(pair);
        LogGivenUp(pair);
    }

    // The loop guard stopped the pair: given back to the game until a quiet spell, when the
    // frame step tries again while tries are left.
    private static void GiveUpLoop(MergedPair pair)
    {
        GiveUp(pair, pair.Loop.Reason ?? MergeLoopGuard.RepeatReason);
    }

    private static void LogGivenUp(MergedPair pair)
    {
        string reason = pair.Plan.Reason ?? "unknown";
        if (Once.First("given up " + pair.Place + " " + reason))
        {
            Plugin.L.LogInfo(MergedLines.GivenUp(pair.Place, reason));
        }
    }

    // Gives the game's own Technical items back and clears T7UI's inline style, each step on
    // its own so one failure never leaves the other undone. The items go back only while the
    // list still shows a merged list of T7UI's: if the game gave it newer items by a route the
    // patch does not see, those stay. Each flag is cleared only after its step went through, so
    // a later restore of a pair still held (give-up, switch-off) tries a failed step again; the
    // fail-safe bounds the tries. True when both went through.
    private static bool Restore(MergedPair pair)
    {
        bool ok = true;
        if (pair.HoldsMerged)
        {
            try
            {
                if (pair.TechnicalItems is not null && ShowsOurs(pair, pair.Technical.SourceData))
                {
                    MergedLists.SetList(pair.Technical, pair.TechnicalItems);
                }

                pair.HoldsMerged = false;
            }
            catch (Exception)
            {
                ok = false;
            }
        }

        if (pair.Hidden)
        {
            try
            {
                MergedLists.Show(pair.Container);
                pair.Hidden = false;
            }
            catch (Exception)
            {
                ok = false;
            }
        }

        return ok;
    }

    private static void ForgetAt(int index)
    {
        MergedPair pair = Pairs[index];
        Pairs.RemoveAt(index);
        _ = ByList.Remove(pair.TechnicalPointer);
        _ = ByList.Remove(pair.SetPiecesPointer);
    }

    // At the pair limit: pairs whose lists left the panel go back to the game and are forgotten.
    private static void DropDetached()
    {
        for (int i = Pairs.Count - 1; i >= 0; i--)
        {
            MergedPair pair = Pairs[i];
            bool gone;
            try
            {
                gone = pair.Technical.panel is null || pair.SetPieces.panel is null;
            }
            catch (Exception)
            {
                gone = true;
            }

            if (gone)
            {
                _ = Restore(pair);
                ForgetAt(i);
            }
        }
    }

    private readonly struct QueuedList
    {
        internal QueuedList(StreamedObjectList list, float since)
        {
            List = list;
            Pointer = list.Pointer;
            Since = since;
        }

        internal StreamedObjectList List { get; }

        internal IntPtr Pointer { get; }

        internal float Since { get; }
    }
}
