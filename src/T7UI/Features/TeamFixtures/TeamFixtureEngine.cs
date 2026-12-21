// SPDX-License-Identifier: GPL-3.0-only
using Il2CppInterop.Runtime.InteropTypes;

using T7UI.Badge;
using T7UI.Core;
using T7UI.Core.Badge;
using T7UI.Core.TeamFixtures;
using T7UI.Features.MatchTiles;
using T7UI.Guard;
using T7UI.Settings;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Features.TeamFixtures;

/// <summary>
/// Team fixtures (REQ-FIX-01 to REQ-FIX-05): the next match of the club's reserve and youth
/// teams as tiles just before the health badge in the game's top bar. The frame step checks the
/// switch every frame and does its work at most once a second, inside the feature's fail-safe:
/// it finds the bar, builds and places the row, binds the texts, reads them back, keeps the full
/// and different reads, and shows from the first as many as fit. A tile shows only once all five
/// texts read in full and held for a step; T7UI never writes to the game's own objects. Main
/// thread only.
/// </summary>
internal static class TeamFixtureEngine
{
    private const double StepSeconds = 1.0;

    // The date box sits in a switch the game binds to the manager's transfer deadline day option,
    // so at times neither it nor its place in the bar is built. While its place is missing,
    // each step looks for it for about the first minute, then one step in thirty, and the feature
    // waits. Steps that find the place without the box inside it count up over the session; the
    // 60th, about a minute in all, counts as a changed bar.
    private const int MaxDateSearches = 60;
    private const int SlowDateSearch = 30;
    private const string DateBoxMissing = "date box or its month text not found in its place in the top bar";
    private const string DateFailedReason = "date not formatted";
    private const string DateReadyFact = "date route ready";
    private const int DebugCount = 9;

    private static readonly Action Step = StepBody;
    private static readonly Action RemoveAll = Remove;
    private static readonly IntervalGate Gate = new(StepSeconds);
    private static readonly int SlotCount = TeamFixturePaths.Slots.Count;
    private static readonly TileRead?[] Reads = new TileRead?[SlotCount];
    private static readonly TileRead?[] LastReads = new TileRead?[SlotCount];
    private static readonly bool[] Kept = new bool[SlotCount];
    private static readonly bool[] ShownNow = new bool[SlotCount];
    private static readonly bool[] Showing = new bool[SlotCount];
    private static readonly List<double> Widths = new(SlotCount);
    private static readonly int[] DebugValues = new int[DebugCount];

    private static VisualElement? s_root;
    private static VisualElement? s_group;
    private static TeamFixtureTiles? s_tiles;
    private static int s_dateSearches;
    private static int s_placeSearches;
    private static bool s_placeSeen;
    private static bool s_dateFailed;
    private static bool s_dateWaitLogged;
    private static bool s_firstShown;
    private static int s_shown;
    private static bool s_debugLogged;
    private static bool s_bindErrorLogged;

    /// <summary>
    /// Checks every type and member the feature uses and sets its remover. Null when all are
    /// there, else the reason the install fails with. Of the match tiles' helper it checks only
    /// the text bindings, so a change to the match screen's icons never switches this feature off.
    /// </summary>
    internal static string? Install()
    {
        string? reason = MatchTileIconPath.ResolveTextBinding() ?? TeamFixtureDate.Resolve() ?? TeamFixtureTiles.Resolve();
        if (reason is null)
        {
            FeatureTable.SetRemover(FeatureTable.TeamFixtures, RemoveAll);
        }

        return reason;
    }

    /// <summary>
    /// Main thread, every frame, inside the feature host's tool guard. Switched off (its own
    /// switch, General.Enabled or the fail-safe): the row goes. Otherwise one step a second runs
    /// through the feature's own fail-safe, so its errors and the forced-error test count against
    /// team-fixtures.
    /// </summary>
    internal static void Tick()
    {
        if (!FeatureTable.IsOn(FeatureTable.TeamFixtures))
        {
            if (s_tiles is not null)
            {
                Remove();
            }

            return;
        }

        if (Gate.TryPass(Time.unscaledTime))
        {
            _ = SafeHook.Run(FeatureTable.TeamFixtures, Step);
        }
    }

