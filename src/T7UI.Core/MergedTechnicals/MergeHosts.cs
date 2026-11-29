// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;

namespace T7UI.Core.MergedTechnicals;

/// <summary>
/// Which screen switch gates a merged pair (REQ-SET-04), from the names of its list's ancestors.
/// The hover tooltip sits under the game's floating element (#FloatingElement and
/// #floating-element-root in live dumps), which is under no panel; every other place (the player
/// profile, and individual training and the match player report once seen) counts as the
/// profile. Read once per pair when it is accepted, never per row or per frame.
/// </summary>
public static class MergeHosts
{
    /// <summary>The name of the game's floating element that hosts the hover tooltip.</summary>
    public const string FloatingElement = "FloatingElement";

    /// <summary>The name of the safe area root inside the floating element.</summary>
    public const string FloatingRoot = "floating-element-root";

    /// <summary>The most ancestors one walk reads; a deeper tree counts as the profile.</summary>
    public const int MaxDepth = 64;

    /// <summary>True for an element name that marks the hover tooltip's host. Exact and case-sensitive, as UI Toolkit names are.</summary>
    public static bool IsTooltipHost(string? name)
    {
        return string.Equals(name, FloatingElement, StringComparison.Ordinal)
            || string.Equals(name, FloatingRoot, StringComparison.Ordinal);
    }

    /// <summary>
    /// The screen for a list's ancestor names, nearest first: PlayerTooltip when one of the first
    /// <see cref="MaxDepth"/> names is a tooltip host, otherwise PlayerProfile. Null names (an
    /// element without a name, or the unused end of the plugin's reused name buffer) are
    /// skipped; a null list reads as the profile. The plugin's walk calls this with the names it
    /// collected, so the Core tests cover the rule it runs.
    /// </summary>
    public static Screen ScreenOf(IReadOnlyList<string?>? ancestorNames)
    {
        if (ancestorNames is null)
        {
            return Screen.PlayerProfile;
        }

        int count = Math.Min(ancestorNames.Count, MaxDepth);
        for (int i = 0; i < count; i++)
        {
            if (IsTooltipHost(ancestorNames[i]))
            {
                return Screen.PlayerTooltip;
            }
        }

        return Screen.PlayerProfile;
    }
}
