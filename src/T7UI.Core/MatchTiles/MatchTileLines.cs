// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

using T7UI.Core.Settings;

namespace T7UI.Core.MatchTiles;

/// <summary>
/// The match tiles' log lines (REQ-MATCH-01): each decisive in-game fact once, so the
/// in-game round can prove or disprove the approach from the log alone, one line per live switch,
/// and one line per reason a tile kept the game's look at each report. Never one per tile or per frame. The
/// research facts ("fact:") are debug lines (<see cref="DebugLines.Fact"/>), written only while
/// General.DebugLog is on (REQ-SET-05). Every game text is cut to one line and numbers are
/// written the same in every culture.
/// </summary>
public static class MatchTileLines
{
    /// <summary>The feature id every line starts with after "T7UI ".</summary>
    public const string FeatureId = "match-tiles";

    private const string Prefix = "T7UI " + FeatureId + " ";
    private const int PartLength = 80;

    /// <summary>The line written once the patches are in place, naming them.</summary>
    public static string Installed(string patched)
    {
        return Prefix + "installed: " + LogText.OneLine(patched, 400);
    }

    /// <summary>Once: the path the game's condition icon binds, read at runtime, and how it was read.</summary>
    public static string IconPath(string? path, string how, bool isCondition)
    {
        return Fact("the condition icon binds " + Part(path) + " (" + Part(how) + ")"
            + (isCondition ? "; inserted texts bind the same path" : "; not a Condition path, tiles keep the game's look"));
    }

    /// <summary>Once per list kind: a squad bar list seen, with its binding and the runtime types of its data.</summary>
    public static string ListSeen(MatchListKind kind, string? listPath, string? sourceType, string? itemType, int count)
    {
        return Fact(string.Format(
            CultureInfo.InvariantCulture,
            "{0} list {1}, data {2} of {3}, first item {4}",
            kind,
            Part(listPath),
            Part(sourceType),
            LogText.Count(count, "item"),
            Part(itemType)));
    }

    /// <summary>Once: the decisive check, the game's bind reached a text T7UI inserted.</summary>
    public static string ValueSent(string valueKind)
    {
        return Fact("the game sent a value to an inserted match tile text, first value " + Part(valueKind));
    }

    /// <summary>Once: the game's own bind call reached an inserted text (row recycling).</summary>
    public static string GameBind()
    {
        return Fact("the game's own bind reached an inserted match tile text");
    }

    /// <summary>Once: texts sat in rows already bound, so T7UI bound them at the frame step.</summary>
    public static string BoundAtFrameStep(int count)
    {
        return Fact(LogText.Count(count, "inserted text") + " sat in " + LogText.OneOrMany(count, "a tile", "tiles")
            + " already bound; T7UI bound " + LogText.OneOrMany(count, "it", "them") + " at the frame step");
    }

    /// <summary>Once: texts still unbound at the periodic check while their tile's icon was bound; T7UI bound them at the next frame step.</summary>
    public static string LateBind(int count)
    {
        return Fact(LogText.Count(count, "inserted text") + " " + LogText.OneOrMany(count, "was", "were")
            + " still unbound at the periodic check while " + LogText.OneOrMany(count, "its", "their")
            + " tile's icon was bound; T7UI binds " + LogText.OneOrMany(count, "it", "them") + " at the next frame step");
    }

    /// <summary>Once per tile kind: the first tile of that kind changed.</summary>
    public static string FirstTile(MatchTileKind kind, MatchListKind list)
    {
        return Prefix + "first " + KindWord(kind) + " tile changed (" + list.ToString() + " list)";
    }

    /// <summary>Once: the size of the first expanded tile and its line after the change, read from the resolved layout.</summary>
    public static string TileSize(float tileWidth, float tileHeight, float lineWidth, float lineHeight)
    {
        return Fact(string.Format(
            CultureInfo.InvariantCulture,
            "expanded tile {0:0.#} x {1:0.#} px, its line {2:0.#} x {3:0.#} px",
            tileWidth,
            tileHeight,
            lineWidth,
            lineHeight));
    }

    /// <summary>Once per reason: a linked tile shows the game's icon and no number, and why.</summary>
    public static string GameLook(MatchTileGameLook reason)
    {
        return Fact("a tile shows the game's icon and no number: " + LookReason(reason));
    }

    /// <summary>Once: the condition switch replaced its icon after T7UI linked the tile, and T7UI follows the new one.</summary>
    public static string IconFollowed()
    {
        return Fact("a condition switch replaced its icon after T7UI linked the tile; T7UI now reads the switch's current icon");
    }