    /// <summary>
    /// Takes the row out of the bar and clears every cache (REQ-CORE-08). Safe with nothing
    /// built and more than once; never throws. The step runs from T7UI's frame step, never from
    /// inside a game method, so the row can go at once. The count of tiles shown starts again at
    /// 0 without a line: the row is gone, and the next row's first tiles log their count.
    /// </summary>
    internal static void Remove()
    {
        TeamFixtureTiles? tiles = s_tiles;
        s_tiles = null;
        s_group = null;
        s_root = null;
        s_shown = 0;
        s_debugLogged = false;
        Array.Clear(Reads, 0, Reads.Length);
        Array.Clear(LastReads, 0, LastReads.Length);
        Gate.Reset();
        try
        {
            tiles?.Drop();
        }
        catch (Exception)
        {
            // The feature is off either way; a failed removal must not reach game code.
        }
    }

    private static void StepBody()
    {
        VisualElement? group = Group();
        if (group is null)
        {
            // No game bar on screen (the main menu, a match): a row the bar took with it goes
            // now, so no text stays bound to the old game's data (REQ-CORE-08). A row still in a
            // hidden bar stays until the bar shows again, or until the game builds a new bar
            // without it.
            if (s_tiles is not null && !s_tiles.IsAttached)
            {
                Remove();
            }

            return;
        }

        if (!TeamFixtureDate.IsReady && !PrepareDate())
        {
            return;
        }

        TeamFixtureTiles? tiles = Tiles(group);
        if (tiles is null)
        {
            return;
        }

        int bound = tiles.BindUnbound();
        if (tiles.BindError is not null && !s_bindErrorLogged && T7UISettings.DebugLogOn)
        {
            s_bindErrorLogged = true;
            Plugin.L.LogInfo(DebugLines.Fact(FeatureTable.TeamFixtures, "bind failed: " + tiles.BindError));
        }

        int full = 0;
        for (int i = 0; i < SlotCount; i++)
        {
            TileRead read = tiles.Read(i);
            bool settled = read.Equals(LastReads[i]);
            LastReads[i] = read;
            if (TileRules.IsFull(read))
            {
                full++;
            }

            // A tile starts to show only once its texts held for a whole step, so its width comes
            // from a layout of those texts; a tile already shown stays while its texts change. A
            // tile still settling takes no part, so it never takes the place of a shown tile with
            // the same team.
            Reads[i] = settled || tiles.IsShown(i) ? read : null;
        }

        TileRules.Visible(Reads, Kept);

        Widths.Clear();
        bool measured = true;
        for (int i = 0; i < SlotCount; i++)
        {
            if (Kept[i])
            {
                double width = tiles.Width(i);
                measured &= width > 0 && !double.IsInfinity(width);
                Widths.Add(width);
            }
        }

        double room = Room(group, tiles.Row, out double barStart, out double containerStart, out double share);
        measured &= !double.IsNaN(room);
        int fit = TileFit.Count(room, Widths, TileRoom.Gap);
        LogCounts(bound, full, fit, measured, room, barStart, containerStart, share);

        // Before the first layout, or when the step cannot measure the bar, no new tile shows,
        // and a shown tile stays only while it is still kept (TileFit.Show).
        for (int i = 0; i < SlotCount; i++)
        {
            ShownNow[i] = tiles.IsShown(i);
        }

        TileFit.Show(measured, fit, Kept, ShownNow, Showing);
        Apply(tiles);
    }

    // Each tile shown or measured but hidden, as TileFit.Show decided, in bar order.
    private static void Apply(TeamFixtureTiles tiles)
    {
        int shown = 0;
        for (int i = 0; i < SlotCount; i++)
        {
            bool show = Showing[i];
            tiles.Show(i, show, gapBefore: shown > 0);
            if (show)
            {
                shown++;
            }
        }

        tiles.SetRowGap(shown > 0);
        NoteShown(shown);
    }

    // Honest health (REQ-HEALTH-01): OK once a tile shows. MarkOk on every such step, because a
    // switch change clears the proof; it changes nothing when the feature is already OK.
    private static void NoteShown(int shown)
    {
        if (shown > 0)
        {
            FeatureTable.MarkOk(FeatureTable.TeamFixtures);
            if (!s_firstShown)
            {
                s_firstShown = true;
                Plugin.L.LogInfo(TeamFixtureLines.FirstShown());
            }
        }

        if (shown != s_shown)
        {
            s_shown = shown;
            Plugin.L.LogInfo(TeamFixtureLines.Shown(shown));
        }
    }

