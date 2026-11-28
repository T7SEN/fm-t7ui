// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;
using System.Text;

using T7UI.Core.Settings;

namespace T7UI.Core.Health;

/// <summary>
/// The self-check report written on the first start on a new game build (REQ-HEALTH-01): its
/// file name, its text and the one summary line for LogOutput.log.
/// </summary>
public static class SelfCheckReport
{
    /// <summary>"selfcheck-" + build.FileSafe + ".txt", for example "selfcheck-27.1.1-2511875.txt".</summary>
    public static string FileName(BuildId build)
    {
        ArgumentNullException.ThrowIfNull(build);
        return "selfcheck-" + build.FileSafe + ".txt";
    }

    /// <summary>
    /// The report text, "\n" line ends, ending with a line break. Header lines in this order:
    /// "T7UI self-check", "T7UI: {version}", "Game: {Product}", "Store: {Store}",
    /// "BepInEx: {bepInEx}", "Written: {writtenAt}", "Badge: {HealthText.Badge(summary)}", a
    /// blank line, then one line per row: "{word}: {id} ({name})", plus ": {reason}" when
    /// disabled, using the HealthText.KindWord words.
    /// </summary>
    public static string Text(string t7uiVersion, BuildId build, string bepInExVersion, string writtenAt, IReadOnlyList<FeatureRow> rows, HealthSummary summary)
    {
        return Build(t7uiVersion, build, bepInExVersion, writtenAt, rows, summary, null);
    }

    /// <summary>
    /// The report text with the settings in use (P6): the same as the other overload, with
    /// these lines after the "Badge:" line: "Preset: {name}", "Colour overrides: {scale names
    /// or none}", "Screens off: {keys or none}" and "Debug log: {on or off}".
    /// </summary>
    public static string Text(string t7uiVersion, BuildId build, string bepInExVersion, string writtenAt, IReadOnlyList<FeatureRow> rows, HealthSummary summary, SettingsReport settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return Build(t7uiVersion, build, bepInExVersion, writtenAt, rows, summary, settings);
    }

    /// <summary>
    /// The one log line, for example
    /// "T7UI self-check: 1 of 1 working (0 OK, 1 not checked yet, 0 disabled, 0 off), report selfcheck-27.1.1-2511875.txt".
    /// The four counts come from the rows that count on the badge (FeatureInfo.CountsOnBadge),
    /// so they add up to what the badge counts; the report file still lists every row.
    /// "working" is summary.Working of summary.SwitchedOn.
    /// </summary>
    public static string SummaryLine(HealthSummary summary, IReadOnlyList<FeatureRow> rows, string fileName)
    {
        ArgumentNullException.ThrowIfNull(rows);
        int ok = 0;
        int unverified = 0;
        int disabled = 0;
        int off = 0;
        foreach (FeatureRow row in rows)
        {
            if (!row.Info.CountsOnBadge)
            {
                continue;
            }

            switch (row.Health.Kind)
            {
                case HealthKind.Ok:
                    ok++;
                    break;
                case HealthKind.Unverified:
                    unverified++;
                    break;
                case HealthKind.Disabled:
                    disabled++;
                    break;
                case HealthKind.Off:
                    off++;
                    break;
            }
        }

        return string.Format(
            CultureInfo.InvariantCulture,
            "T7UI self-check: {0} of {1} working ({2} {3}, {4} {5}, {6} {7}, {8} {9}), report {10}",
            summary.Working,
            summary.SwitchedOn,
            ok,
            HealthText.KindWord(HealthKind.Ok),
            unverified,
            HealthText.KindWord(HealthKind.Unverified),
            disabled,
            HealthText.KindWord(HealthKind.Disabled),
            off,
            HealthText.KindWord(HealthKind.Off),
            fileName);
    }

    private static string Build(string t7uiVersion, BuildId build, string bepInExVersion, string writtenAt, IReadOnlyList<FeatureRow> rows, HealthSummary summary, SettingsReport? settings)
    {
        ArgumentNullException.ThrowIfNull(build);
        ArgumentNullException.ThrowIfNull(rows);
        StringBuilder text = new();
        _ = text.Append("T7UI self-check\n");
        _ = text.Append("T7UI: ").Append(t7uiVersion).Append('\n');
        _ = text.Append("Game: ").Append(build.Product).Append('\n');
        _ = text.Append("Store: ").Append(build.Store).Append('\n');
        _ = text.Append("BepInEx: ").Append(bepInExVersion).Append('\n');
        _ = text.Append("Written: ").Append(writtenAt).Append('\n');
        _ = text.Append("Badge: ").Append(HealthText.Badge(summary)).Append('\n');
        if (settings is not null)
        {
            AppendSettings(text, settings);
        }

        _ = text.Append('\n');
        foreach (FeatureRow row in rows)
        {
            FeatureHealth health = row.Health;
            _ = text.Append(HealthText.KindWord(health.Kind)).Append(": ").Append(row.Info.Id)
                .Append(" (").Append(row.Info.Name).Append(row.Info.IsDev ? " (dev)" : string.Empty).Append(')');

            // A blank reason adds nothing, so no line ends in a bare colon.
            if (health.Kind == HealthKind.Disabled && !string.IsNullOrEmpty(health.Reason))
            {
                _ = text.Append(": ").Append(health.Reason);
            }

            _ = text.Append('\n');
        }

        return text.ToString();
    }

    private static void AppendSettings(StringBuilder text, SettingsReport settings)
    {
        // Each part stays on one line, so a stray line break cannot start a fake row.
        _ = text.Append("Preset: ").Append(SettingsText.PresetName(settings.Preset)).Append('\n');
        _ = text.Append("Colour overrides: ").Append(LogText.OneLine(SettingsText.ListOrNone(settings.ColourOverrides))).Append('\n');
        _ = text.Append("Screens off: ").Append(settings.Screens.OffList()).Append('\n');
        _ = text.Append("Debug log: ").Append(SettingsText.OnOff(settings.DebugLog)).Append('\n');
    }
}
