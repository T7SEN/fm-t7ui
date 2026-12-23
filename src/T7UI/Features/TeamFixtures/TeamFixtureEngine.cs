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
/// plans each team's row and shows as much as fits. A text that is missing or cannot be trusted
/// is a dash and the row stays, so the box is there for as long as the bar is and has room for
/// it. T7UI never writes to the game's own objects. Main thread only.
/// </summary>
internal static class TeamFixtureEngine
{
    private const double StepSeconds = 1.0;

    // The date box sits in a switch the game binds to the manager's transfer deadline day option,
    // so at times it is not built. Each step looks for it for about the first minute, then one
    // step in thirty, and the dates are dashes until it is there.
    private const int MaxDateSearches = 60;
    private const int SlowDateSearch = 30;
    private const string DateReadyFact = "date route ready";

    // Steps without any team before the box shows its row of dashes. A new box has a few steps
    // for the game to fill it first.
    private const int EmptyStepsForDashes = 3;

    // A slot with no names binds them again once in this many binds of its match sign, about
    // every thirty steps.
    private const int SignBindsPerName = 10;

    // The calendar button's child that paints its surface; the box takes its colour first.
    private const string BackgroundBorderName = "BackgroundBorder";

    // The date box's own texts: the month line in the primary text colour, the weekday in the
    // secondary one. On a light title bar the game darkens both only inside the date box.
    private const string PrimaryTextName = "Month";
    private const string SecondaryTextName = "WeekDay";
    private const int DateTextDepth = 4;

    // The look index in the debug line when the date box is not there (the box keeps its colour).
    private const int NoDateBox = -2;
    private const int DebugCount = 17;

    private static readonly Action Step = StepBody;
    private static readonly Action RemoveAll = Remove;
    private static readonly IntervalGate Gate = new(StepSeconds);
    private static readonly int SlotCount = TeamFixturePaths.Slots.Count;
    private static readonly TileRead?[] Reads = new TileRead?[SlotCount];
    private static readonly TileRead?[] LastReads = new TileRead?[SlotCount];
    private static readonly RowPlan[] Plans = new RowPlan[SlotCount];
    private static readonly RowPlan[] KeptPlans = new RowPlan[SlotCount];
    private static readonly bool[] Kept = new bool[SlotCount];
    private static readonly bool[] ShownNow = new bool[SlotCount];
    private static readonly bool[] Showing = new bool[SlotCount];
    private static readonly bool[] Settled = new bool[SlotCount];
    private static readonly bool[] NoMatchNow = new bool[SlotCount];
    private static readonly bool[] NoMatchMeasured = new bool[SlotCount];
    private static readonly bool[] NothingReadLogged = new bool[SlotCount];
    private static readonly int[] NoTeamBinds = new int[SlotCount];
    private static readonly RowWatch[] Missing = New<RowWatch>();
    private static readonly string?[] LoggedTexts = new string?[SlotCount];
    private static readonly string?[] LoggedSizes = new string?[SlotCount];
    private static readonly double[] SizeWidths = new double[BlockFit.Columns];
    private static readonly MatchWatch[] Matches = New<MatchWatch>();
    private static readonly RetryWatch[] Retries = New<RetryWatch>();
    private static readonly RowWatch Rows = new();
    private static readonly List<TilePart> EmptyParts = new();
    private static readonly List<BlockRow> Widths = new(SlotCount);
    private static readonly List<double> Heights = new(SlotCount * BlockFit.Columns);
    private static readonly RgbaColour?[] LookColours = new RgbaColour?[2];
    private static readonly int[] DebugValues = new int[DebugCount];