    // The date route needs the date box, which is in the bar's layer. While neither the box nor
    // its place is there, later steps look again, slowly after about a minute, with one line in
    // the log; the feature stays not checked yet and shows no tile. A place seen without its box
    // for 60 steps in all, a date box of another shape, or a failed build is final: the feature
    // switches off with a reason.
    private static bool PrepareDate()
    {
        if (s_dateFailed)
        {
            return false;
        }

        int searches = ++s_dateSearches;
        if (!s_placeSeen && searches > MaxDateSearches && searches % SlowDateSearch != 0)
        {
            return false;
        }

        VisualElement? root = Root();
        VisualElement? layer = root is null ? null : TeamFixtureTiles.FindByName(root, BadgeAnchors.TopBarLayer, 1);
        string? failure = null;
        if (layer is not null && TeamFixtureDate.TryPrepare(layer, out failure))
        {
            if (T7UISettings.DebugLogOn)
            {
                Plugin.L.LogInfo(DebugLines.Fact(FeatureTable.TeamFixtures, DateReadyFact));
            }

            return true;
        }

        s_placeSeen = failure is null && layer is not null && TeamFixtureDate.HasPlace(layer);
        if (s_placeSeen && ++s_placeSearches >= MaxDateSearches)
        {
            failure = DateBoxMissing;
        }

        if (failure is null)
        {
            if (searches >= MaxDateSearches && !s_placeSeen && !s_dateWaitLogged)
            {
                s_dateWaitLogged = true;
                Plugin.L.LogWarning(TeamFixtureLines.DateBoxWaiting());
            }

            return false;
        }

        s_dateFailed = true;
        Plugin.L.LogWarning(TeamFixtureLines.DateRouteFailed(failure));
        FeatureTable.ResolveFailed(FeatureTable.TeamFixtures, DateFailedReason);
        return false;
    }

    // The game's own row of bar buttons, cached while it is shown. It never takes the fallback
    // row: without the game's row there are no tiles.
    private static VisualElement? Group()
    {
        VisualElement? group = s_group;
        if (group is not null && HostFinder.IsShown(group))
        {
            return group;
        }

        s_group = null;
        VisualElement? root = Root();
        if (root is null)
        {
            return null;
        }

        VisualElement? host = HostFinder.FindHost(root, BadgePlace.TopBar, out _);
        if (!HostFinder.IsTopBarGroup(host))
        {
            return null;
        }

        s_group = host;
        return host;
    }

    private static VisualElement? Root()
    {
        VisualElement? root = s_root;
        if (root is not null && root.panel is not null)
        {
            return root;
        }

        s_root = HostFinder.FindRoot();
        return s_root;
    }

    // The row, built again when the game rebuilt the bar (a reload) or it left the group, and
    // kept just before the badge.
    private static TeamFixtureTiles? Tiles(VisualElement group)
    {
        TeamFixtureTiles? tiles = s_tiles;
        if (tiles is null || !tiles.IsAttached || !Same(tiles.Row.hierarchy.parent, group))
        {
            tiles?.Drop();
            s_shown = 0;
            tiles = TeamFixtureTiles.Build();
            s_tiles = tiles;
            if (tiles is null)
            {
                return null;
            }
        }

        Place(group, tiles);
        return tiles;
    }

    // Just before the badge, or first when the badge is not in the group. A badge that attached
    // again (after a reload it goes in at index 0) moves the row back before it.
    private static void Place(VisualElement group, TeamFixtureTiles tiles)
    {
        VisualElement row = tiles.Row;
        VisualElement.Hierarchy children = group.hierarchy;
        int badge = IndexOfName(group, BadgeAnchors.BadgeName);
        int index = Same(row.hierarchy.parent, group) ? children.IndexOf(row) : -1;
        if (index >= 0 && index == (badge < 0 ? 0 : badge - 1))
        {
            return;
        }

        row.RemoveFromHierarchy();
        badge = IndexOfName(group, BadgeAnchors.BadgeName);
        children.Insert(badge < 0 ? 0 : badge, row);
        tiles.ResetBindTries();
    }

