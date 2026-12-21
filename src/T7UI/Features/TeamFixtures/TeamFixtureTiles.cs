// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;

using HarmonyLib;

using SI.Bindable;

using T7UI.Badge;
using T7UI.Core.TeamFixtures;
using T7UI.Features.MatchTiles;

using UnityEngine.UIElements;

namespace T7UI.Features.TeamFixtures;

/// <summary>
/// The row of team tiles T7UI puts in the game's top bar (REQ-FIX-01, REQ-FIX-02): one tile per
/// slot, each with two lines of the game's own texts. Line 1 is the team label and the date,
/// line 2 the opponent, home or away and the days text. Every text binds a path of the game's
/// data through the game's own TextBinding, so the game fills it in its language; T7UI only
/// reads a text back once it is bound. A tile that is not shown stays measured (absolute and
/// hidden) and takes no room, so the fit always has every width. The texts take the class the
/// badge uses on the bar, which follows a light title bar (D-041). Main thread only.
/// </summary>
internal sealed class TeamFixtureTiles
{
    /// <summary>The row's element name.</summary>
    internal const string RowName = "t7ui-team-fixtures";

    private const int PartCount = 5;
    private const int MaxBindTries = 5;

    // After the first tries, a text still unbound (a team the club adds later, or one the game
    // unbound) gets one more pass every half minute of steps.
    private const int SlowBindStep = 30;
    private const float TextGap = 4f;
    private const string LineOneClass = "thematic-xs";
    private const string LineTwoClass = "body-sm";
    private const string NoWrapClass = "content-no-wrap";
    private const string EllipsisClass = "content-ellipsis";

    private static StyleEnum<Position> s_absolute = null!;
    private static StyleEnum<Position> s_relative = null!;
    private static StyleEnum<Visibility> s_hidden = null!;
    private static StyleEnum<Visibility> s_visible = null!;
    private static StyleLength s_gap;
    private static StyleLength s_noGap;

    private readonly VisualElement[] _tiles;
    private readonly SIText[] _texts;
    private readonly bool[] _shown;
    private readonly bool[] _margin;
    private bool _rowGap;
    private int _bindTries;
    private int _slowBindWait;

    private TeamFixtureTiles(VisualElement row, VisualElement[] tiles, SIText[] texts)
    {
        Row = row;
        _tiles = tiles;
        _texts = texts;
        _shown = new bool[tiles.Length];
        _margin = new bool[tiles.Length];
    }

    /// <summary>The row element.</summary>
    internal VisualElement Row { get; }

    /// <summary>The number of tiles, one per slot in bar order.</summary>
    internal int Count => _tiles.Length;

    /// <summary>True while the row is in a live panel.</summary>
    internal bool IsAttached => Row.panel is not null;

