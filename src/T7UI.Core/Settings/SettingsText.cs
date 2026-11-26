// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Settings;

/// <summary>The settings log lines (coding patterns sections 6 and 8).</summary>
public static class SettingsText
{
    /// <summary>The line written after the settings file was read again.</summary>
    public const string Reloaded = "T7UI settings reloaded";

    /// <summary>
    /// The one line for a rejected value, for example
    /// "T7UI settings: Colours.AttributeThresholds ignored, keeping the last good value: needs 4 colours for 3 thresholds".
    /// The problem goes through LogText.OneLine.
    /// </summary>
    public static string Ignored(string section, string key, string problem)
    {
        return "T7UI settings: " + section + "." + key + " ignored, keeping the last good value: " + LogText.OneLine(problem);
    }
}
