// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;

using HarmonyLib;

using SI.Bindable;

using T7UI.Badge;
using T7UI.Core.Settings;
using T7UI.Core.TeamFixtures;
using T7UI.Features.MatchTiles;

using UnityEngine.UIElements;

namespace T7UI.Features.TeamFixtures;

/// <summary>
/// The box of team fixtures T7UI puts in the game's top bar (REQ-FIX-01 to REQ-FIX-04): one row
/// per slot in four columns (Team, Opponent with the venue in brackets, Date, Days). Every word is
/// one of the game's own texts: each binds the game's data through the game's own TextBinding and
/// the game fills it in its language. The brackets and the dashes are T7UI's only characters.
/// Each row also has five texts nobody sees, which say whether the others can be trusted.
/// A place in a column is a cell with the row's height, a holder and the content inside it. The
/// cell of a shown row always stays in its column, empty or not, so the rows line up. The holder
/// takes its content out of the column when it is not shown, and the content can still be
/// measured there. The box takes its colours from the game's date box at runtime (SetLook,
/// SetTextColours) and its spacing from the game's classes. Main thread only.
/// </summary>
internal sealed class TeamFixtureBlock
{
    /// <summary>The box's element name.</summary>
    internal const string RowName = "t7ui-team-fixtures";

    private const int PartCount = 10;
    private const int NoMatchText = PartCount;
    private const int TextsPerSlot = PartCount + 1;
    private const int Columns = BlockFit.Columns;
    private const int OpponentColumn = 1;
    private const int MaxBindTries = 5;

    // After the first tries, a text still unbound (a team the club adds later, or one the game
    // unbound) gets one more pass every half minute of steps.
    private const int SlowBindStep = 30;

    // A holder taken out of its column gets this width, so Unity's layout never cuts its content
    // to the column's width. It is more than the bar's room at 1920×1080, so a content this long
    // could never fit anyway.
    private const float FreeWidth = 1000f;

    // The same for its height: a hidden row's cell is empty and 0 high, and a holder that took its
    // height from it would leave the content with none.
    private const float FreeHeight = 200f;

    private const string TitleClass = "thematic-xs";
    private const string BodyClass = "body-sm";
    private const string SecondaryClass = "global-text-secondary";
    private const string EllipsisClass = "content-ellipsis";
    private const string GapClass = "margin-right-global-gap-small";
    private const string PadXClass = "padding-horizontal-global-padding-small";
    private const string PadYClass = "padding-vertical-global-padding-extra-small";
    private const string OpenBracket = "(";
    private const string CloseBracket = ")";
    private const string Dash = "-";

    private static readonly string[] ColumnNames = { "team", "opponent", "date", "days" };

    private static StyleEnum<Position> s_absolute = null!;
    private static StyleEnum<Position> s_relative = null!;
    private static StyleEnum<Visibility> s_hidden = null!;
    private static StyleEnum<Visibility> s_visible = null!;
    private static StyleEnum<Visibility> s_asParent = null!;
    private static StyleLength s_gap;
    private static StyleLength s_none;
    private static StyleLength s_freeWidth;
    private static StyleLength s_freeHeight;
    private static StyleLength s_noLength;
    private static StyleColor s_noColour;

    private readonly VisualElement[] _columns = new VisualElement[Columns];
    private readonly bool[] _columnGaps = { true, true, true, false };
    private readonly Slot[] _slots;
    private bool _anyShown;
    private bool _hasDates;
    private float _rowHeight = float.NaN;
    private float _opponentMinimum;
    private RgbaColour? _colour;
    private float _radius = float.NaN;
    private RgbaColour? _primary;
    private RgbaColour? _secondary;
    private int _bindTries;
    private int _slowBindWait;

    private TeamFixtureBlock(VisualElement row, int slots)
    {
        Row = row;
        _slots = new Slot[slots];
    }

    // Where a holder's content is: out of the column and hidden, in the column, or shown across
    // the columns after it without taking room in its own.
    private enum Place
    {
        Out,
        InColumn,
        Across,
    }

    /// <summary>The box element.</summary>
    internal VisualElement Row { get; }