    private static VisualElement? s_root;
    private static VisualElement? s_group;
    private static TeamFixtureBlock? s_block;
    private static int s_dateSearches;
    private static bool s_dateFailed;
    private static bool s_dateWaitLogged;
    private static bool s_firstShown;
    private static int s_shown;
    private static int s_emptySteps;
    private static BlockPlan s_fit;
    private static bool s_noRoomLogged;
    private static bool s_noMatchLogged;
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
        string? reason;
        try
        {
            reason = MatchTileIconPath.ResolveTextBinding() ?? TeamFixtureDate.Resolve() ?? TeamFixtureBlock.Resolve();
        }
        catch (Exception ex)
        {
            reason = ex.GetType().Name + ": " + ex.Message;
        }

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
    /// lines for a slot that was never read stay logged: once per slot in a game session.
    /// </summary>
    internal static void Remove()
    {
        TeamFixtureBlock? block = s_block;
        s_block = null;
        s_group = null;
        s_root = null;
        ForgetBox();
        s_lookIndex = NoDateBox;
        s_lookRead = null;
        s_look = null;
        TeamFixtureDate.ForgetDateBox();
        s_debugLogged = false;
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

        PrepareDate();
        TeamFixtureBlock block = Block(group);
        block.SetDates();
        int bound = block.BindUnbound();
        if (block.BindError is not null && !s_bindErrorLogged && T7UISettings.DebugLogOn)
        {
            s_bindErrorLogged = true;
            Plugin.L.LogInfo(DebugLines.Fact(FeatureTable.TeamFixtures, "bind failed: " + block.BindError));
        }

        for (int i = 0; i < SlotCount; i++)
        {
            PlanSlot(block, i);
        }

        // Each team's row, once; without any team, a row of dashes keeps the box in place.
        TileRules.Distinct(Reads, Plans, Kept);
        KeepARow();
        bool ready = true;
        for (int i = 0; i < SlotCount; i++)
        {
            KeptPlans[i] = Kept[i] ? Plans[i] : default;
            NoMatchNow[i] = KeptPlans[i].Kind == RowKind.NoMatch;
            if (Kept[i])
            {
                // A place that changes between a text and a dash has its width after the next
                // layout, and a row shows first once its texts held for a step.
                bool changed = block.SetPlan(i, Plans[i]);
                ready &= !changed && (Settled[i] || block.IsShown(i));
            }
        }

        BlockPlan fit = Measure(block, group, bound, ready, out bool measured);

        // Before the first layout, or when the step cannot measure the bar, no new row shows,
        // and a shown row stays only while it is still kept (TileFit.Show).
        for (int i = 0; i < SlotCount; i++)
        {
            ShownNow[i] = block.IsShown(i);
        }

        TileFit.Show(measured, fit.Rows, Kept, ShownNow, Showing);
        if (TileFit.Waits(ready, Kept, ShownNow, Showing))
        {
            return;
        }

        if (measured)
        {
            s_fit = fit;
            Array.Copy(NoMatchNow, NoMatchMeasured, SlotCount);
        }

        Apply(block, measured);
    }

    // One team's texts, whether it has a match, and the row they make.
    private static void PlanSlot(TeamFixtureBlock block, int slot)
    {
        TileRead read = block.Read(slot);
        string? sign = block.MatchSign(slot);
        bool? hadMatch = Matches[slot].HasMatch;
        bool bindSign = Matches[slot].Step(sign, read.Days);
        bool? hasMatch = Matches[slot].HasMatch;
        bool hasTeam = !string.IsNullOrWhiteSpace(read.Label) || !string.IsNullOrWhiteSpace(read.Team);
        if (bindSign && hasTeam)
        {
            block.BindAgain(slot, TilePart.MatchSign);
            if (string.IsNullOrWhiteSpace(sign))
            {
                // The location can stay on a match that is over, and it decides between dashes and
                // the no match text. The names stay when the manager leaves the club: the full
                // name, which nobody sees, is bound again to find that out, and then the short one.
                block.BindAgain(slot, TilePart.Location);
                block.BindAgain(slot, TilePart.Team);
                if (string.IsNullOrWhiteSpace(read.Team))
                {
                    block.BindAgain(slot, TilePart.Label);
                }
            }
        }

        // No names: the club has no such team, or the manager had no club when they were bound. A
        // new club may need a fresh bind, so they get one now and then.
        if (bindSign && !hasTeam && ++NoTeamBinds[slot] >= SignBindsPerName)
        {
            NoTeamBinds[slot] = 0;
            block.BindAgain(slot, TilePart.Label);
            block.BindAgain(slot, TilePart.Team);
        }

        if (hadMatch == false && hasMatch == true)
        {
            // A new match after none: every text about the match is bound afresh, and this step
            // still shows none, because the texts it read are the old match's.
            for (TilePart part = TilePart.Opponent; part < TilePart.MatchSign; part++)
            {
                if (part != TilePart.Team)
                {
                    block.BindAgain(slot, part);
                }
            }

            hasMatch = false;
        }

        TileRules.EmptyParts(read, hasMatch, block.HasDates, EmptyParts);
        if (Retries[slot].Step(EmptyParts))
        {
            for (int i = 0; i < EmptyParts.Count; i++)
            {
                block.BindAgain(slot, EmptyParts[i]);
            }

            if (Retries[slot].IsNew)
            {
                Plugin.L.LogInfo(TeamFixtureLines.BoundAgain(TeamFixturePaths.Slots[slot], EmptyParts));
            }
        }

        RowPlan plan = TileRules.Plan(read, TileRules.SameMatch(read, LastReads[slot]), hasMatch, !string.IsNullOrWhiteSpace(sign));
        Settled[slot] = read.Equals(LastReads[slot]);
        LastReads[slot] = read;
        Reads[slot] = read;
        Plans[slot] = plan;
        NoteTexts(slot, read, sign, hasMatch, plan);

        // A slot the game gave nothing for in about ten seconds gets one line in the normal log,
        // once per slot in a game session. Health does not change; the other rows still show.
        if (Missing[slot].Step(plan.Kind != RowKind.None) && !NothingReadLogged[slot])
        {
            NothingReadLogged[slot] = true;
            Plugin.L.LogInfo(TeamFixtureLines.NothingRead(TeamFixturePaths.Slots[slot]));
        }
    }