    /// <summary>
    /// Checks the text members the tiles use and makes the style values once. Null when all are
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
            return null;
        }
        catch (Exception ex)
        {
            return ex.GetType().Name + ": " + ex.Message;
        }
    }

    /// <summary>
    /// Builds the row with every tile not shown. Each text gets its binding; the date texts the
    /// date route's, the others a direct binding of their path. Null when a date binding is
    /// missing, so T7UI never builds a tile without its date.
    /// </summary>
    internal static TeamFixtureTiles? Build()
    {
        IReadOnlyList<TeamSlot> slots = TeamFixturePaths.Slots;
        int count = slots.Count;
        VisualElement[] tiles = new VisualElement[count];
        SIText[] texts = new SIText[count * PartCount];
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
        row.style.alignItems = Align.Center;
        row.style.marginRight = s_noGap;
        for (int i = 0; i < count; i++)
        {
            tiles[i] = BuildTile(slots[i], texts, i * PartCount);
            row.hierarchy.Add(tiles[i]);
        }

        return new TeamFixtureTiles(row, tiles, texts);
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
    /// The first error a bind gave since the row was built, for the debug log; null when none.
    /// </summary>
    internal string? BindError { get; private set; }

    /// <summary>
    /// Binds every text not yet bound: on five steps after a build or move, then on one step in
    /// thirty. A text the game will not bind keeps its tile hidden. A bind that throws (a path
    /// through a team the club does not have, for one) is not a feature error: that text stays
    /// unbound and its tile is not shown. Returns how many texts are bound.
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

        if (tryBind && bound < _texts.Length)
        {
            _bindTries++;
        }

        return bound;
    }

    /// <summary>The five texts of a tile as the game shows them; a text not bound reads as null.</summary>
    internal TileRead Read(int tile)
    {
        int start = tile * PartCount;
        return new TileRead(
            TextOf(start + (int)TilePart.Label),
            TextOf(start + (int)TilePart.Opponent),
            TextOf(start + (int)TilePart.Venue),
            TextOf(start + (int)TilePart.Days),
            TextOf(start + (int)TilePart.Date));
    }

    /// <summary>True while the tile is shown.</summary>
    internal bool IsShown(int tile)
    {
        return _shown[tile];
    }

    /// <summary>The tile's width from the last layout, shown or not; NaN before the first layout.</summary>
    internal double Width(int tile)
    {
        return _tiles[tile].layout.width;
    }

    /// <summary>
    /// Shows or hides a tile; a shown tile after the first shown one gets the gap on its left.
    /// It writes a style only when the value changes.
    /// </summary>
    internal void Show(int tile, bool shown, bool gapBefore)
    {
        IStyle style = _tiles[tile].style;
        if (_shown[tile] != shown)
        {
            _shown[tile] = shown;
            style.position = shown ? s_relative : s_absolute;
            style.visibility = shown ? s_visible : s_hidden;
        }

        bool margin = shown && gapBefore;
        if (_margin[tile] != margin)
        {
            _margin[tile] = margin;
            style.marginLeft = margin ? s_gap : s_noGap;
        }
    }

    /// <summary>The gap between the row and the badge, only while a tile shows.</summary>
    internal void SetRowGap(bool anyShown)
    {
        if (_rowGap != anyShown)
        {
            _rowGap = anyShown;
            Row.style.marginRight = anyShown ? s_gap : s_noGap;
        }
    }

    /// <summary>
    /// Unbinds every text, then takes the row out of the bar (the match tiles' order), each step
    /// tried on its own. A row that will not come out is hidden instead, so it never stays on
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
                // The row still goes; a text left bound goes with it.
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

    private static VisualElement BuildTile(TeamSlot slot, SIText[] texts, int start)
    {
        VisualElement tile = new();
        tile.name = RowName + "-" + TeamFixturePaths.Name(slot);
        tile.pickingMode = PickingMode.Ignore;
        tile.style.flexDirection = FlexDirection.Column;
        tile.style.flexShrink = 0f;
        tile.style.position = s_absolute;
        tile.style.visibility = s_hidden;
        tile.style.marginLeft = s_noGap;

        VisualElement lineOne = Line();
        VisualElement lineTwo = Line();
        texts[start + (int)TilePart.Label] = AddText(lineOne, slot, TilePart.Label, LineOneClass);
        texts[start + (int)TilePart.Date] = AddText(lineOne, slot, TilePart.Date, LineOneClass);
        texts[start + (int)TilePart.Opponent] = AddText(lineTwo, slot, TilePart.Opponent, LineTwoClass);
        texts[start + (int)TilePart.Venue] = AddText(lineTwo, slot, TilePart.Venue, LineTwoClass);
        texts[start + (int)TilePart.Days] = AddText(lineTwo, slot, TilePart.Days, LineTwoClass);
        tile.hierarchy.Add(lineOne);
        tile.hierarchy.Add(lineTwo);
        return tile;
    }

    private static VisualElement Line()
    {
        VisualElement line = new();
        line.pickingMode = PickingMode.Ignore;
        line.style.flexDirection = FlexDirection.Row;
        line.style.flexShrink = 0f;
        return line;
    }

    private static SIText AddText(VisualElement line, TeamSlot slot, TilePart part, string sizeClass)
    {
        string path = TeamFixturePaths.For(slot, part);
        SIText text = new();
        text.pickingMode = PickingMode.Ignore;
        text.AddToClassList(sizeClass);
        text.AddToClassList(BadgeStyle.TopBarTextClass);
        text.AddToClassList(NoWrapClass);
        text.AddToClassList(EllipsisClass);
        if (line.hierarchy.childCount > 0)
        {
            text.style.marginLeft = TextGap;
        }

        // Build has already checked that every date binding exists; every other part binds its
        // path directly.
        text.TextBinding = part == TilePart.Date
            ? TeamFixtureDate.For(path) ?? throw new InvalidOperationException("no date binding for " + path)
            : MatchTileIconPath.BindingFor(path);
        line.hierarchy.Add(text);
        return text;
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