    /// <summary>True while the box is in a live panel.</summary>
    internal bool IsAttached => Row.panel is not null;

    /// <summary>True while a row shows; otherwise the box is hidden and takes no room.</summary>
    internal bool AnyShown => _anyShown;

    /// <summary>True once every date text has its binding.</summary>
    internal bool HasDates => _hasDates;

    /// <summary>
    /// The first error a bind gave since the box was built, for the debug log; null when none.
    /// </summary>
    internal string? BindError { get; private set; }

    /// <summary>
    /// The space between two columns, from the first column, which always keeps its gap class. It
    /// reads both of that column's side margins, as some of the game's style sheets put that
    /// class's margin on the left.
    /// </summary>
    internal double ColumnGap
    {
        get
        {
            IResolvedStyle style = _columns[0].resolvedStyle;
            return style.marginLeft + style.marginRight;
        }
    }

    /// <summary>True while the box runs from right to left, as the game's bar does then.</summary>
    internal bool IsMirrored { get; private set; }

    /// <summary>The box's padding left and right, from the game's class.</summary>
    internal double PadX
    {
        get
        {
            IResolvedStyle style = Row.resolvedStyle;
            return style.paddingLeft + style.paddingRight;
        }
    }

    /// <summary>The box's padding top and bottom, from the game's class.</summary>
    internal double PadY
    {
        get
        {
            IResolvedStyle style = Row.resolvedStyle;
            return style.paddingTop + style.paddingBottom;
        }
    }

    /// <summary>
    /// Checks the text members the box uses and makes the style values once. Null when all are
    /// there, else a short reason; the install then fails with it.
    /// </summary>
    internal static string? Resolve()
    {
        try
        {
            string? missing = Need(AccessTools.Constructor(typeof(SIText), Type.EmptyTypes), "SIText()")
                ?? Need(AccessTools.PropertySetter(typeof(SIText), nameof(SIText.TextBinding)), "SIText.TextBinding")
                ?? Need(AccessTools.PropertySetter(typeof(SIText), nameof(SIText.IgnoreEmbeddedDataStyling)), "SIText.IgnoreEmbeddedDataStyling")
                ?? Need(AccessTools.Property(typeof(SIText), nameof(SIText.m_bindingHandler)), "SIText.m_bindingHandler")
                ?? Need(AccessTools.Property(typeof(IBindingHandler), nameof(IBindingHandler.IsBound)), "IBindingHandler.IsBound")
                ?? Need(AccessTools.Method(typeof(SIText), nameof(SIText.BindToData), Type.EmptyTypes), "SIText.BindToData")
                ?? Need(AccessTools.Method(typeof(SIText), nameof(SIText.UnbindFromData), Type.EmptyTypes), "SIText.UnbindFromData");
            if (missing is not null)
            {
                return missing;
            }

            s_absolute = new StyleEnum<Position>(Position.Absolute);
            s_relative = new StyleEnum<Position>(Position.Relative);
            s_hidden = new StyleEnum<Visibility>(Visibility.Hidden);
            s_visible = new StyleEnum<Visibility>(Visibility.Visible);
            s_asParent = new StyleEnum<Visibility>(StyleKeyword.Null);
            s_gap = new StyleLength((float)TileRoom.Gap);
            s_none = new StyleLength(0f);
            s_freeWidth = new StyleLength(FreeWidth);
            s_freeHeight = new StyleLength(FreeHeight);
            s_noLength = new StyleLength(StyleKeyword.Null);
            s_noColour = new StyleColor(StyleKeyword.Null);
            return null;
        }
        catch (Exception ex)
        {
            return ex.GetType().Name + ": " + ex.Message;
        }
    }

