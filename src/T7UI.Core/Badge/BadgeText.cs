// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

namespace T7UI.Core.Badge;

/// <summary>The fixed English words of the badge and the health panel, and the badge's log lines.</summary>
public static class BadgeText
{
    /// <summary>The panel heading.</summary>
    public const string PanelTitle = "T7UI health";

    /// <summary>The line above the copyable block.</summary>
    public const string IssueHeading = "For an issue report, copy this block:";

    /// <summary>The copy button.</summary>
    public const string Copy = "Copy";

    /// <summary>The copy button after a copy.</summary>
    public const string Copied = "Copied";

    /// <summary>The close button.</summary>
    public const string Close = "Close";

    /// <summary>The one Info line the first time in a session the badge appears in a place.</summary>
    public static string ShownLine(BadgePlace place)
    {
        return place == BadgePlace.MainMenu
            ? "T7UI badge shown on the main menu"
            : "T7UI badge shown in the top bar";
    }

    /// <summary>
    /// The Info line when the top bar's colour behind the badge is first read or changes: the
    /// colour at both ends of the bar's gradient as #RRGGBBAA (one colour when both ends match),
    /// or that it could not be read, so a user's log shows which icon colour rule applied
    /// (decision D-041).
    /// </summary>
    public static string BackdropLine(RgbaColour? start, RgbaColour? end)
    {
        if (start is not { } first || end is not { } second)
        {
            return "T7UI badge top bar colour not readable; the icon takes the bar's text colour";
        }

        return first == second
            ? "T7UI badge top bar colour " + first.ToString()
            : "T7UI badge top bar colour " + first.ToString() + " to " + second.ToString();
    }
}
