// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

using T7UI.Core.Settings;

namespace T7UI.Core.MergedTechnicals;

/// <summary>
/// The merged-technicals log lines, one line each: the install, the decisive facts
/// the in-game round needs (runtime list and item types, the culture and the runtime's
/// globalisation mode), the first merge of each place, every place left as the game shows it
/// with its reason, and live switches with counts, per feature and per screen. Each is logged
/// once per event or place, never once per row or per frame. The research facts ("fact:") are
/// debug lines (<see cref="DebugLines.Fact"/>), written only while General.DebugLog is on
/// (REQ-SET-05). Game texts are cut to one line and numbers are written the same in every culture.
/// </summary>
public static class MergedLines
{
    /// <summary>The feature id every line starts with.</summary>
    public const string FeatureId = "merged-technicals";

    private const string Prefix = "T7UI " + FeatureId + " ";
    private const int PartLength = 80;

    /// <summary>The line written once the patches are in place.</summary>
    public static string Installed()
    {
        return Prefix + "installed: postfixes on SI.Bindable.StreamedObjectList.SetList, StreamedListView.OnAttachToPanel and "
            + "StreamedListView.OnDetachFromPanel; Technical and Set Pieces lists in one column become one list";
    }

    /// <summary>Once at install: the culture the names are ordered in and the facts it was chosen from.</summary>
    public static string Culture(CultureChoice choice, string? currentLanguage, string? defaultCulture, string? windowsCulture, string invariantMode, string useNls, bool icu)
    {
        ArgumentNullException.ThrowIfNull(choice);

        return Fact(string.Format(
            CultureInfo.InvariantCulture,
            "names ordered in culture {0} (from {1}); game language \"{2}\", game default culture \"{3}\", Windows culture \"{4}\"; invariant mode {5}, UseNls {6}, ICU {7}",
            choice.Name,
            SourceText(choice.Source),
            Part(currentLanguage),
            Part(defaultCulture),
            Part(windowsCulture),
            Part(invariantMode),
            Part(useNls),
            icu ? "yes" : "no"));
    }

    /// <summary>Once, when neither of the game's language strings names a culture.</summary>
    public static string NotMapped(string? currentLanguage, string? defaultCulture)
    {
        return Fact(string.Format(
            CultureInfo.InvariantCulture,
            "the game's language \"{0}\" and default culture \"{1}\" name no culture; names are ordered by the invariant culture's linguistic comparison",
            Part(currentLanguage),
            Part(defaultCulture)));
    }

    /// <summary>The game's language changed during the session: remembered orders are dropped.</summary>
    public static string LanguageChanged(string? before, string? after)
    {
        return string.Format(CultureInfo.InvariantCulture, Prefix + "language changed: names now ordered in culture {0} (was {1})", Part(after), Part(before));
    }

    /// <summary>Once: the first time the game gives an attribute list its items.</summary>
    public static string FirstBind(string? path, string? listType, int count, bool sourceIsPassed)
    {
        return Fact(string.Format(
            CultureInfo.InvariantCulture,
            "the game gave {0} a {1} of {2} through SetList; SourceData is that same list: {3}",
            Part(path),
            Part(listType),
            LogText.Count(count, "item"),
            sourceIsPassed ? "yes" : "no"));
    }

    /// <summary>Once: the runtime types and counts of the first pair merged, and whether the list keeps the merged list itself as its data.</summary>
    public static string FirstMerge(string? technicalType, int technical, string? setPiecesType, int setPieces, string? itemType, string? mergedType, int itemCount, bool sourceIsMerged)
    {
        return Fact(string.Format(
            CultureInfo.InvariantCulture,
            "first pair: Technical {0} of {1}, Set Pieces {2} of {3}, items {4}; merged list {5} of {6}; list ItemCount after the merge {7}; SourceData is the merged list: {8}",
            Part(technicalType),
            technical,
            Part(setPiecesType),
            setPieces,
            Part(itemType),
            Part(mergedType),
            technical + setPieces,
            itemCount,
            sourceIsMerged ? "yes" : "no"));
    }