    /// <summary>
    /// Builds the box hidden, with every row hidden. Each text gets the binding of its path; the
    /// dates wait for <see cref="SetDates"/>.
    /// </summary>
    internal static TeamFixtureBlock Build()
    {
        VisualElement row = new();
        row.name = RowName;
        row.pickingMode = PickingMode.Ignore;
        row.style.flexDirection = FlexDirection.Row;
        row.style.flexShrink = 0f;
        row.style.alignSelf = Align.Center;
        row.style.position = s_absolute;
        row.style.visibility = s_hidden;
        row.style.marginLeft = s_none;
        row.style.marginRight = s_none;
        row.AddToClassList(PadXClass);
        row.AddToClassList(PadYClass);

        IReadOnlyList<TeamSlot> slots = TeamFixturePaths.Slots;
        TeamFixtureBlock block = new(row, slots.Count);
        for (int c = 0; c < Columns; c++)
        {
            block._columns[c] = Column(c);
            row.hierarchy.Add(block._columns[c]);
        }

        for (int i = 0; i < slots.Count; i++)
        {
            block._slots[i] = new Slot(slots[i], block._columns, row);
        }

        return block;
    }

    /// <summary>
    /// The first element with the name under the parent, searched to the given depth (1 is the
    /// parent's own children). Null when there is none.
    /// </summary>
    internal static VisualElement? FindByName(VisualElement parent, string name, int depth)
    {
        VisualElement.Hierarchy children = parent.hierarchy;
        int count = children.childCount;
        for (int i = 0; i < count; i++)
        {
            VisualElement? child = children[i];
            if (child is null)
            {
                continue;
            }

            if (string.Equals(child.name, name, StringComparison.Ordinal))
            {
                return child;
            }

            if (depth > 1)
            {
                VisualElement? found = FindByName(child, name, depth - 1);
                if (found is not null)
                {
                    return found;
                }
            }
        }

        return null;
    }

    /// <summary>A new build or move: the texts get a fresh set of bind tries.</summary>
    internal void ResetBindTries()
    {
        _bindTries = 0;
        _slowBindWait = 0;
    }

    /// <summary>
    /// Gives every date text its binding once TeamFixtureDate has them. Until then a date text
    /// has none and its row shows a dash there.
    /// </summary>
    internal void SetDates()
    {
        if (_hasDates || !TeamFixtureDate.IsReady)
        {
            return;
        }

        IReadOnlyList<TeamSlot> slots = TeamFixturePaths.Slots;
        for (int i = 0; i < _slots.Length; i++)
        {
            string path = TeamFixturePaths.For(slots[i], TilePart.Date);
            _slots[i].SetBinding((int)TilePart.Date, TeamFixtureDate.For(path) ?? throw new InvalidOperationException("no date binding for " + path));
        }

        _hasDates = true;
        ResetBindTries();
    }

    /// <summary>
    /// Binds every text not yet bound: on five steps after a build or move, then on one step in
    /// thirty. A bind that throws (a path through a team the club does not have, for one) is not
    /// a feature error: that text stays unbound. A pass that ends with every text bound starts
    /// the tries again, so a text the game unbinds later gets the quick passes. Returns how many
    /// texts are bound.
    /// </summary>
    internal int BindUnbound()
    {
        bool tryBind = _bindTries < MaxBindTries;
        if (!tryBind && ++_slowBindWait >= SlowBindStep)
        {
            _slowBindWait = 0;
            tryBind = true;
        }

        int bound = 0;
        int wanted = 0;
        for (int i = 0; i < _slots.Length; i++)
        {
            Slot slot = _slots[i];
            for (int part = 0; part < TextsPerSlot; part++)
            {
                if (!slot.HasBinding[part])
                {
                    continue;
                }

                wanted++;
                SIText text = slot.Texts[part];
                if (tryBind && !MatchTileParts.IsTextBound(text))
                {
                    Bind(text, again: false);
                }

                if (MatchTileParts.IsTextBound(text))
                {
                    bound++;
                }
            }
        }

        if (bound == wanted)
        {
            ResetBindTries();
        }
        else if (tryBind)
        {
            _bindTries++;
        }

        return bound;
    }

    /// <summary>
    /// Unbinds one of a team's texts and binds it again, so the game reads its data afresh.
    /// </summary>
    internal void BindAgain(int slot, TilePart part)
    {
        if (_slots[slot].HasBinding[(int)part])
        {
            Bind(_slots[slot].Texts[(int)part], again: true);
        }
    }

