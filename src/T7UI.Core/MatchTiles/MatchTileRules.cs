// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MatchTiles;

/// <summary>
/// The rules that recognise a squad bar list and the shape of its tiles (REQ-MATCH-01,
/// REQ-CORE-05), and the bounds the match tiles keep. Pure: no game or Unity types; the plugin
/// reads names and types from the live tree and passes them in.
/// </summary>
public static class MatchTileRules
{
    /// <summary>
    /// How many frames a tile whose content is not there yet is looked at again (about ten
    /// seconds at 60 frames a second, as D-050), before it is left as the game shows it.
    /// </summary>
    public const int PendingFrames = 600;

    /// <summary>How often, in frames (about half a second), the tiles with a value check again whether the game now shows its injury icon.</summary>
    public const int RecheckFrames = 30;

    /// <summary>How often, in frames, remembered lists are checked to still be on screen, until the game's detach event is seen.</summary>
    public const int ValidityFrames = 60;

    /// <summary>The most squad bar lists T7UI follows at once (the bar has three: expanded, collapsed, subs only).</summary>
    public const int ListLimit = 8;

    /// <summary>The most texts one list holds (a squad bar shows at most about twenty tiles).</summary>
    public const int TextsPerList = 64;

    /// <summary>How deep under a tile's binding root the condition switch is looked for (the expanded tile has it 8 levels down).</summary>
    public const int MaxTileDepth = 12;

    /// <summary>How deep under a list element the tiles' binding roots are looked for (8 levels in the dumps).</summary>
    public const int MaxListDepth = 12;

    /// <summary>How many frame steps a tile looks at its switch again after a value or a bind reached its text, as the resolved styles can lag a frame.</summary>
    public const int SoonChecks = 2;

    /// <summary>The most tiles queued for that early look at once.</summary>
    public const int SoonLimit = 128;

    /// <summary>The most texts of rows no longer on screen taken out in one check (every ValidityFrames frames).</summary>
    public const int PrunePerStep = 32;

    /// <summary>
    /// The kind of list from its list binding path and its element name. Squad when the path's
    /// last part is SquadOverviewPlayerInformation: the last part is compared exactly, and the
    /// parts before it vary in case in the game's templates (match.Tactic, match.tactic), so they
    /// are not compared; the name is not needed. Subs when the whole path is the key "sublist"
    /// and the name is one of the substitutes' list names in the squad overview template, both
    /// compared exactly, as the key alone is too short to be sure of. Otherwise None.
    /// </summary>
    public static MatchListKind ListKindOf(string? listPath, string? listName)
    {
        string? leaf = Leaf(listPath);
        if (leaf is null)
        {
            return MatchListKind.None;
        }

        if (string.Equals(leaf, MatchTileNames.SquadListLeaf, StringComparison.Ordinal))
        {
            return MatchListKind.Squad;
        }

        return string.Equals(listPath, MatchTileNames.SubsListBinding, StringComparison.Ordinal) && IsSubsListName(listName)
            ? MatchListKind.Subs
            : MatchListKind.None;
    }

    /// <summary>
    /// The tile's shape from the condition switch's surroundings: Expanded when the switch's
    /// parent is the game's SITemporaryClassOnChange line and the rating's background is a
    /// sibling of the switch; Collapsed when the parent is a plain container and the rating is
    /// not beside it; None for any other shape, which keeps the game's look.
    /// </summary>
    public static MatchTileKind KindOf(bool parentIsClassOnChange, bool ratingIsSibling)
    {
        if (parentIsClassOnChange)
        {
            return ratingIsSibling ? MatchTileKind.Expanded : MatchTileKind.None;
        }

        return ratingIsSibling ? MatchTileKind.None : MatchTileKind.Collapsed;
    }

    /// <summary>
    /// True when the path read from the game's condition icon at runtime ends with the part
    /// Condition, so T7UI's text binds the same value the icon draws. A path that does not is
    /// never used: the tile then keeps the game's look.
    /// </summary>
    public static bool IsConditionPath(string? path)
    {
        return string.Equals(Leaf(path), MatchTileNames.ConditionLeaf, StringComparison.Ordinal);
    }

    /// <summary>True when a tile first seen at frame born has waited longer than PendingFrames at frame now.</summary>
    public static bool IsPendingExpired(int born, int now)
    {
        return now - born > PendingFrames;
    }

    /// <summary>True on the frames where a periodic step with this period runs (every period-th frame).</summary>
    public static bool IsDue(int frame, int period)
    {
        if (period < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(period), period, "The period must be at least 1.");
        }

        return frame % period == 0;
    }

    private static bool IsSubsListName(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return false;
        }

        IReadOnlyList<string> names = MatchTileNames.SubsListNames;
        int count = names.Count;
        for (int i = 0; i < count; i++)
        {
            if (string.Equals(name, names[i], StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    // The part after the last dot; null for a missing or empty path or one ending with a dot.
    private static string? Leaf(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        int dot = path.LastIndexOf('.');
        if (dot == path.Length - 1)
        {
            return null;
        }

        return dot < 0 ? path : path.Substring(dot + 1);
    }
}
