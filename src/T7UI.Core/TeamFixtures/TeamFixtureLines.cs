// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.TeamFixtures;

/// <summary>
/// The team fixtures' log lines (REQ-FIX-05): one when the first tile shows, one each time the
/// number of tiles shown changes, and one if the date cannot be formatted. Never one per tile or
/// per step.
/// </summary>
public static class TeamFixtureLines
{
    /// <summary>The feature id every line starts with after "T7UI ".</summary>
    public const string FeatureId = "team-fixtures";

    /// <summary>The start of every line.</summary>
    public const string Prefix = "T7UI " + FeatureId;

    /// <summary>The line written when the number of tiles shown changes.</summary>
    public static string Shown(int count)
    {
        return Prefix + " shown " + LogText.Count(count, "tile");
    }

    /// <summary>
    /// The line written once, when the first tile shows and the feature counts as working.
    /// </summary>
    public static string FirstShown()
    {
        return Prefix + " first tile shown";
    }

    /// <summary>
    /// The line written once when the tiles' date cannot be set up, so no tile shows. It cuts the
    /// reason to one line.
    /// </summary>
    public static string DateRouteFailed(string? reason)
    {
        string part = LogText.OneLine(reason);
        return Prefix + " date not formatted: " + (part.Length == 0 ? "unknown" : part);
    }
}