    /// <summary>
    /// The texts of a slot as the game shows them; a text not bound reads as null.
    /// </summary>
    internal TileRead Read(int slot)
    {
        Slot team = _slots[slot];
        return new TileRead(
            team.TextOf((int)TilePart.Label),
            team.TextOf((int)TilePart.Opponent),
            team.TextOf((int)TilePart.Venue),
            team.TextOf((int)TilePart.Days),
            team.TextOf((int)TilePart.Date))
        {
            Team = team.TextOf((int)TilePart.Team),
            Location = team.TextOf((int)TilePart.Location),
            HomeTeam = team.TextOf((int)TilePart.HomeTeam),
            OpponentLocation = team.TextOf((int)TilePart.OpponentLocation),
            NoMatch = team.TextOf(NoMatchText),
        };
    }

    /// <summary>The slot's match sign (TilePart.MatchSign); null while it is not bound.</summary>
    internal string? MatchSign(int slot)
    {
        return _slots[slot].TextOf((int)TilePart.MatchSign);
    }

    /// <summary>True while the slot's row is shown.</summary>
    internal bool IsShown(int slot)
    {
        return _slots[slot].Shown;
    }

    /// <summary>
    /// Puts the game's text or a dash in each place of a slot's row. Writes only on a change, and
    /// returns true then: the row's widths are right after the next layout.
    /// </summary>
    internal bool SetPlan(int slot, RowPlan plan)
    {
        return _slots[slot].SetPlan(plan);
    }

    /// <summary>
    /// The width of what a place shows, from the last layout, whether the row is shown or not.
    /// NaN before the first layout.
    /// </summary>
    internal double ContentWidth(int slot, int column)
    {
        return _slots[slot].Contents[column].layout.width;
    }

    /// <summary>The height of what a place shows, from the last layout; never the row's.</summary>
    internal double ContentHeight(int slot, int column)
    {
        return _slots[slot].Contents[column].layout.height;
    }

    /// <summary>
    /// Shows the given rows in the form <paramref name="fit"/> names. A column no row uses keeps
    /// no gap, and the row's cells stay in place empty. Writes only on a change.
    /// </summary>
    internal void Arrange(BlockPlan fit, bool[] showing)
    {
        bool anyMatch = false;
        bool first = true;
        for (int i = 0; i < _slots.Length; i++)
        {
            Slot slot = _slots[i];
            slot.Arrange(fit, showing[i], first);
            if (showing[i])
            {
                first = false;
                anyMatch |= slot.Plan.Kind != RowKind.NoMatch;
            }
        }

        bool date = anyMatch && BlockFit.HasColumn(fit.Form, BlockFit.DateColumn);
        bool days = anyMatch && BlockFit.HasColumn(fit.Form, BlockFit.DaysColumn);
        SetColumnGap(OpponentColumn, date || days);
        SetColumnGap(BlockFit.DateColumn, date && days);

        float minimum = (float)fit.OpponentMinimum;
        if (!minimum.Equals(_opponentMinimum))
        {
            _opponentMinimum = minimum;
            _columns[OpponentColumn].style.minWidth = minimum > 0 ? new StyleLength(minimum) : s_noLength;
        }
    }

    /// <summary>
    /// Gives every cell the row height as its minimum height, so the columns line up. Not a real
    /// number above 0 clears it. Writes only on a change.
    /// </summary>
    internal void SetRowHeight(double height)
    {
        float value = height > 0 && !double.IsInfinity(height) ? (float)height : float.NaN;
        if (value.Equals(_rowHeight))
        {
            return;
        }

        _rowHeight = value;
        StyleLength length = float.IsNaN(value) ? s_noLength : new StyleLength(value);
        for (int i = 0; i < _slots.Length; i++)
        {
            for (int c = 0; c < Columns; c++)
            {
                _slots[i].Cells[c].style.minHeight = length;
            }
        }
    }

    /// <summary>
    /// The box's background colour and its four corner radii. A null colour draws no background.
    /// Writes only on a change.
    /// </summary>
    internal void SetLook(RgbaColour? colour, float radius)
    {
        if (!Nullable.Equals(colour, _colour))
        {
            _colour = colour;
            Row.style.backgroundColor = colour is { } shade
                ? new StyleColor(BadgeStyle.ToUnityColour(shade))
                : s_noColour;
        }

        if (!radius.Equals(_radius))
        {
            _radius = radius;
            BadgeStyle.Radius(Row, radius);
        }
    }

