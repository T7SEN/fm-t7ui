// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MergedTechnicals;

/// <summary>
/// The binding path rules of the merged-technicals feature (REQ-PLAYER-01 to REQ-PLAYER-03,
/// REQ-CORE-05). A list is recognised by the exact end of its list binding path, a name the
/// game's templates define, never by an element name or a displayed word. The goalkeeper lists
/// (".AttributesGoalkeeping", ".AttributesTechnicalGoalkeeping") never match, so the goalkeeper
/// view stays as the game shows it by construction.
/// </summary>
public static class MergePaths
{
    /// <summary>The end of the Technical list's binding path ("Person.AttributesTechnical", "player.AttributesTechnical").</summary>
    public const string TechnicalEnd = ".AttributesTechnical";

    /// <summary>The end of the Set Pieces list's binding path.</summary>
    public const string SetPiecesEnd = ".AttributesSetPieces";

    /// <summary>The end of a row's name text binding path ("attribute.AttributeTypeInfo.Name").</summary>
    public const string NameTextEnd = ".AttributeTypeInfo.Name";

    /// <summary>The role of a list from its binding path; a path with nothing before the end is no list of ours.</summary>
    public static ListRole RoleOf(string? path)
    {
        if (path is null)
        {
            return ListRole.None;
        }

        if (path.Length > TechnicalEnd.Length && path.EndsWith(TechnicalEnd, StringComparison.Ordinal))
        {
            return ListRole.Technical;
        }

        if (path.Length > SetPiecesEnd.Length && path.EndsWith(SetPiecesEnd, StringComparison.Ordinal))
        {
            return ListRole.SetPieces;
        }

        return ListRole.None;
    }

    /// <summary>The part before the end ("Person", "player"), or null for a path that is not ours.</summary>
    public static string? PrefixOf(string? path)
    {
        return RoleOf(path) switch
        {
            ListRole.Technical => path!.Substring(0, path.Length - TechnicalEnd.Length),
            ListRole.SetPieces => path!.Substring(0, path.Length - SetPiecesEnd.Length),
            _ => null,
        };
    }

    /// <summary>
    /// True when the two paths are the Technical and Set Pieces lists of the same object: the
    /// same prefix, compared without making new strings.
    /// </summary>
    public static bool IsPair(string? technicalPath, string? setPiecesPath)
    {
        if (RoleOf(technicalPath) != ListRole.Technical || RoleOf(setPiecesPath) != ListRole.SetPieces)
        {
            return false;
        }

        int length = technicalPath!.Length - TechnicalEnd.Length;
        return length == setPiecesPath!.Length - SetPiecesEnd.Length
            && string.CompareOrdinal(technicalPath, 0, setPiecesPath, 0, length) == 0;
    }

    /// <summary>True for the binding path of a row's attribute name text.</summary>
    public static bool IsNameTextPath(string? path)
    {
        return path is not null && path.EndsWith(NameTextEnd, StringComparison.Ordinal);
    }

    /// <summary>
    /// The place a pair is logged under: the binding prefix and the Technical container's element
    /// name, for example "Person/Technical" or "player/Technicalk". Used for log lines only,
    /// never to decide anything.
    /// </summary>
    public static string PlaceKey(string? technicalPath, string? containerName)
    {
        string prefix = PrefixOf(technicalPath) ?? "?";
        return prefix + "/" + (string.IsNullOrEmpty(containerName) ? "-" : containerName);
    }
}