    // With no team to show, the first slot shows a row of dashes: at once when a row was shown,
    // else after a few steps.
    private static void KeepARow()
    {
        if (Array.IndexOf(Kept, true) >= 0)
        {
            s_emptySteps = 0;
            return;
        }

        if (++s_emptySteps >= EmptyStepsForDashes || s_shown > 0)
        {
            Plans[0] = RowPlan.DashRow;
            Kept[0] = true;
        }
    }

    // The widths of the kept rows and the tallest height of all of them, which is the height of
    // every row so the columns line up; then the form and the number of rows that fit the bar.
    private static BlockPlan Measure(TeamFixtureBlock block, VisualElement group, int bound, bool ready, out bool measured)
    {
        Widths.Clear();
        Heights.Clear();
        measured = ready;
        for (int i = 0; i < SlotCount; i++)
        {
            for (int column = 0; column < BlockFit.Columns; column++)
            {
                Heights.Add(block.ContentHeight(i, column));
            }

            if (!Kept[i])
            {
                continue;
            }

            BlockRow row = new(
                Plans[i].Kind == RowKind.NoMatch,
                block.ContentWidth(i, 0),
                block.ContentWidth(i, 1),
                block.ContentWidth(i, BlockFit.DateColumn),
                block.ContentWidth(i, BlockFit.DaysColumn));
            measured &= IsReal(row.Team) && IsReal(row.Opponent) && (row.NoMatch || (IsReal(row.Date) && IsReal(row.Days)));
            Widths.Add(row);
            NoteSizes(block, i);
        }

        double rowHeight = BlockFit.RowHeight(Heights);
        block.SetRowHeight(rowHeight);
        block.SetMirrored(IsMirrored(group));
        double room = Room(group, block, out double roomHeight, out double partWidth, out double groupWidth, out double share);
        measured &= !double.IsNaN(room) && IsReal(roomHeight) && IsReal(rowHeight);
        double columnGap = block.ColumnGap;
        double padX = block.PadX;
        double padY = block.PadY;
        BlockPlan fit = BlockFit.Plan(room, roomHeight, Widths, rowHeight, columnGap, padX, padY);
        Look(block, group);
        LogCounts(bound, fit, measured, room, roomHeight, rowHeight, padX, padY, columnGap, partWidth, groupWidth, share, block.IsMirrored);
        return fit;
    }

    // The rows TileFit.Show picked, in the form this step measured or the one BlockFit gives until
    // the next measure; the box shows while any row does.
    private static void Apply(TeamFixtureBlock block, bool measured)
    {
        int shown = 0;
        bool complete = false;
        for (int i = 0; i < SlotCount; i++)
        {
            if (Showing[i])
            {
                shown++;
                complete |= Plans[i].IsComplete;
            }
        }

        block.Arrange(BlockFit.UntilMeasured(s_fit, NoMatchMeasured, NoMatchNow, Showing), Showing);
        block.SetAnyShown(shown > 0);
        NoteShown(shown, complete, measured);
    }