    /// <summary>
    /// The texts' colours: secondary for the days, primary for everything else, dashes included.
    /// A null colour leaves the game's class colour. Writes only on a change.
    /// </summary>
    internal void SetTextColours(RgbaColour? primary, RgbaColour? secondary)
    {
        if (!Nullable.Equals(primary, _primary))
        {
            _primary = primary;
            for (int i = 0; i < _slots.Length; i++)
            {
                Colour(_slots[i].Primary, primary);
            }
        }

        if (!Nullable.Equals(secondary, _secondary))
        {
            _secondary = secondary;
            for (int i = 0; i < _slots.Length; i++)
            {
                Colour(_slots[i].Secondary, secondary);
            }
        }
    }

    /// <summary>
    /// While a row shows, the box is in the bar with the gap before the badge; while none does,
    /// the box is absolute and hidden, so an empty box never shows and takes no room. Writes only
    /// on a change.
    /// </summary>
    internal void SetAnyShown(bool anyShown)
    {
        if (_anyShown == anyShown)
        {
            return;
        }

        _anyShown = anyShown;
        IStyle style = Row.style;
        style.position = anyShown ? s_relative : s_absolute;
        style.visibility = anyShown ? s_visible : s_hidden;
        SetGap();
    }

    /// <summary>
    /// Turns the box round with the game's bar, for a language read from right to left: the
    /// columns run from the right, each lined up on the right, the venue follows the opponent on
    /// its left, and the gap goes to the badge's side. Writes only on a change.
    /// </summary>
    internal void SetMirrored(bool mirrored)
    {
        if (IsMirrored == mirrored)
        {
            return;
        }

        IsMirrored = mirrored;
        FlexDirection direction = mirrored ? FlexDirection.RowReverse : FlexDirection.Row;
        Row.style.flexDirection = direction;
        for (int c = 0; c < Columns; c++)
        {
            _columns[c].style.alignItems = mirrored ? Align.FlexEnd : Align.FlexStart;
        }

        for (int i = 0; i < _slots.Length; i++)
        {
            _slots[i].SetMirrored(mirrored, direction);
        }

        SetGap();
    }

    // The gap before the badge, on the side the badge is.
    private void SetGap()
    {
        IStyle style = Row.style;
        style.marginLeft = _anyShown && IsMirrored ? s_gap : s_none;
        style.marginRight = _anyShown && !IsMirrored ? s_gap : s_none;
    }

