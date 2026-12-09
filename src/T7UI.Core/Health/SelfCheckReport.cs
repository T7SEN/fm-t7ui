// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;
using System.Text;

using T7UI.Core.Settings;

namespace T7UI.Core.Health;

/// <summary>
/// The self-check report (REQ-HEALTH-01): its file name, its text, the rule for when a session
/// writes it and the one summary line for LogOutput.log. One report per game build; a session
/// writes it when the T7UI version, game build, store build or BepInEx build is new to the file,
/// for a dry run, and when the file was written with a Dev simulation on or after a forced error
/// (Dev.ThrowInHook).
/// </summary>
public static class SelfCheckReport
{
    /// <summary>The start of the header line that names the T7UI version, "T7UI: {version}".</summary>
    public const string VersionLinePrefix = "T7UI: ";

    /// <summary>The start of the header line that names the game build, "Game: {Product}".</summary>
    public const string GameLinePrefix = "Game: ";

    /// <summary>The start of the header line that names the store build, "Store: {Store}".</summary>
    public const string StoreLinePrefix = "Store: ";

    /// <summary>The start of the header line that names the BepInEx build, "BepInEx: {build}".</summary>
    public const string BepInExLinePrefix = "BepInEx: ";

    /// <summary>
    /// The start of every header line a Dev simulation adds. A report whose header has such a
    /// line is never kept as the record of a build (<see cref="ShouldWrite"/>).
    /// </summary>
    public const string DevLinePrefix = "Dev: ";

    /// <summary>The start of the header line a dry run adds (Dev.SimulateMissingAnchors).</summary>
    public const string SimulatedLinePrefix = DevLinePrefix + "simulated missing anchors: ";

    /// <summary>The header line of a report written while Dev.SimulateAllDisabled is on.</summary>
    public const string SimulatedAllLine = DevLinePrefix + "simulated all disabled";

