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
/// per slot in four columns (Team, Opponent with the venue in brackets, Date, Days), which keep
/// the rows lined up. Every word is one of the game's own texts. Each binds a path of the game's
/// data through the game's own TextBinding, the game fills it in its language, and T7UI reads a
/// text back only once it is bound. The brackets around the venue are T7UI's only characters. A
/// row that is not shown keeps its cells absolute and hidden: they take no room and can still be
/// measured. The box and its texts take their colours from the game's date box at runtime
/// (SetLook, SetTextColours) and their spacing from the game's classes. Main thread only.
/// </summary>
internal sealed class TeamFixtureBlock
{
    /// <summary>The box's element name.</summary>
    internal const string RowName = "t7ui-team-fixtures";

    private const int PartCount = 5;
    private const int Columns = BlockFit.Columns;
    private const int MaxBindTries = 5;

    // After the first tries, a text still unbound (a team the club adds later, or one the game
    // unbound) gets one more pass every half minute of steps.
    private const int SlowBindStep = 30;

    // A hidden cell gets this width, so Unity's layout never cuts it to its column's width the
    // way it may cut an absolute child of a column that has no width of its own. It is more than
    // the bar's room at 1920×1080, so a cell this long could never fit anyway.
    private const float HiddenCellWidth = 1000f;

    private const string TitleClass = "thematic-xs";
    private const string BodyClass = "body-sm";
    private const string SecondaryClass = "global-text-secondary";
    private const string EllipsisClass = "content-ellipsis";
    private const string GapClass = "margin-right-global-gap-small";
    private const string PadXClass = "padding-horizontal-global-padding-small";
    private const string PadYClass = "padding-vertical-global-padding-extra-small";
    private const string OpenBracket = "(";
    private const string CloseBracket = ")";

    private static readonly string[] ColumnNames = { "team", "opponent", "date", "days" };

    private static StyleEnum<Position> s_absolute = null!;
    private static StyleEnum<Position> s_relative = null!;
    private static StyleEnum<Visibility> s_hidden = null!;
    private static StyleEnum<Visibility> s_visible = null!;
    private static StyleLength s_gap;
    private static StyleLength s_noGap;
    private static StyleLength s_hiddenWidth;
    private static StyleLength s_noLength;
    private static StyleColor s_noColour;

    private readonly VisualElement[] _columns;
    private readonly VisualElement[] _cells;
    private readonly VisualElement[] _cellEnds;
    private readonly SIText[] _cellTexts;
    private readonly SIText[] _texts;
    private readonly TextElement[] _primaryTexts;
    private readonly TextElement[] _secondaryTexts;
    private readonly bool[] _shown;
    private bool _anyShown;
    private float _rowHeight = float.NaN;
    private RgbaColour? _colour;
    private float _radius = float.NaN;
    private RgbaColour? _primary;
    private RgbaColour? _secondary;
    private int _bindTries;
    private int _slowBindWait;

    private TeamFixtureBlock(VisualElement row, VisualElement[] columns, VisualElement[] cells, VisualElement[] cellEnds, SIText[] cellTexts, SIText[] texts, TextElement[] primaryTexts, TextElement[] secondaryTexts)
    {
        Row = row;
        _columns = columns;
        _cells = cells;
        _cellEnds = cellEnds;
        _cellTexts = cellTexts;
        _texts = texts;
        _primaryTexts = primaryTexts;
        _secondaryTexts = secondaryTexts;
        _shown = new bool[texts.Length / PartCount];
    }

    /// <summary>The box element.</summary>
    internal VisualElement Row { get; }

    /// <summary>True while the box is in a live panel.</summary>
    internal bool IsAttached => Row.panel is not null;

    /// <summary>True while a row shows; otherwise the box is hidden and takes no room.</summary>
    internal bool AnyShown => _anyShown;