    // The room left in the bar (TileRoom), from the group's parent (the badge's anchor), its
    // parent (the bar's right part) and the right part's share of the bar's free space. NaN when
    // the bar is not shaped as expected.
    private static double Room(VisualElement group, VisualElement row, out double barStart, out double containerStart, out double share)
    {
        barStart = double.NaN;
        containerStart = double.NaN;
        share = double.NaN;
        VisualElement? container = group.hierarchy.parent;
        VisualElement? bar = container?.hierarchy.parent;
        if (container is null
            || bar is null
            || !string.Equals(container.name, BadgeAnchors.TopBarAnchor, StringComparison.Ordinal)
            || !string.Equals(bar.name, BadgeAnchors.TopBarHost, StringComparison.Ordinal))
        {
            return double.NaN;
        }

        barStart = bar.worldBound.xMin;
        containerStart = container.worldBound.xMin;
        share = Share(bar);
        double rowWidth = row.layout.width + row.resolvedStyle.marginRight;
        return TileRoom.For(barStart, containerStart, rowWidth, share);
    }

    // The layout shares the free space of the bar's row by each part's grow, so the right part's
    // share is its grow over the grow of every part that takes room in that row. It only reads.
    private static double Share(VisualElement bar)
    {
        VisualElement? line = bar.hierarchy.parent;
        if (line is null)
        {
            return double.NaN;
        }

        double total = 0;
        VisualElement.Hierarchy children = line.hierarchy;
        int count = children.childCount;
        for (int i = 0; i < count; i++)
        {
            VisualElement? child = children[i];
            if (child is null)
            {
                continue;
            }

            IResolvedStyle style = child.resolvedStyle;
            if (style.display == DisplayStyle.None || style.position == Position.Absolute)
            {
                continue;
            }

            total += style.flexGrow;
        }

        return TileRoom.Share(bar.resolvedStyle.flexGrow, total);
    }

    // General.DebugLog: one line when a value the fit depends on changes.
    private static void LogCounts(int bound, int full, int fit, bool measured, double room, double barStart, double containerStart, double share)
    {
        if (!T7UISettings.DebugLogOn)
        {
            return;
        }

        bool changed = !s_debugLogged;
        changed |= Note(0, bound);
        changed |= Note(1, full);
        changed |= Note(2, Widths.Count);
        changed |= Note(3, fit);
        changed |= Note(4, measured ? 1 : 0);
        changed |= Note(5, Whole(room));
        changed |= Note(6, Whole(barStart));
        changed |= Note(7, Whole(containerStart));
        changed |= Note(8, Whole(share * 100));
        if (!changed)
        {
            return;
        }

        s_debugLogged = true;
        Plugin.L.LogInfo(DebugLines.Counts(
            FeatureTable.TeamFixtures,
            ("bound", DebugValues[0]),
            ("full", DebugValues[1]),
            ("kept", DebugValues[2]),
            ("fit", DebugValues[3]),
            ("measured", DebugValues[4]),
            ("room", DebugValues[5]),
            ("bar start", DebugValues[6]),
            ("group start", DebugValues[7]),
            ("share %", DebugValues[8])));
    }

    private static bool Note(int index, int value)
    {
        if (DebugValues[index] == value)
        {
            return false;
        }

        DebugValues[index] = value;
        return true;
    }

    // A measure as a whole number for the debug line; not a number shows as 0, with measured 0.
    private static int Whole(double value)
    {
        return double.IsNaN(value) || double.IsInfinity(value)
            ? 0
            : (int)Math.Round(Math.Clamp(value, -1_000_000d, 1_000_000d));
    }

    private static int IndexOfName(VisualElement parent, string name)
    {
        VisualElement.Hierarchy children = parent.hierarchy;
        int count = children.childCount;
        for (int i = 0; i < count; i++)
        {
            VisualElement? child = children[i];
            if (child is not null && string.Equals(child.name, name, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    // Two wrappers of the same game element are different objects, so elements compare by pointer.
    private static bool Same(Il2CppObjectBase? a, Il2CppObjectBase? b)
    {
        return a is not null && b is not null && a.Pointer == b.Pointer;
    }
}