    /// <summary>
    /// The header line of a report written in a session where Dev.ThrowInHook threw at least
    /// once (decision D-078). The features the test switched off stay off for the rest of that
    /// session, so the report does not describe a normal start.
    /// </summary>
    public const string ForcedErrorsLine = DevLinePrefix + "forced errors";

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
        return Build(t7uiVersion, build, bepInExVersion, writtenAt, rows, summary, null, Array.Empty<string>(), simulatedAllDisabled: false, forcedErrors: false);
    }

    /// <summary>
    /// The report text with the settings in use (P6): the same as the other overload, with
    /// these lines after the "Badge:" line: "Colour overrides: {scale names
    /// or none}", "Screens off: {keys or none}" and "Debug log: {on or off}".
    /// </summary>
    public static string Text(string t7uiVersion, BuildId build, string bepInExVersion, string writtenAt, IReadOnlyList<FeatureRow> rows, HealthSummary summary, SettingsReport settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return Build(t7uiVersion, build, bepInExVersion, writtenAt, rows, summary, settings, Array.Empty<string>(), simulatedAllDisabled: false, forcedErrors: false);
    }

    /// <summary>
    /// The report text with the settings in use and the features a dry run lists
    /// (Dev.SimulateMissingAnchors). Header lines in this order: "T7UI self-check",
    /// "T7UI: {version}", "Game:", "Store:", "BepInEx:", "Written:", "Badge:", then
    /// "Dev: simulated missing anchors: {ids separated by commas}" when
    /// <paramref name="simulatedMissing"/> is not empty, then "Colour overrides:",
    /// "Screens off:" and "Debug log:", a blank line and one line per row as in the other
    /// overloads. A report with the Dev line is never kept as the record of a build
    /// (<see cref="ShouldWrite"/>).
    /// </summary>
    public static string Text(string t7uiVersion, BuildId build, string bepInExVersion, string writtenAt, IReadOnlyList<FeatureRow> rows, HealthSummary summary, SettingsReport settings, IReadOnlyList<string> simulatedMissing)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(simulatedMissing);
        return Build(t7uiVersion, build, bepInExVersion, writtenAt, rows, summary, settings, simulatedMissing, simulatedAllDisabled: false, forcedErrors: false);
    }

    /// <summary>
    /// The report text with the settings in use and both Dev simulations. Header lines in this
    /// order: "T7UI self-check", "T7UI: {version}", "Game:", "Store:", "BepInEx:", "Written:",
    /// "Badge:", then the Dev lines, first "Dev: simulated missing anchors: {ids separated by
    /// commas}" when <paramref name="simulatedMissing"/> is not empty (Dev.SimulateMissingAnchors),
    /// then "Dev: simulated all disabled" when <paramref name="simulatedAllDisabled"/> is true
    /// (Dev.SimulateAllDisabled), then "Colour overrides:", "Screens off:" and
    /// "Debug log:", a blank line and one line per row as in the other overloads. A report with
    /// either Dev line is never kept as the record of a build (<see cref="ShouldWrite"/>).
    /// </summary>
    public static string Text(string t7uiVersion, BuildId build, string bepInExVersion, string writtenAt, IReadOnlyList<FeatureRow> rows, HealthSummary summary, SettingsReport settings, IReadOnlyList<string> simulatedMissing, bool simulatedAllDisabled)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(simulatedMissing);
        return Build(t7uiVersion, build, bepInExVersion, writtenAt, rows, summary, settings, simulatedMissing, simulatedAllDisabled, forcedErrors: false);
    }

    /// <summary>
    /// The report text with the settings in use, both Dev simulations and the forced-error test.
    /// It matches the overload before it and adds "Dev: forced errors"
    /// (<see cref="ForcedErrorsLine"/>) after the other Dev lines when
    /// <paramref name="forcedErrors"/> is true, that is when Dev.ThrowInHook threw in this session
    /// (decision D-078). The next start never keeps a report with a Dev line
    /// (<see cref="ShouldWrite"/>).
    /// </summary>
    public static string Text(string t7uiVersion, BuildId build, string bepInExVersion, string writtenAt, IReadOnlyList<FeatureRow> rows, HealthSummary summary, SettingsReport settings, IReadOnlyList<string> simulatedMissing, bool simulatedAllDisabled, bool forcedErrors)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(simulatedMissing);
        return Build(t7uiVersion, build, bepInExVersion, writtenAt, rows, summary, settings, simulatedMissing, simulatedAllDisabled, forcedErrors);
    }

    /// <summary>
    /// True when this session writes the report (decisions D-022, D-064, D-070 and D-078). The
    /// report is kept only while its header names the running session and it was written with no
    /// Dev simulation on and no forced error: the first header lines that start with "T7UI: ",
    /// "Game: ", "Store: " and "BepInEx: " must equal <paramref name="version"/>, <see cref="BuildId.Product"/>,
    /// <see cref="BuildId.Store"/> and <paramref name="bepInExVersion"/> (ordinal, after a
    /// trailing carriage return is trimmed), and no header line may start with "Dev: "
    /// (<see cref="DevLinePrefix"/>). So the session writes when no file exists
    /// (<paramref name="existingHead"/> null), when one of the four lines is missing or names
    /// something else (a new T7UI version, game build, store build or BepInEx build), when a
    /// "Dev: " line is present, or when this session is a dry run itself
    /// (<paramref name="simulating"/>). Only the header is read: the lines up to the first blank
    /// line.
    /// </summary>
    public static bool ShouldWrite(string? existingHead, string version, BuildId build, string bepInExVersion, bool simulating)
    {
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(build);
        ArgumentNullException.ThrowIfNull(bepInExVersion);
        if (simulating || existingHead is null)
        {
            return true;
        }

        string? shownVersion = null;
        string? shownGame = null;
        string? shownStore = null;
        string? shownBepInEx = null;
        bool simulated = false;
        int start = 0;
        while (start < existingHead.Length)
        {
            int end = existingHead.IndexOf('\n', start);
            int stop = end < 0 ? existingHead.Length : end;
            int length = stop - start;
            if (length > 0 && existingHead[stop - 1] == '\r')
            {
                length--;
            }

            // The first blank line ends the header; the rows below it are not read.
            if (length == 0)
            {
                break;
            }

            // The prefixes do not overlap, so a line matches one of them at most.
            ReadOnlySpan<char> line = existingHead.AsSpan(start, length);
            if (!KeepFirst(line, VersionLinePrefix, ref shownVersion)
                && !KeepFirst(line, GameLinePrefix, ref shownGame)
                && !KeepFirst(line, StoreLinePrefix, ref shownStore)
                && !KeepFirst(line, BepInExLinePrefix, ref shownBepInEx)
                && line.StartsWith(DevLinePrefix, StringComparison.Ordinal))
            {
                simulated = true;
            }

            if (end < 0)
            {
                break;
            }

            start = end + 1;
        }

        return simulated
            || !string.Equals(shownVersion, version, StringComparison.Ordinal)
            || !string.Equals(shownGame, build.Product, StringComparison.Ordinal)
            || !string.Equals(shownStore, build.Store, StringComparison.Ordinal)
            || !string.Equals(shownBepInEx, bepInExVersion, StringComparison.Ordinal);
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

    private static string Build(string t7uiVersion, BuildId build, string bepInExVersion, string writtenAt, IReadOnlyList<FeatureRow> rows, HealthSummary summary, SettingsReport? settings, IReadOnlyList<string> simulatedMissing, bool simulatedAllDisabled, bool forcedErrors)
    {
        ArgumentNullException.ThrowIfNull(build);
        ArgumentNullException.ThrowIfNull(rows);
        StringBuilder text = new();
        _ = text.Append("T7UI self-check\n");
        _ = text.Append(VersionLinePrefix).Append(t7uiVersion).Append('\n');
        _ = text.Append(GameLinePrefix).Append(build.Product).Append('\n');
        _ = text.Append(StoreLinePrefix).Append(build.Store).Append('\n');
        _ = text.Append(BepInExLinePrefix).Append(bepInExVersion).Append('\n');
        _ = text.Append("Written: ").Append(writtenAt).Append('\n');
        _ = text.Append("Badge: ").Append(HealthText.Badge(summary)).Append('\n');
        if (simulatedMissing.Count > 0)
        {
            // One line whatever the ids hold, so a stray line break cannot start a fake row.
            _ = text.Append(SimulatedLinePrefix).Append(LogText.OneLine(string.Join(", ", simulatedMissing))).Append('\n');
        }

        if (simulatedAllDisabled)
        {
            _ = text.Append(SimulatedAllLine).Append('\n');
        }

        if (forcedErrors)
        {
            _ = text.Append(ForcedErrorsLine).Append('\n');
        }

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

    // True when the line starts with the prefix; the first such line's value is the one kept.
    private static bool KeepFirst(ReadOnlySpan<char> line, string prefix, ref string? value)
    {
        if (!line.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        value ??= line[prefix.Length..].ToString();
        return true;
    }

    private static void AppendSettings(StringBuilder text, SettingsReport settings)
    {
        // Each part stays on one line, so a stray line break cannot start a fake row.
        _ = text.Append("Colour overrides: ").Append(LogText.OneLine(SettingsText.ListOrNone(settings.ColourOverrides))).Append('\n');
        _ = text.Append("Screens off: ").Append(settings.Screens.OffList()).Append('\n');
        _ = text.Append("Debug log: ").Append(SettingsText.OnOff(settings.DebugLog)).Append('\n');
    }
}