    // Honest health (REQ-HEALTH-01): OK once a row shows with no dash, and back to not checked
    // yet when no row has been like that for a while, with a line that names what is missing.
    // MarkOk on every such step, because a switch change clears the proof; it changes nothing
    // when the feature is already OK. A bar without room says nothing about the feature.
    private static void NoteShown(int shown, bool complete, bool measured)
    {
        if (complete)
        {
            FeatureTable.MarkOk(FeatureTable.TeamFixtures);
            if (!s_firstShown)
            {
                s_firstShown = true;
                Plugin.L.LogInfo(TeamFixtureLines.FirstShown());
            }
        }

        if (measured && Widths.Count > 0 && s_fit.Rows == 0)
        {
            if (!s_noRoomLogged)
            {
                s_noRoomLogged = true;
                Plugin.L.LogInfo(TeamFixtureLines.NoRoom());
            }
        }
        else if (Rows.Step(complete))
        {
            FeatureTable.MarkUnproven(FeatureTable.TeamFixtures);
            string reason = !AnyKeptComplete() ? TeamFixtureLines.Gaps(KeptPlans)
                : measured ? TeamFixtureLines.OutOfRoom
                : TeamFixtureLines.NotMeasured;
            Plugin.L.LogWarning(TeamFixtureLines.NoFullRow(reason));
        }

        if (shown != s_shown)
        {
            s_shown = shown;
            Plugin.L.LogInfo(TeamFixtureLines.Shown(shown));
        }
    }