    /// <summary>
    /// The first error a bind gave since the box was built, for the debug log; null when none.
    /// </summary>
    internal string? BindError { get; private set; }

    /// <summary>
    /// True once five bind passes in a row since the last build, move or full bind have ended
    /// with a text still unbound.
    /// </summary>
    internal bool BindTriesDone => _bindTries >= MaxBindTries;

    /// <summary>
    /// The space between two columns, from the first column's gap class. It reads both of that
    /// column's side margins, as some of the game's style sheets put that class's margin on the
    /// left.
    /// </summary>
    internal double ColumnGap
    {
        get
        {
            IResolvedStyle style = _columns[0].resolvedStyle;
            return style.marginLeft + style.marginRight;
        }
    }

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
            s_gap = new StyleLength((float)TileRoom.Gap);
            s_noGap = new StyleLength(0f);
            s_hiddenWidth = new StyleLength(HiddenCellWidth);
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
    /// Builds the box hidden, with every row hidden. Each text gets its binding: the date texts
    /// the date route's, the others a direct binding of their path. Null when a date binding is
    /// missing, so T7UI never builds a row without its date.
    /// </summary>
    internal static TeamFixtureBlock? Build()
    {
        IReadOnlyList<TeamSlot> slots = TeamFixturePaths.Slots;
        int count = slots.Count;
        for (int i = 0; i < count; i++)
        {
            if (TeamFixtureDate.For(TeamFixturePaths.For(slots[i], TilePart.Date)) is null)
            {
                return null;
            }
        }

        VisualElement row = new();
        row.name = RowName;
        row.pickingMode = PickingMode.Ignore;
        row.style.flexDirection = FlexDirection.Row;
        row.style.flexShrink = 0f;
        row.style.alignSelf = Align.Center;
        row.style.position = s_absolute;
        row.style.visibility = s_hidden;
        row.style.marginRight = s_noGap;
        row.AddToClassList(PadXClass);
        row.AddToClassList(PadYClass);

        VisualElement[] columns = new VisualElement[Columns];
        for (int c = 0; c < Columns; c++)
        {
            columns[c] = Column(c);
            row.hierarchy.Add(columns[c]);
        }

        VisualElement[] cells = new VisualElement[count * Columns];
        VisualElement[] cellEnds = new VisualElement[count * Columns];
        SIText[] cellTexts = new SIText[count * Columns];
        SIText[] texts = new SIText[count * PartCount];
        TextElement[] primaryTexts = new TextElement[count * (PartCount + 1)];
        TextElement[] secondaryTexts = new TextElement[count];
        for (int i = 0; i < count; i++)
        {
            TeamSlot slot = slots[i];
            int start = i * PartCount;
            int first = i * Columns;
            for (int c = 0; c < Columns; c++)
            {
                cells[first + c] = Cell(slot, c);
                columns[c].hierarchy.Add(cells[first + c]);
            }

            texts[start + (int)TilePart.Label] = AddText(cells[first], slot, TilePart.Label, TitleClass, BadgeStyle.PrimaryTextClass);
            texts[start + (int)TilePart.Opponent] = AddText(cells[first + 1], slot, TilePart.Opponent, BodyClass, BadgeStyle.PrimaryTextClass);

            // The game's own date box spaces its opponent from the next text with this class.
            texts[start + (int)TilePart.Opponent].AddToClassList(GapClass);
            TextElement open = AddBracket(cells[first + 1], OpenBracket);
            texts[start + (int)TilePart.Venue] = AddText(cells[first + 1], slot, TilePart.Venue, BodyClass, BadgeStyle.PrimaryTextClass);
            TextElement close = AddBracket(cells[first + 1], CloseBracket);
            texts[start + (int)TilePart.Date] = AddText(cells[first + 2], slot, TilePart.Date, TitleClass, BadgeStyle.PrimaryTextClass);
            texts[start + (int)TilePart.Days] = AddText(cells[first + 3], slot, TilePart.Days, BodyClass, SecondaryClass);

            int primary = i * (PartCount + 1);
            primaryTexts[primary] = texts[start + (int)TilePart.Label];
            primaryTexts[primary + 1] = texts[start + (int)TilePart.Opponent];
            primaryTexts[primary + 2] = open;
            primaryTexts[primary + 3] = texts[start + (int)TilePart.Venue];
            primaryTexts[primary + 4] = close;
            primaryTexts[primary + 5] = texts[start + (int)TilePart.Date];
            secondaryTexts[i] = texts[start + (int)TilePart.Days];

            cellTexts[first] = texts[start + (int)TilePart.Label];
            cellTexts[first + 1] = texts[start + (int)TilePart.Opponent];
            cellTexts[first + 2] = texts[start + (int)TilePart.Date];
            cellTexts[first + 3] = texts[start + (int)TilePart.Days];
            cellEnds[first] = cellTexts[first];
            cellEnds[first + 1] = close;
            cellEnds[first + 2] = cellTexts[first + 2];
            cellEnds[first + 3] = cellTexts[first + 3];
        }

        return new TeamFixtureBlock(row, columns, cells, cellEnds, cellTexts, texts, primaryTexts, secondaryTexts);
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
    /// Binds every text not yet bound: on five steps after a build or move, then on one step in
    /// thirty. A text the game will not bind keeps its row hidden. A bind that throws (a path
    /// through a team the club does not have, for one) is not a feature error: that text stays
    /// unbound and its row is not shown. A pass that ends with every text bound starts the tries
    /// again, so a text the game unbinds later gets the quick passes. Returns how many texts are
    /// bound.
    /// </summary>
    internal int BindUnbound()
    {
        int bound = 0;
        bool tryBind = _bindTries < MaxBindTries;
        if (!tryBind && ++_slowBindWait >= SlowBindStep)
        {
            _slowBindWait = 0;
            tryBind = true;
        }

        for (int i = 0; i < _texts.Length; i++)
        {
            SIText text = _texts[i];
            if (!MatchTileParts.IsTextBound(text) && tryBind)
            {
                try
                {
                    text.BindToData();
                }
                catch (Exception ex)
                {
                    BindError ??= ex.GetType().Name + ": " + ex.Message;
                }
            }

            if (MatchTileParts.IsTextBound(text))
            {
                bound++;
            }
        }

        if (bound == _texts.Length)
        {
            _bindTries = 0;
            _slowBindWait = 0;
        }
        else if (tryBind)
        {
            _bindTries++;
        }

        return bound;
    }

    /// <summary>True when one or more of the slot's five texts is not bound.</summary>
    internal bool IsUnbound(int slot)
    {
        int start = slot * PartCount;
        for (int i = start; i < start + PartCount; i++)
        {
            if (!MatchTileParts.IsTextBound(_texts[i]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The five texts of a slot as the game shows them; a text not bound reads as null.
    /// </summary>
    internal TileRead Read(int slot)
    {
        int start = slot * PartCount;
        return new TileRead(
            TextOf(start + (int)TilePart.Label),
            TextOf(start + (int)TilePart.Opponent),
            TextOf(start + (int)TilePart.Venue),
            TextOf(start + (int)TilePart.Days),
            TextOf(start + (int)TilePart.Date));
    }

    /// <summary>True while the slot's row is shown.</summary>
    internal bool IsShown(int slot)
    {
        return _shown[slot];
    }

    /// <summary>
    /// The cell's width from the last layout, shown or not: the right edge of its last text plus
    /// that text's right margin. For a shown cell that is the cell's own width; a hidden cell is
    /// wider than its texts (see HiddenCellWidth), so its texts give its width. NaN before the
    /// first layout.
    /// </summary>
    internal double CellWidth(int slot, int column)
    {
        VisualElement end = _cellEnds[(slot * Columns) + column];
        return end.layout.xMax + end.resolvedStyle.marginRight;
    }

    /// <summary>
    /// The height of the cell's text from the last layout (the opponent's for column 1). The
    /// cells only get a minimum height, so this is the text's own height, never the row's.
    /// </summary>
    internal double TextHeight(int slot, int column)
    {
        return _cellTexts[(slot * Columns) + column].layout.height;
    }

    /// <summary>
    /// Shows or hides the slot's four cells. A hidden cell is absolute and hidden with the width
    /// in HiddenCellWidth; a shown one takes its own width again. Writes only on a change.
    /// </summary>
    internal void ShowRow(int slot, bool shown)
    {
        if (_shown[slot] == shown)
        {
            return;
        }

        _shown[slot] = shown;
        int first = slot * Columns;
        for (int c = 0; c < Columns; c++)
        {
            IStyle style = _cells[first + c].style;
            style.position = shown ? s_relative : s_absolute;
            style.visibility = shown ? s_visible : s_hidden;
            style.width = shown ? s_noLength : s_hiddenWidth;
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
        for (int i = 0; i < _cells.Length; i++)
        {
            _cells[i].style.minHeight = length;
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
    /// The texts' colours: primary for the team, opponent, brackets, venue and date, secondary
    /// for the days. A null colour leaves the game's class colour. Writes only on a change.
    /// </summary>
    internal void SetTextColours(RgbaColour? primary, RgbaColour? secondary)
    {
        if (!Nullable.Equals(primary, _primary))
        {
            _primary = primary;
            Colour(_primaryTexts, primary);
        }

        if (!Nullable.Equals(secondary, _secondary))
        {
            _secondary = secondary;
            Colour(_secondaryTexts, secondary);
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
        style.marginRight = anyShown ? s_gap : s_noGap;
    }

    /// <summary>
    /// Unbinds every text, then takes the box out of the bar (the match tiles' order), each step
    /// tried on its own. A box that will not come out is hidden instead, so it never stays on
    /// screen. Safe to call more than once.
    /// </summary>
    internal void Drop()
    {
        for (int i = 0; i < _texts.Length; i++)
        {
            try
            {
                SIText text = _texts[i];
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

    // A cell starts hidden. Its texts sit in a row, centred in the row height, so each keeps its
    // own height for TextHeight.
    private static VisualElement Cell(TeamSlot slot, int column)
    {
        VisualElement cell = new();
        cell.name = RowName + "-" + TeamFixturePaths.Name(slot) + "-" + ColumnNames[column];
        cell.pickingMode = PickingMode.Ignore;
        cell.style.flexDirection = FlexDirection.Row;
        cell.style.flexShrink = 0f;
        cell.style.alignItems = Align.Center;
        cell.style.position = s_absolute;
        cell.style.visibility = s_hidden;
        cell.style.width = s_hiddenWidth;
        return cell;
    }

    private static SIText AddText(VisualElement cell, TeamSlot slot, TilePart part, string sizeClass, string colourClass)
    {
        string path = TeamFixturePaths.For(slot, part);
        SIText text = new();
        Style(text, sizeClass, colourClass);

        // Build has already checked that every date binding exists; every other part binds its
        // path directly.
        text.TextBinding = part == TilePart.Date
            ? TeamFixtureDate.For(path) ?? throw new InvalidOperationException("no date binding for " + path)
            : MatchTileIconPath.BindingFor(path);
        cell.hierarchy.Add(text);
        return text;
    }

    private static TextElement AddBracket(VisualElement cell, string bracket)
    {
        TextElement text = new();
        Style(text, BodyClass, BadgeStyle.PrimaryTextClass);
        text.enableRichText = false;
        text.text = bracket;
        cell.hierarchy.Add(text);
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

    private string? TextOf(int index)
    {
        SIText text = _texts[index];
        return MatchTileParts.IsTextBound(text) ? text.text : null;
    }
}