    /// <summary>
    /// Unbinds every text, then takes the box out of the bar (the match tiles' order), each step
    /// tried on its own. A box that will not come out is hidden instead, so it never stays on
    /// screen. Safe to call more than once.
    /// </summary>
    internal void Drop()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            for (int part = 0; part < TextsPerSlot; part++)
            {
                try
                {
                    SIText text = _slots[i].Texts[part];
                    if (MatchTileParts.IsTextBound(text))
                    {
                        text.UnbindFromData();
                    }
                }
                catch (Exception)
                {
                    // The box still goes; a text left bound goes with it.
                }
            }
        }

        try
        {
            Row.RemoveFromHierarchy();
        }
        catch (Exception)
        {
            Row.style.display = DisplayStyle.None;
        }
    }

    // A column stacks its shown cells, each at its own width. The first three carry the game's
    // gap class.
    private static VisualElement Column(int column)
    {
        VisualElement element = new();
        element.name = RowName + "-" + ColumnNames[column];
        element.pickingMode = PickingMode.Ignore;
        element.style.flexDirection = FlexDirection.Column;
        element.style.flexShrink = 0f;
        element.style.alignItems = Align.FlexStart;
        if (column < Columns - 1)
        {
            element.AddToClassList(GapClass);
        }

        return element;
    }

    private static TextElement AddMark(VisualElement content, string mark, string sizeClass, string colourClass)
    {
        TextElement text = new();
        Style(text, sizeClass, colourClass);
        text.enableRichText = false;
        text.text = mark;
        content.hierarchy.Add(text);
        return text;
    }

    // The texts take only the game's classes and no inline margin, so the venue sits right
    // inside its brackets.
    private static void Style(TextElement text, string sizeClass, string colourClass)
    {
        text.pickingMode = PickingMode.Ignore;
        text.AddToClassList(sizeClass);
        text.AddToClassList(colourClass);
        text.AddToClassList(BadgeStyle.NoWrapClass);
        text.AddToClassList(EllipsisClass);
        text.style.flexShrink = 0f;
    }

    // In the content's row or out of it. Out of it the text is hidden and takes no room, and the
    // game still fills it.
    private static void SetIn(VisualElement element, bool isIn)
    {
        element.style.position = isIn ? s_relative : s_absolute;
        element.style.visibility = isIn ? s_asParent : s_hidden;
    }

    private static void Colour(TextElement[] texts, RgbaColour? colour)
    {
        StyleColor value = colour is { } shade ? new StyleColor(BadgeStyle.ToUnityColour(shade)) : s_noColour;
        for (int i = 0; i < texts.Length; i++)
        {
            texts[i].style.color = value;
        }
    }

    private static string? Need(MemberInfo? member, string name)
    {
        return member is null ? name + " not found" : null;
    }

    private void SetColumnGap(int column, bool gap)
    {
        if (_columnGaps[column] == gap)
        {
            return;
        }

        _columnGaps[column] = gap;
        _columns[column].style.marginLeft = gap ? s_noLength : s_none;
        _columns[column].style.marginRight = gap ? s_noLength : s_none;
    }

    // A bind that throws leaves the text unbound; the debug log shows the first such error.
    private void Bind(SIText text, bool again)
    {
        try
        {
            if (again && MatchTileParts.IsTextBound(text))
            {
                text.UnbindFromData();
            }

            text.BindToData();
        }
        catch (Exception ex)
        {
            BindError ??= ex.GetType().Name + ": " + ex.Message;
        }
    }

    // One team's row: its texts, its four places and what they show now.
    private sealed class Slot
    {
        private readonly VisualElement[] _holders = new VisualElement[Columns];
        private readonly Place[] _places = new Place[Columns];
        private readonly TextElement _labelDash;
        private readonly TextElement _opponentDash;
        private readonly TextElement _open;
        private readonly TextElement _venueDash;
        private readonly TextElement _close;
        private readonly TextElement _onlyDash;
        private readonly TextElement _dateDash;
        private readonly TextElement _daysDash;
        private float _overlap;

        internal Slot(TeamSlot slot, VisualElement[] columns, VisualElement row)
        {
            for (int c = 0; c < Columns; c++)
            {
                AddPlace(slot, c, columns[c]);
            }

            VisualElement label = Contents[0];
            AddText(label, slot, TilePart.Label, TitleClass, BadgeStyle.PrimaryTextClass);
            _labelDash = AddMark(label, Dash, TitleClass, BadgeStyle.PrimaryTextClass);

            // The game's own date box spaces its opponent from the next text with the gap class.
            VisualElement opponent = Contents[OpponentColumn];
            AddText(opponent, slot, TilePart.Opponent, BodyClass, BadgeStyle.PrimaryTextClass);
            Texts[(int)TilePart.Opponent].AddToClassList(GapClass);
            _opponentDash = AddMark(opponent, Dash, BodyClass, BadgeStyle.PrimaryTextClass);
            _opponentDash.AddToClassList(GapClass);
            _open = AddMark(opponent, OpenBracket, BodyClass, BadgeStyle.PrimaryTextClass);
            AddText(opponent, slot, TilePart.Venue, BodyClass, BadgeStyle.PrimaryTextClass);
            _venueDash = AddMark(opponent, Dash, BodyClass, BadgeStyle.PrimaryTextClass);
            _close = AddMark(opponent, CloseBracket, BodyClass, BadgeStyle.PrimaryTextClass);
            _onlyDash = AddMark(opponent, Dash, BodyClass, BadgeStyle.PrimaryTextClass);
            Texts[NoMatchText] = NewText(opponent, BodyClass, BadgeStyle.PrimaryTextClass);
            if (TeamFixtureNoMatch.Binding() is { } noMatch)
            {
                SetBinding(NoMatchText, noMatch);
            }

            VisualElement date = Contents[BlockFit.DateColumn];
            AddText(date, slot, TilePart.Date, TitleClass, BadgeStyle.PrimaryTextClass);
            _dateDash = AddMark(date, Dash, TitleClass, BadgeStyle.PrimaryTextClass);

            VisualElement days = Contents[BlockFit.DaysColumn];
            AddText(days, slot, TilePart.Days, BodyClass, SecondaryClass);
            _daysDash = AddMark(days, Dash, BodyClass, SecondaryClass);

            // The texts nobody sees, in one hidden element outside the layout.
            VisualElement data = new();
            data.name = RowName + "-" + TeamFixturePaths.Name(slot) + "-data";
            data.pickingMode = PickingMode.Ignore;
            data.style.position = s_absolute;
            data.style.visibility = s_hidden;
            data.style.width = s_freeWidth;
            row.hierarchy.Add(data);
            for (TilePart part = TilePart.Team; part <= TilePart.MatchSign; part++)
            {
                AddText(data, slot, part, BodyClass, BadgeStyle.PrimaryTextClass);
            }

            Primary = new[]
            {
                Texts[(int)TilePart.Label], _labelDash,
                Texts[(int)TilePart.Opponent], _opponentDash, _open, Texts[(int)TilePart.Venue], _venueDash, _close, _onlyDash, Texts[NoMatchText],
                Texts[(int)TilePart.Date], _dateDash,
            };
            Secondary = new[] { Texts[(int)TilePart.Days], _daysDash };
            ApplyPlan();
        }

        internal SIText[] Texts { get; } = new SIText[TextsPerSlot];

        internal bool[] HasBinding { get; } = new bool[TextsPerSlot];

        internal VisualElement[] Cells { get; } = new VisualElement[Columns];

        internal VisualElement[] Contents { get; } = new VisualElement[Columns];

        internal TextElement[] Primary { get; }

        internal TextElement[] Secondary { get; }

        internal RowPlan Plan { get; private set; }

        internal bool Shown { get; private set; }

        internal void SetBinding(int text, BindingMethod<SIText> binding)
        {
            Texts[text].TextBinding = binding;
            HasBinding[text] = true;
        }

        internal string? TextOf(int index)
        {
            SIText text = Texts[index];
            return MatchTileParts.IsTextBound(text) ? text.text : null;
        }

        internal bool SetPlan(RowPlan plan)
        {
            if (plan == Plan)
            {
                return false;
            }

            Plan = plan;
            ApplyPlan();
            return true;
        }

        // The rows after the first shown one move up by the overlap, all four cells alike.
        internal void Arrange(BlockPlan fit, bool shown, bool first)
        {
            if (Shown != shown)
            {
                Shown = shown;
                for (int c = 0; c < Columns; c++)
                {
                    Cells[c].style.position = shown ? s_relative : s_absolute;
                }
            }

            float overlap = shown && !first ? (float)fit.Overlap : 0f;
            if (!overlap.Equals(_overlap))
            {
                _overlap = overlap;
                for (int c = 0; c < Columns; c++)
                {
                    Cells[c].style.marginTop = new StyleLength(-overlap);
                }
            }

            bool noMatch = Plan.Kind == RowKind.NoMatch;
            for (int c = 0; c < Columns; c++)
            {
                Place place = Place.InColumn;
                if (!shown || !BlockFit.HasColumn(fit.Form, c) || (noMatch && c > OpponentColumn))
                {
                    place = Place.Out;
                }
                else if (noMatch && c == OpponentColumn && fit.Form != BlockForm.TeamAndOpponent)
                {
                    place = Place.Across;
                }

                SetPlace(c, place);
            }
        }

        // The opponent's place holds the opponent and the venue, the no match text, or one dash
        // when it has neither.
        private void ApplyPlan()
        {
            RowPlan plan = Plan;
            bool noMatch = plan.Kind == RowKind.NoMatch;
            bool match = !noMatch && (plan.Opponent || plan.Venue);
            SetIn(Texts[(int)TilePart.Label], plan.Label);
            SetIn(_labelDash, !plan.Label);
            SetIn(Texts[(int)TilePart.Opponent], plan.Opponent);
            SetIn(_opponentDash, match && !plan.Opponent);
            SetIn(_open, match);
            SetIn(Texts[(int)TilePart.Venue], plan.Venue);
            SetIn(_venueDash, match && !plan.Venue);
            SetIn(_close, match);
            SetIn(_onlyDash, !match && !plan.NoMatch);
            SetIn(Texts[NoMatchText], plan.NoMatch);
            SetIn(Texts[(int)TilePart.Date], plan.Date);
            SetIn(_dateDash, !plan.Date);
            SetIn(Texts[(int)TilePart.Days], plan.Days);
            SetIn(_daysDash, !plan.Days);
        }

        private void SetPlace(int column, Place place)
        {
            if (_places[column] == place)
            {
                return;
            }

            _places[column] = place;
            IStyle style = _holders[column].style;
            style.position = place == Place.InColumn ? s_relative : s_absolute;
            style.width = place == Place.InColumn ? s_noLength : s_freeWidth;
            style.height = place == Place.Out ? s_freeHeight : s_noLength;
            style.bottom = place == Place.Out ? s_noLength : s_none;
            style.visibility = place == Place.Out ? s_hidden : s_asParent;
        }

        // A holder outside the layout starts at its cell's first edge, so it changes edge too. The
        // brackets are texts of their own, so they swap when the order turns round.
        internal void SetMirrored(bool mirrored, FlexDirection direction)
        {
            for (int c = 0; c < Columns; c++)
            {
                Contents[c].style.flexDirection = direction;
                IStyle holder = _holders[c].style;
                holder.flexDirection = direction;
                holder.left = mirrored ? s_noLength : s_none;
                holder.right = mirrored ? s_none : s_noLength;
            }

            _open.text = mirrored ? CloseBracket : OpenBracket;
            _close.text = mirrored ? OpenBracket : CloseBracket;
        }

        // In a shown row the holder fills the cell's height and centres its content in it; out of
        // the row it has a size of its own. The content keeps its own size either way, which is
        // what the box measures.
        private void AddPlace(TeamSlot slot, int column, VisualElement parent)
        {
            VisualElement cell = new();
            cell.name = RowName + "-" + TeamFixturePaths.Name(slot) + "-" + ColumnNames[column];
            cell.pickingMode = PickingMode.Ignore;
            cell.style.flexShrink = 0f;
            cell.style.position = s_absolute;
            parent.hierarchy.Add(cell);

            VisualElement holder = new();
            holder.pickingMode = PickingMode.Ignore;
            holder.style.flexDirection = FlexDirection.Row;
            holder.style.flexGrow = 1f;
            holder.style.flexShrink = 0f;
            holder.style.alignItems = Align.Center;
            holder.style.position = s_absolute;
            holder.style.left = s_none;
            holder.style.top = s_none;
            holder.style.width = s_freeWidth;
            holder.style.height = s_freeHeight;
            holder.style.visibility = s_hidden;
            cell.hierarchy.Add(holder);

            VisualElement content = new();
            content.pickingMode = PickingMode.Ignore;
            content.style.flexDirection = FlexDirection.Row;
            content.style.flexShrink = 0f;
            content.style.alignItems = Align.Center;
            holder.hierarchy.Add(content);

            Cells[column] = cell;
            _holders[column] = holder;
            Contents[column] = content;
        }

        // The date's binding comes later (SetDates); every other part binds its path directly.
        private void AddText(VisualElement parent, TeamSlot slot, TilePart part, string sizeClass, string colourClass)
        {
            Texts[(int)part] = NewText(parent, sizeClass, colourClass);
            if (part != TilePart.Date)
            {
                SetBinding((int)part, MatchTileIconPath.BindingFor(TeamFixturePaths.For(slot, part)));
            }
        }

        // The game puts a colour of its own inside names, white even on a light bar, so every text
        // drops it and takes the box's colour.
        private static SIText NewText(VisualElement parent, string sizeClass, string colourClass)
        {
            SIText text = new();
            Style(text, sizeClass, colourClass);
            text.IgnoreEmbeddedDataStyling = true;
            parent.hierarchy.Add(text);
            return text;
        }
    }
}
