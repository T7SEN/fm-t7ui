// SPDX-License-Identifier: GPL-3.0-only
using Il2CppInterop.Runtime.InteropTypes;

using T7UI.Badge;
using T7UI.Core;
using T7UI.Core.Badge;
using T7UI.Core.Settings;
using T7UI.Core.TeamFixtures;
using T7UI.Features.MatchTiles;
using T7UI.Guard;
using T7UI.Settings;

using UnityEngine;
using UnityEngine.UIElements;

namespace T7UI.Features.TeamFixtures;

/// <summary>
/// Team fixtures (REQ-FIX-01 to REQ-FIX-05): the next match of the club's reserve and youth
/// teams as rows of one box just before the health badge in the game's top bar. The frame step
/// checks the switch every frame and does its work at most once a second, inside the feature's
/// fail-safe: it finds the bar, builds and places the box, binds the texts, reads them back,
/// keeps the full and different reads, and shows from the first as many rows as fit. A row shows
/// only once all five texts read in full and held for a step; T7UI never writes to the game's
/// own objects. Main thread only.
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

    // Marks a slot whose date the debug log has not shown yet. A real date text is never a lone
    // null character, so a date that is empty from the start still gets its line.
    private const string DateNotLogged = "\0";

    // The calendar button's child that paints its surface; the box takes its colour first.
    private const string BackgroundBorderName = "BackgroundBorder";

    // The date box's own texts: the month line in the primary text colour, the weekday in the
    // secondary one. On a light title bar the game darkens both only inside the date box.
    private const string PrimaryTextName = "Month";
    private const string SecondaryTextName = "WeekDay";
    private const int DateTextDepth = 4;

    // The look index in the debug line when the date box is not there (the box keeps its colour).
    private const int NoDateBox = -2;
    private const int DebugCount = 15;

    private static readonly Action Step = StepBody;
    private static readonly Action RemoveAll = Remove;
    private static readonly IntervalGate Gate = new(StepSeconds);
    private static readonly int SlotCount = TeamFixturePaths.Slots.Count;
    private static readonly TileRead?[] Reads = new TileRead?[SlotCount];
    private static readonly TileRead?[] LastReads = new TileRead?[SlotCount];
    private static readonly bool[] Kept = new bool[SlotCount];
    private static readonly bool[] ShownNow = new bool[SlotCount];
    private static readonly bool[] Showing = new bool[SlotCount];
    private static readonly bool[] NothingReadLogged = new bool[SlotCount];
    private static readonly string?[] LoggedDates = NewLoggedDates();
    private static readonly DateWatch DateWatcher = new();
    private static readonly List<double> Widths = new(SlotCount * BlockFit.Columns);
    private static readonly List<double> Heights = new(SlotCount * BlockFit.Columns);
    private static readonly RgbaColour?[] LookColours = new RgbaColour?[2];
    private static readonly int[] DebugValues = new int[DebugCount];

    private static VisualElement? s_root;
    private static VisualElement? s_group;
    private static TeamFixtureBlock? s_block;
    private static int s_dateSearches;
    private static int s_placeSearches;
    private static bool s_placeSeen;
    private static bool s_dateFailed;
    private static bool s_dateWaitLogged;
    private static bool s_firstShown;
    private static int s_shown;
    private static int s_lookIndex = NoDateBox;
    private static BoxLookRead? s_lookRead;
    private static BoxLookRead? s_look;
    private static bool s_debugLogged;
    private static bool s_bindErrorLogged;

    /// <summary>
    /// Checks every type and member the feature uses and sets its remover. Null when all are
    /// there, else the reason the install fails with. Of the match tiles' helper it checks only
    /// the text bindings, so a change to the match screen's icons never switches this feature off.
    /// </summary>
    internal static string? Install()
    {
        string? reason = MatchTileIconPath.ResolveTextBinding() ?? TeamFixtureDate.Resolve() ?? TeamFixtureBlock.Resolve();
        if (reason is null)
        {
            FeatureTable.SetRemover(FeatureTable.TeamFixtures, RemoveAll);
        }

        return reason;
    }

    /// <summary>
    /// Main thread, every frame, inside the feature host's tool guard. Switched off (its own
    /// switch, General.Enabled or the fail-safe): the box goes. Otherwise one step a second runs
    /// through the feature's own fail-safe, so its errors and the forced-error test count against
    /// team-fixtures.
    /// </summary>
    internal static void Tick()
    {
        if (!FeatureTable.IsOn(FeatureTable.TeamFixtures))
        {
            if (s_block is not null)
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
    /// Takes the box out of the bar and clears every cache (REQ-CORE-08). Safe with nothing
    /// built and more than once; never throws. The step runs from T7UI's frame step, never from
    /// inside a game method, so the box can go at once. The count of rows shown starts again at
    /// 0 without a line: the box is gone, and the next box's first rows log their count. The
    /// lines for a slot that was never read stay logged: once per slot in a game session. The
    /// count of steps without a date starts again too.
    /// </summary>
    internal static void Remove()
    {
        TeamFixtureBlock? block = s_block;
        s_block = null;
        s_group = null;
        s_root = null;
        s_shown = 0;
        DateWatcher.Reset();
        Array.Fill(LoggedDates, DateNotLogged);
        s_lookIndex = NoDateBox;
        s_lookRead = null;
        s_look = null;
        TeamFixtureDate.ForgetDateBox();
        s_debugLogged = false;
        Array.Clear(Reads, 0, Reads.Length);
        Array.Clear(LastReads, 0, LastReads.Length);
        Gate.Reset();
        try
        {
            block?.Drop();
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
            // No game bar on screen (the main menu, a match): a box the bar took with it goes
            // now, so no text stays bound to the old game's data (REQ-CORE-08). A box still in a
            // hidden bar stays until the bar shows again, or until the game builds a new bar
            // without it.
            if (s_block is not null && !s_block.IsAttached)
            {
                Remove();
            }

            return;
        }

        if (!TeamFixtureDate.IsReady && !PrepareDate())
        {
            return;
        }

        TeamFixtureBlock? block = Block(group);
        if (block is null)
        {
            return;
        }

        int bound = block.BindUnbound();
        if (block.BindError is not null && !s_bindErrorLogged && T7UISettings.DebugLogOn)
        {
            s_bindErrorLogged = true;
            Plugin.L.LogInfo(DebugLines.Fact(FeatureTable.TeamFixtures, "bind failed: " + block.BindError));
        }

        NoteNothingRead(block);

        int full = 0;
        bool dateMissing = false;
        for (int i = 0; i < SlotCount; i++)
        {
            TileRead read = block.Read(i);
            bool settled = read.Equals(LastReads[i]);
            LastReads[i] = read;
            if (TileRules.IsFull(read))
            {
                full++;
            }

            dateMissing |= TileRules.DateOnlyMissing(read);
            NoteDate(i, read.Date);

            // A row starts to show only once its texts held for a whole step, so its width comes
            // from a layout of those texts; a row already shown stays while its texts change. A
            // row still settling takes no part, so it never takes the place of a shown row with
            // the same team.
            Reads[i] = settled || block.IsShown(i) ? read : null;
        }

        if (DateWatcher.Step(dateMissing, full > 0))
        {
            // The feature switches off with the date format in its reason, and the remover takes
            // the box out, so the step stops here.
            FeatureTable.ResolveFailed(FeatureTable.TeamFixtures, TeamFixtureLines.DateNotFilled(TeamFixturePaths.DateFormat));
            return;
        }

        TileRules.Visible(Reads, Kept);

        // The widths of the kept rows, and the text heights of every row, shown or not: the
        // tallest text is the height of every row, so the columns line up.
        Widths.Clear();
        Heights.Clear();
        bool measured = true;
        for (int i = 0; i < SlotCount; i++)
        {
            for (int column = 0; column < BlockFit.Columns; column++)
            {
                Heights.Add(block.TextHeight(i, column));
                if (Kept[i])
                {
                    double width = block.CellWidth(i, column);
                    measured &= IsReal(width);
                    Widths.Add(width);
                }
            }
        }

        double rowHeight = BlockFit.RowHeight(Heights);
        block.SetRowHeight(rowHeight);
        double room = Room(group, block, out double roomHeight, out double barStart, out double containerStart, out double share);
        measured &= !double.IsNaN(room) && IsReal(roomHeight) && IsReal(rowHeight);
        double columnGap = block.ColumnGap;
        double padX = block.PadX;
        double padY = block.PadY;
        int fit = BlockFit.Count(room, roomHeight, Widths, rowHeight, columnGap, padX, padY);
        Look(block, group);
        LogCounts(bound, full, fit, measured, room, roomHeight, rowHeight, padX, padY, columnGap, barStart, containerStart, share);

        // Before the first layout, or when the step cannot measure the bar, no new row shows,
        // and a shown row stays only while it is still kept (TileFit.Show).
        for (int i = 0; i < SlotCount; i++)
        {
            ShownNow[i] = block.IsShown(i);
        }

        TileFit.Show(measured, fit, Kept, ShownNow, Showing);
        Apply(block);
    }

    // Each row shown or measured but hidden, as TileFit.Show decided; the box shows while any
    // row does.
    private static void Apply(TeamFixtureBlock block)
    {
        int shown = 0;
        for (int i = 0; i < SlotCount; i++)
        {
            bool show = Showing[i];
            block.ShowRow(i, show);
            if (show)
            {
                shown++;
            }
        }

        block.SetAnyShown(shown > 0);
        NoteShown(shown);
    }

    // Honest health (REQ-HEALTH-01): OK once a row shows. MarkOk on every such step, because a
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

    private static string?[] NewLoggedDates()
    {
        string?[] dates = new string?[SlotCount];
        Array.Fill(dates, DateNotLogged);
        return dates;
    }

    // General.DebugLog: one line each time a slot's date text changes, so the log shows what the
    // game's function gave (nothing, its format left as it is, or a date).
    private static void NoteDate(int slot, string? date)
    {
        if (!T7UISettings.DebugLogOn || string.Equals(date, LoggedDates[slot], StringComparison.Ordinal))
        {
            return;
        }

        LoggedDates[slot] = date;
        Plugin.L.LogInfo(DebugLines.Fact(FeatureTable.TeamFixtures, TeamFixturePaths.Name(TeamFixturePaths.Slots[slot]) + " date: " + (date ?? "none")));
    }

    // A slot whose texts the game still will not bind once the first bind tries are done gets
    // one line in the normal log, once per slot in a game session: the club has no such team,
    // the team has no next match, or a game update renamed a path. Health does not change; the
    // other rows still show.
    private static void NoteNothingRead(TeamFixtureBlock block)
    {
        if (!block.BindTriesDone)
        {
            return;
        }

        for (int i = 0; i < SlotCount; i++)
        {
            if (!NothingReadLogged[i] && block.IsUnbound(i))
            {
                NothingReadLogged[i] = true;
                Plugin.L.LogInfo(TeamFixtureLines.NothingRead(TeamFixturePaths.Slots[i]));
            }
        }
    }

    // The box copies the game's date box. Its background is the colour of the calendar button's
    // BackgroundBorder child, or the button's own when the child has none (BoxLook), with the
    // corner radius of the one picked. Its texts take the colours of the date box's two texts,
    // which follow a light title bar. A new look goes on only when two steps in a row read the
    // same, so a short hover over the date box, or the colour fade after it, never reaches the
    // box. SetLook and SetTextColours write only on a change. While the date box is missing the
    // box keeps its look, and a box built again gets the last look straight away (Block).
    private static void Look(TeamFixtureBlock block, VisualElement group)
    {
        VisualElement? anchor = group.hierarchy.parent;
        VisualElement? dateBox = anchor is null ? null : TeamFixtureDate.CurrentDateBox(anchor);
        VisualElement? button = dateBox?.hierarchy.parent;
        if (dateBox is null || button is null)
        {
            s_lookIndex = NoDateBox;
            s_lookRead = null;
            return;
        }

        VisualElement? border = TeamFixtureBlock.FindByName(button, BackgroundBorderName, 1);
        LookColours[0] = border is null ? null : BadgeStyle.ToRgbaColour(border.resolvedStyle.backgroundColor, 1f);
        LookColours[1] = BadgeStyle.ToRgbaColour(button.resolvedStyle.backgroundColor, 1f);
        int index = BoxLook.IndexOf(LookColours);
        s_lookIndex = index;
        VisualElement? picked = index switch
        {
            0 => border,
            1 => button,
            _ => null,
        };
        BoxLookRead read = new(
            index < 0 ? null : LookColours[index],
            picked is null ? 0f : picked.resolvedStyle.borderTopLeftRadius,
            TextColour(dateBox, PrimaryTextName),
            TextColour(dateBox, SecondaryTextName));
        bool held = s_lookRead == read;
        s_lookRead = read;
        if (held)
        {
            s_look = read;
            ApplyLook(block, read);
        }
    }

    private static void ApplyLook(TeamFixtureBlock block, BoxLookRead look)
    {
        block.SetLook(look.Background, look.Radius);
        block.SetTextColours(look.Primary, look.Secondary);
    }

    // The colour of one of the date box's texts; null when it is not there or draws nothing, so
    // T7UI's texts keep the game's class colour.
    private static RgbaColour? TextColour(VisualElement dateBox, string name)
    {
        VisualElement? text = TeamFixtureBlock.FindByName(dateBox, name, DateTextDepth);
        if (text is null)
        {
            return null;
        }

        RgbaColour colour = BadgeStyle.ToRgbaColour(text.resolvedStyle.color, 1f);
        return colour.A > 0 ? colour : null;
    }

    // The date route needs the date box, which is in the bar's layer. While neither the box nor
    // its place is there, later steps look again, slowly after about a minute, with one line in
    // the log; the feature stays not checked yet and shows no row. A place seen without its box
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
        VisualElement? layer = root is null ? null : TeamFixtureBlock.FindByName(root, BadgeAnchors.TopBarLayer, 1);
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
    // row: without the game's row there is no box.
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

    // The box, built again when the game rebuilt the bar (a reload) or it left the group, and
    // kept just before the badge.
    private static TeamFixtureBlock? Block(VisualElement group)
    {
        TeamFixtureBlock? block = s_block;
        if (block is null || !block.IsAttached || !Same(block.Row.hierarchy.parent, group))
        {
            block?.Drop();
            s_shown = 0;
            block = TeamFixtureBlock.Build();
            s_block = block;
            if (block is null)
            {
                return null;
            }

            if (s_look is { } look)
            {
                ApplyLook(block, look);
            }
        }

        Place(group, block);
        return block;
    }

    // Just before the badge, or first when the badge is not in the group. A badge that attached
    // again (after a reload it goes in at index 0) moves the box back before it.
    private static void Place(VisualElement group, TeamFixtureBlock block)
    {
        VisualElement row = block.Row;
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
        block.ResetBindTries();
    }

    // The room left in the bar (TileRoom), from the group's parent (the badge's anchor), its
    // parent (the bar's right part) and the right part's share of the bar's free space. The room
    // height is the right part's height: it stretches to the bar's line, while the anchor is only
    // as high as its content. While no row shows the box is absolute and takes no room, so it
    // counts as 0 wide. NaN when the bar is not shaped as expected.
    private static double Room(VisualElement group, TeamFixtureBlock block, out double roomHeight, out double barStart, out double containerStart, out double share)
    {
        roomHeight = double.NaN;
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

        roomHeight = bar.layout.height;
        barStart = bar.worldBound.xMin;
        containerStart = container.worldBound.xMin;
        share = Share(bar);
        VisualElement row = block.Row;
        double rowWidth = block.AnyShown ? row.layout.width + row.resolvedStyle.marginRight : 0;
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

    // General.DebugLog: one line when a value the fit or the look depends on changes, so a step
    // can be read from the log alone.
    private static void LogCounts(int bound, int full, int fit, bool measured, double room, double roomHeight, double rowHeight, double padX, double padY, double columnGap, double barStart, double containerStart, double share)
    {
        if (!T7UISettings.DebugLogOn)
        {
            return;
        }

        bool changed = !s_debugLogged;
        changed |= Note(0, bound);
        changed |= Note(1, full);
        changed |= Note(2, Widths.Count / BlockFit.Columns);
        changed |= Note(3, fit);
        changed |= Note(4, measured ? 1 : 0);
        changed |= Note(5, Whole(room));
        changed |= Note(6, Whole(roomHeight));
        changed |= Note(7, Whole(rowHeight));
        changed |= Note(8, Whole(padX));
        changed |= Note(9, Whole(padY));
        changed |= Note(10, Whole(columnGap));
        changed |= Note(11, s_lookIndex);
        changed |= Note(12, Whole(barStart));
        changed |= Note(13, Whole(containerStart));
        changed |= Note(14, Whole(share * 100));
        if (!changed)
        {
            return;
        }

        s_debugLogged = true;
        Plugin.L.LogInfo(DebugLines.Counts(
            FeatureTable.TeamFixtures,
            ("bound", DebugValues[0]),
            ("full", DebugValues[1]),
            ("kept rows", DebugValues[2]),
            ("fit rows", DebugValues[3]),
            ("measured", DebugValues[4]),
            ("room", DebugValues[5]),
            ("room height", DebugValues[6]),
            ("row height", DebugValues[7]),
            ("padding x", DebugValues[8]),
            ("padding y", DebugValues[9]),
            ("column gap", DebugValues[10]),
            ("look", DebugValues[11]),
            ("bar start", DebugValues[12]),
            ("group start", DebugValues[13]),
            ("share %", DebugValues[14])));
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

    private static bool IsReal(double value)
    {
        return value > 0 && !double.IsInfinity(value);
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

    // One read of the date box's look: the box's background and corner radius, and the primary
    // and secondary text colours.
    private readonly record struct BoxLookRead(RgbaColour? Background, float Radius, RgbaColour? Primary, RgbaColour? Secondary);
}