    private static bool AnyKeptComplete()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (KeptPlans[i].IsComplete)
            {
                return true;
            }
        }

        return false;
    }

    // General.DebugLog: one line each time a team's texts, its match or its row changes, so the log
    // shows what the game gave and what the row made of it.
    private static void NoteTexts(int slot, TileRead read, string? sign, bool? hasMatch, RowPlan plan)
    {
        if (!T7UISettings.DebugLogOn)
        {
            return;
        }

        string text = TeamFixtureLines.Texts(TeamFixturePaths.Slots[slot], read, sign, hasMatch, plan);
        if (!string.Equals(text, LoggedTexts[slot], StringComparison.Ordinal))
        {
            LoggedTexts[slot] = text;
            Plugin.L.LogInfo(DebugLines.Fact(FeatureTable.TeamFixtures, text));
        }
    }

    // General.DebugLog: one line each time a kept row measures differently, so the log shows which
    // place has no size when a row does not show.
    private static void NoteSizes(TeamFixtureBlock block, int slot)
    {
        if (!T7UISettings.DebugLogOn)
        {
            return;
        }

        double height = 0;
        for (int column = 0; column < BlockFit.Columns; column++)
        {
            SizeWidths[column] = block.ContentWidth(slot, column);
            height = Math.Max(height, block.ContentHeight(slot, column));
        }

        string text = TeamFixtureLines.Sizes(TeamFixturePaths.Slots[slot], SizeWidths, height);
        if (!string.Equals(text, LoggedSizes[slot], StringComparison.Ordinal))
        {
            LoggedSizes[slot] = text;
            Plugin.L.LogInfo(DebugLines.Fact(FeatureTable.TeamFixtures, text));
        }
    }

    // Everything the steps remember about one box; a new box starts without it.
    private static void ForgetBox()
    {
        s_shown = 0;
        s_emptySteps = 0;
        s_fit = default;
        s_noRoomLogged = false;
        Rows.Reset();
        for (int i = 0; i < SlotCount; i++)
        {
            Matches[i] = new MatchWatch();
            Retries[i] = new RetryWatch();
            Missing[i].Reset();
        }

        Array.Clear(Reads, 0, SlotCount);
        Array.Clear(LastReads, 0, SlotCount);
        Array.Clear(Plans, 0, SlotCount);
        Array.Clear(LoggedTexts, 0, SlotCount);
        Array.Clear(LoggedSizes, 0, SlotCount);
    }

    private static T[] New<T>()
        where T : new()
    {
        T[] items = new T[SlotCount];
        for (int i = 0; i < items.Length; i++)
        {
            items[i] = new T();
        }

        return items;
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

    // The dates are made from the date box, which is in the bar's layer. While it is not there,
    // later steps look again, slowly after about a minute, with one line in the log. A date box
    // of another shape, or a failed build, is final. Either way the rows show a dash for the date
    // and everything else goes on.
    private static void PrepareDate()
    {
        if (TeamFixtureDate.IsReady || s_dateFailed)
        {
            return;
        }

        int searches = ++s_dateSearches;
        if (searches > MaxDateSearches && searches % SlowDateSearch != 0)
        {
            return;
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
        }
        else if (failure is not null)
        {
            s_dateFailed = true;
            Plugin.L.LogWarning(TeamFixtureLines.DateRouteFailed(failure));
        }
        else if (searches >= MaxDateSearches && !s_dateWaitLogged)
        {
            s_dateWaitLogged = true;
            Plugin.L.LogWarning(TeamFixtureLines.DateBoxWaiting());
        }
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
    private static TeamFixtureBlock Block(VisualElement group)
    {
        TeamFixtureBlock? block = s_block;
        if (block is null || !block.IsAttached || !Same(block.Row.hierarchy.parent, group))
        {
            block?.Drop();
            ForgetBox();
            block = TeamFixtureBlock.Build();
            s_block = block;
            if (TeamFixtureNoMatch.Failure is { } failure && !s_noMatchLogged)
            {
                s_noMatchLogged = true;
                Plugin.L.LogWarning(TeamFixtureLines.NoMatchTextFailed(failure));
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
    private static double Room(VisualElement group, TeamFixtureBlock block, out double roomHeight, out double partWidth, out double groupWidth, out double share)
    {
        roomHeight = double.NaN;
        partWidth = double.NaN;
        groupWidth = double.NaN;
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
        partWidth = bar.layout.width;
        groupWidth = container.layout.width;
        share = Share(bar);
        VisualElement row = block.Row;
        IResolvedStyle style = row.resolvedStyle;
        double boxWidth = block.AnyShown ? row.layout.width + style.marginLeft + style.marginRight : 0;
        return TileRoom.For(partWidth, groupWidth, boxWidth, share);
    }

    // In a language read from right to left the game reverses its rows, the group's among them,
    // so the box follows the group.
    private static bool IsMirrored(VisualElement group)
    {
        return group.resolvedStyle.flexDirection == FlexDirection.RowReverse;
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
    private static void LogCounts(int bound, BlockPlan fit, bool measured, double room, double roomHeight, double rowHeight, double padX, double padY, double columnGap, double partWidth, double groupWidth, double share, bool mirrored)
    {
        if (!T7UISettings.DebugLogOn)
        {
            return;
        }

        bool changed = !s_debugLogged;
        changed |= Note(0, bound);
        changed |= Note(1, (int)fit.Form);
        changed |= Note(2, Widths.Count);
        changed |= Note(3, fit.Rows);
        changed |= Note(4, measured ? 1 : 0);
        changed |= Note(5, Whole(room));
        changed |= Note(6, Whole(roomHeight));
        changed |= Note(7, Whole(rowHeight));
        changed |= Note(8, Whole(padX));
        changed |= Note(9, Whole(padY));
        changed |= Note(10, Whole(columnGap));
        changed |= Note(11, s_lookIndex);
        changed |= Note(12, Whole(partWidth));
        changed |= Note(13, Whole(groupWidth));
        changed |= Note(14, Whole(share * 100));
        changed |= Note(15, Whole(fit.Overlap * 10));
        changed |= Note(16, mirrored ? 1 : 0);
        if (!changed)
        {
            return;
        }

        s_debugLogged = true;
        Plugin.L.LogInfo(DebugLines.Counts(
            FeatureTable.TeamFixtures,
            ("bound", DebugValues[0]),
            ("form", DebugValues[1]),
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
            ("bar width", DebugValues[12]),
            ("group width", DebugValues[13]),
            ("share %", DebugValues[14]),
            ("overlap x10", DebugValues[15]),
            ("mirrored", DebugValues[16])));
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