    /// <summary>The words for a game-look reason, also used by the tests.</summary>
    public static string LookReason(MatchTileGameLook reason)
    {
        return reason switch
        {
            MatchTileGameLook.OtherIcon => "the game shows another icon in the condition switch (for example the injury icon)",
            MatchTileGameLook.IconHidden => "the game hides the condition icon",
            MatchTileGameLook.IconFaded => "the game fades the condition icon out",
            MatchTileGameLook.NoIcon => "the condition switch holds no condition icon at the moment",
            _ => "unknown reason",
        };
    }

    /// <summary>Once per reason at each report (the end of a walk, a list leaving the screen, a switch-off): how many tiles kept the game's look since the last report.</summary>
    public static string Left(MatchTileLeft reason, int count)
    {
        return Fact(LogText.Count(count, "tile") + " kept the game's look: " + Reason(reason));
    }

    /// <summary>Once: texts in rows the list no longer shows (while the list itself is on screen) were taken out at the periodic check.</summary>
    public static string RowsLetGo(int removed)
    {
        return Fact(LogText.Count(removed, "text") + " in " + LogText.OneOrMany(removed, "a row", "rows")
            + " the list no longer shows " + LogText.OneOrMany(removed, "was", "were") + " taken out");
    }

    /// <summary>A live switch-on, after one walk of the open screens.</summary>
    public static string SwitchedOn(int lists, int tiles, int added, int bound, int failed)
    {
        return OnLine(Prefix + "switched on live: ", lists, tiles, added, bound, failed);
    }

    /// <summary>A live switch-off or a fail-safe removal.</summary>
    public static string SwitchedOff(int removed, int failed)
    {
        return OffLine(Prefix + "switched off: ", removed, failed);
    }

    /// <summary>
    /// The screen's switch turned on live (REQ-SET-04), after one walk of the open screens, for example
    /// "T7UI match-tiles screen MatchScreen switched on live: 1 squad bar list, 11 tiles seen, 11 texts added, 11 bound at once".
    /// </summary>
    public static string ScreenOn(Screen screen, int lists, int tiles, int added, int bound, int failed)
    {
        return OnLine(Prefix + "screen " + ScreenCatalogue.Key(screen) + " switched on live: ", lists, tiles, added, bound, failed);
    }

    /// <summary>
    /// The screen's switch turned off live (REQ-SET-04), for example
    /// "T7UI match-tiles screen MatchScreen switched off live: 11 texts removed, the game's tiles restored".
    /// </summary>
    public static string ScreenOff(Screen screen, int removed, int failed)
    {
        return OffLine(Prefix + "screen " + ScreenCatalogue.Key(screen) + " switched off live: ", removed, failed);
    }

    /// <summary>A list left the screen: its texts were taken out at the frame step and it is no longer followed.</summary>
    public static string ListLeft(int removed)
    {
        return Prefix + "a squad bar list left the screen: " + LogText.Count(removed, "text") + " taken out";
    }

    /// <summary>The words for a reason, also used by the tests.</summary>
    public static string Reason(MatchTileLeft reason)
    {
        return reason switch
        {
            MatchTileLeft.NoContent => "the tile's content did not appear within ten seconds",
            MatchTileLeft.UnknownShape => "the condition switch is in neither the expanded nor the collapsed tile shape",
            MatchTileLeft.NoIcon => "the condition switch holds no condition icon",
            MatchTileLeft.IconPathUnread => "the condition icon's binding could not be read",
            MatchTileLeft.NotConditionPath => "the condition icon's binding is not a Condition path",
            MatchTileLeft.BookFull => "more tiles than T7UI follows at once",
            _ => "unknown reason",
        };
    }

    // A research fact: "T7UI match-tiles debug: fact: ...", one line, bounded.
    private static string Fact(string text)
    {
        return DebugLines.Fact(FeatureId, "fact: " + text);
    }

    private static string OnLine(string start, int lists, int tiles, int added, int bound, int failed)
    {
        string line = start + LogText.Count(lists, "squad bar list") + ", " + LogText.Count(tiles, "tile") + " seen, "
            + LogText.Count(added, "text") + " added, " + bound.ToString(CultureInfo.InvariantCulture) + " bound at once";
        return failed > 0 ? line + string.Format(CultureInfo.InvariantCulture, "; {0} failed", failed) : line;
    }

    private static string OffLine(string start, int removed, int failed)
    {
        string line = start + LogText.Count(removed, "text") + " removed, the game's tiles restored";
        return failed > 0 ? line + "; " + LogText.Count(failed, "step") + " failed" : line;
    }

    private static string KindWord(MatchTileKind kind)
    {
        return kind switch
        {
            MatchTileKind.Expanded => "expanded",
            MatchTileKind.Collapsed => "collapsed",
            _ => "unknown",
        };
    }

    private static string Part(string? text)
    {
        return LogText.OneLine(string.IsNullOrEmpty(text) ? "unknown" : text, PartLength);
    }
}