    /// <summary>Once per place: the first pair there shown merged and in order.</summary>
    public static string Merged(string? place, int technical, int setPieces, bool remembered)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            Prefix + "merged {0} + {1} rows and ordered ({2}, order {3})",
            technical,
            setPieces,
            Part(place),
            remembered ? "remembered" : "worked out from the shown names");
    }

    /// <summary>Once per place and reason: a pair given back to the game.</summary>
    public static string GivenUp(string? place, string? reason)
    {
        return string.Format(CultureInfo.InvariantCulture, Prefix + "left as the game shows ({0}): {1}", Part(place), Part(reason, 160));
    }

    /// <summary>Once per place: a Technical or Set Pieces list with no partner beside it in one column.</summary>
    public static string NotPaired(string? place, PairSearch search)
    {
        string reason = search == PairSearch.Ambiguous
            ? "more than one partner list sits beside it"
            : "no partner list sits beside it in one column";
        return string.Format(CultureInfo.InvariantCulture, Prefix + "left as the game shows ({0}): {1}", Part(place), reason);
    }

    /// <summary>Once per place: a pair the loop guard stopped tries again after a quiet spell.</summary>
    public static string Retried(string? place, int retry, int max)
    {
        return string.Format(CultureInfo.InvariantCulture, Prefix + "merging again after a quiet spell ({0}, try {1} of {2})", Part(place), retry, max);
    }

    /// <summary>Once per place: the order was put right once after a bind.</summary>
    public static string Corrected(string? place)
    {
        return string.Format(CultureInfo.InvariantCulture, Prefix + "order corrected once ({0})", Part(place));
    }

    /// <summary>Once per place: the game changed the Technical list's items by a route T7UI does not patch.</summary>
    public static string Changed(string? place)
    {
        return Fact(string.Format(CultureInfo.InvariantCulture, "the game changed the merged list's items without SetList ({0}); merged again", Part(place)));
    }

    /// <summary>After the install and on a live switch-on: the walk of the open screens.</summary>
    public static string OpenScreens(int lists, int failed)
    {
        return Counted("open screens walked: " + LogText.Count(lists, "Technical list") + " queued to merge", failed);
    }

    /// <summary>A live switch-off.</summary>
    public static string SwitchedOff(int pairs, int failed)
    {
        return Counted("switched off live: " + LogText.Count(pairs, "pair") + " back to the game's two lists", failed);
    }

    /// <summary>The fail-safe or a failed install took the feature's changes out.</summary>
    public static string Removed(int pairs, int failed)
    {
        return Counted("removed: " + LogText.Count(pairs, "pair") + " back to the game's two lists", failed);
    }

    /// <summary>
    /// A screen switched off live while the feature stays on (REQ-SET-04): that screen's pairs
    /// went back to the game's two lists, for example
    /// "T7UI merged-technicals screen PlayerTooltip switched off live: 2 pairs back to the game's two lists".
    /// </summary>
    public static string ScreenOff(Screen screen, int pairs, int failed)
    {
        return Counted("screen " + ScreenCatalogue.Key(screen) + " switched off live: " + LogText.Count(pairs, "pair") + " back to the game's two lists", failed);
    }

    /// <summary>
    /// A screen switched on live (REQ-SET-04): the open screens were walked once and the lists
    /// found were queued to merge, for example
    /// "T7UI merged-technicals screen PlayerProfile switched on live: open screens walked, 1 Technical list queued to merge".
    /// </summary>
    public static string ScreenOn(Screen screen, int lists, int failed)
    {
        return Counted("screen " + ScreenCatalogue.Key(screen) + " switched on live: open screens walked, " + LogText.Count(lists, "Technical list") + " queued to merge", failed);
    }

    /// <summary>Once per session: the pair limit was reached.</summary>
    public static string PairsFull(int max)
    {
        return string.Format(CultureInfo.InvariantCulture, Prefix + "pair limit reached: {0} pairs on screen; further pairs are left as the game shows them", max);
    }

    /// <summary>Once per session: lists waited for their partner longer than the bounded wait.</summary>
    public static string NotFound(int lists)
    {
        return Fact(LogText.Count(lists, "attribute list") + " " + LogText.OneOrMany(lists, "was", "were")
            + " not on screen with a partner within ten seconds; "
            + LogText.OneOrMany(lists, "it is left as the game shows it", "they are left as the game shows them"));
    }

    private static string SourceText(CultureSource source)
    {
        return source switch
        {
            CultureSource.GameLanguage => "the game's language",
            CultureSource.GameDefaultCulture => "the game's default culture",
            _ => "neither: invariant fallback",
        };
    }

    // A research fact: "T7UI merged-technicals debug: fact: ...", one line, bounded.
    private static string Fact(string text)
    {
        return DebugLines.Fact(FeatureId, "fact: " + text);
    }

    private static string Counted(string text, int failed)
    {
        string line = Prefix + text;
        return failed > 0
            ? line + string.Format(CultureInfo.InvariantCulture, "; {0} failed", failed)
            : line;
    }

    private static string Part(string? text, int max = PartLength)
    {
        return LogText.OneLine(text, max);
    }
}
