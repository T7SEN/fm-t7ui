// SPDX-License-Identifier: GPL-3.0-only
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
}
