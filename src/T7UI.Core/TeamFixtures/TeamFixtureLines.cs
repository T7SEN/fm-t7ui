// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// The team fixtures' log lines (REQ-FIX-05): one when the first row shows, one each time the
/// number of rows the box shows changes, one if the date cannot be set up or never fills, one if
/// the date box stays out of sight, and one for each team whose texts never all bind. None of them comes
/// per row or per step. A box that goes takes its count with it without a line, and the next
/// box's rows log theirs.
/// </summary>
public static class TeamFixtureLines
{
    /// <summary>The feature id every line starts with after "T7UI ".</summary>
    public const string FeatureId = "team-fixtures";

    /// <summary>The start of every line.</summary>
    public const string Prefix = "T7UI " + FeatureId;

    /// <summary>The line written when the number of rows the box shows changes.</summary>
    public static string Shown(int count)
    {
        return Prefix + " shown " + LogText.Count(count, "row");
    }

    /// <summary>
    /// The line written once, when the first row shows and the feature counts as working.
    /// </summary>
    public static string FirstShown()
    {
        return Prefix + " first row shown";
    }

    /// <summary>
    /// The line written once when the rows' date cannot be set up, so no row shows. It cuts the
    /// reason to one line.
    /// </summary>
    public static string DateRouteFailed(string? reason)
    {
        string part = LogText.OneLine(reason);
        return Prefix + " date not formatted: " + (part.Length == 0 ? "unknown" : part);
    }

    /// <summary>
    /// Why the feature switches off when a row's date never fills while its other texts do. The
    /// feature table logs it once, after "T7UI team-fixtures disabled: ", and the panel shows it.
    /// </summary>
    public static string DateNotFilled(string format)
    {
        return "the date format " + format + " gave no date";
    }

    /// <summary>
    /// The line written once when the game's date box has not been on screen for a while. The
    /// rows copy its date, so none shows until it is; the feature keeps looking, more slowly.
    /// </summary>
    public static string DateBoxWaiting()
    {
        return Prefix + " date box not found yet, rows wait for it";
    }

    /// <summary>
    /// The line written once per team slot and session when some of the slot's texts never
    /// bind, so that team gets no row. Either the club has no such team, the team has no next
    /// match, or a game update renamed a path; the line cannot tell which, so the feature's health
    /// stays as it is.
    /// </summary>
    public static string NothingRead(TeamSlot slot)
    {
        return Prefix + " " + TeamFixturePaths.Name(slot) + " not read: the club has no such team, the team has no next match, or a game update changed its data";
    }
}
