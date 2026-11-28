// SPDX-License-Identifier: GPL-3.0-only
using System.Text;

namespace T7UI.Core.Settings;

/// <summary>The settings log lines (coding patterns sections 6 and 8).</summary>
public static class SettingsText
{
    /// <summary>The line written after the settings file was read again.</summary>
    public const string Reloaded = "T7UI settings reloaded";

    /// <summary>Written when General.DebugLog turns on, and at start while it is on.</summary>
    public const string DebugOn = "T7UI debug log on";

    /// <summary>Written when General.DebugLog turns off.</summary>
    public const string DebugOff = "T7UI debug log off";

    /// <summary>The word for an empty list in every settings line and the self-check report.</summary>
    public const string None = "none";

    /// <summary>The word for a value T7UI could not read.</summary>
    public const string Unknown = "unknown";

    /// <summary>
    /// The one line for a rejected value, for example
    /// "T7UI settings: Colours.AttributeThresholds ignored, keeping the last good value: needs 4 colours for 3 thresholds".
    /// The problem goes through LogText.OneLine.
    /// </summary>
    public static string Ignored(string section, string key, string problem)
    {
        return "T7UI settings: " + section + "." + key + " ignored, keeping the last good value: " + LogText.OneLine(problem);
    }

    /// <summary>The items joined with ", ", or "none" for a null or empty list.</summary>
    public static string ListOrNone(IReadOnlyList<string>? items)
    {
        if (items is null || items.Count == 0)
        {
            return None;
        }

        StringBuilder text = new();
        for (int i = 0; i < items.Count; i++)
        {
            if (i > 0)
            {
                _ = text.Append(", ");
            }

            _ = text.Append(items[i]);
        }

        return text.ToString();
    }

    /// <summary>The preset's settings name, for example "KRoll93Style"; "unknown" for a value that is not a defined preset.</summary>
    public static string PresetName(Preset preset)
    {
        return preset switch
        {
            Preset.Game => nameof(Preset.Game),
            Preset.KRoll93Style => nameof(Preset.KRoll93Style),
            Preset.ColourBlindSafe => nameof(Preset.ColourBlindSafe),
            _ => Unknown,
        };
    }

    /// <summary>
    /// The debug line with the settings now in use, written at start and after each reload
    /// while General.DebugLog is on, for example
    /// "T7UI settings debug: Enabled true, Preset Game, colour overrides none, features off none, screens off none, badge main menu on, top bar on".
    /// The lists are setting names (scale names, Features keys); empty lists read "none".
    /// </summary>
    public static string Snapshot(
        bool enabled,
        Preset preset,
        IReadOnlyList<string>? colourOverrides,
        IReadOnlyList<string>? featuresOff,
        ScreenSwitches screens,
        bool badgeMainMenu,
        bool badgeTopBar)
    {
        return DebugLines.Prefix("settings")
            + "Enabled " + (enabled ? "true" : "false")
            + ", Preset " + PresetName(preset)
            + ", colour overrides " + ListOrNone(colourOverrides)
            + ", features off " + ListOrNone(featuresOff)
            + ", screens off " + screens.OffList()
            + ", badge main menu " + OnOff(badgeMainMenu)
            + ", top bar " + OnOff(badgeTopBar);
    }

    /// <summary>"on" or "off".</summary>
    public static string OnOff(bool on)
    {
        return on ? "on" : "off";
    }
}
