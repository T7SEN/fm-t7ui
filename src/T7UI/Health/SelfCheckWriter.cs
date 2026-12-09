// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;
using System.Text;

using T7UI.Core;
using T7UI.Core.Health;
using T7UI.Core.Settings;
using T7UI.Dev;
using T7UI.Features;
using T7UI.Guard;
using T7UI.Settings;

namespace T7UI.Health;

/// <summary>
/// Writes BepInEx\T7UI\selfcheck-&lt;build&gt;.txt and keeps it current while the session runs,
/// with one summary line in LogOutput.log (REQ-HEALTH-01, decisions D-022, D-064, D-070 and
/// D-078). One report per game build: a session writes it when no report exists for the build,
/// when the report names another T7UI version, game build, store build or BepInEx build than the
/// running session, when the report carries a "Dev: " header line (a dry run,
/// Dev.SimulateAllDisabled on or a forced error while it was written), when this session is a dry
/// run (Dev.SimulateMissingAnchors), or from the first forced error (Dev.ThrowInHook) of this
/// session, which puts the test's result in the report with a Dev line for the next start to
/// replace; otherwise the file keeps showing the first session of this T7UI version on this game build,
/// store build and BepInEx build. The report also lists the settings in use (colour overrides,
/// screens off, debug log) and is written again after a settings check as well as after a health
/// change. The plugin's frame hook runs the features' frame step before this one, so the first
/// write and the summary line come after the features' first install pass.
/// </summary>
internal static class SelfCheckWriter
{
    // Health can change several times in a second while a screen opens; one write covers them.
    private const long MinGapMs = 2000;

    // Only the header is needed to decide; a report's header is a few hundred characters.
    private const int HeadLimit = 4096;

    private static string? s_path;

    // The report this session kept at start, which it takes over at its first forced error.
    // Null once taken, when the session writes the report from the start, or when the report
    // could not be read.
    private static string? s_takeOverPath;
    private static string s_fileName = string.Empty;
    private static int s_writtenVersion = -1;
    private static int s_writtenSettings = -1;
    private static bool s_writtenForced;
    private static long s_lastWriteMs;

    /// <summary>
    /// Main thread, once at start, after DevSettings.Bind and after Plugin has read the BepInEx
    /// build: decides whether this session writes the report. Never throws: a report that cannot
    /// be read is left alone for the session.
    /// </summary>
    internal static void Start(string bepInExRoot, BuildId build)
    {
        s_path = null;
        s_takeOverPath = null;
        try
        {
            s_fileName = SelfCheckReport.FileName(build);
            string path = Path.Combine(bepInExRoot, "T7UI", s_fileName);
            string? head = ReadHead(path);
            if (SelfCheckReport.ShouldWrite(head, Plugin.Version, build, Plugin.BepInExVersion, DevSettings.MissingAnchors.Any))
            {
                s_path = path;
            }
            else
            {
                s_takeOverPath = path;
            }
        }
        catch (Exception ex)
        {
            // Writing over a report that could not be read could lose the first session's record.
            s_path = null;
            s_takeOverPath = null;
            Plugin.L.LogWarning($"T7UI self-check report not read: {LogText.OneLine(ex.Message)}");
        }
    }

    /// <summary>
    /// Main thread, every frame. Costs a few comparisons while nothing changed; writes after a
    /// change, at most every two seconds.
    /// </summary>
    internal static void Tick()
    {
        bool forced = SafeHook.ForcedErrorThrown;
        string? path = s_path;
        if (path is null)
        {
            // Without this, a kept report would hide the forced-error test. This session's
            // report now carries the Dev line, so the next normal start writes it again.
            if (!forced || s_takeOverPath is null)
            {
                return;
            }

            path = s_takeOverPath;
            s_path = path;
            s_takeOverPath = null;
        }

        int version = FeatureTable.Health.Version;
        int settings = T7UISettings.Version;
        if (version == s_writtenVersion && settings == s_writtenSettings && forced == s_writtenForced)
        {
            return;
        }

        long now = Environment.TickCount64;
        if (s_writtenVersion >= 0 && now - s_lastWriteMs < MinGapMs)
        {
            return;
        }

        Write(path, version, settings, forced, now);
    }

    // The first characters of the report, or null when there is none. IOException and
    // UnauthorizedAccessException go to the caller, which then leaves the report alone.
    private static string? ReadHead(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            // Shared, so an editor or a scanner that holds the file open does not stop the read.
            using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using StreamReader reader = new(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), detectEncodingFromByteOrderMarks: true);
            char[] buffer = new char[HeadLimit];
            int read = reader.ReadBlock(buffer, 0, HeadLimit);
            return new string(buffer, 0, read);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            // Deleted between the check and the read: there is no report, so this session writes one.
            return null;
        }
    }

    private static void Write(string path, int version, int settingsVersion, bool forced, long now)
    {
        IReadOnlyList<FeatureRow> rows = FeatureTable.Health.Rows();
        HealthSummary summary = FeatureTable.Health.Summary();
        BuildId build = Plugin.Build ?? BuildId.Create(null, null);
        string writtenAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        SettingsReport settings = new(
            T7UISettings.OverrideNames(),
            T7UISettings.Screens,
            T7UISettings.DebugLogOn);
        string text = SelfCheckReport.Text(Plugin.Version, build, Plugin.BepInExVersion, writtenAt, rows, summary, settings, DevSettings.MissingAnchors.Ids, FeatureTable.Health.SimulateAllDisabled, forced);

        try
        {
            _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            // Written beside the report, then moved over it, so a reader never sees half a file.
            string temp = path + ".tmp";
            File.WriteAllText(temp, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temp, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (s_writtenVersion < 0)
            {
                // The first write failed: the folder can be read-only (for example a protected
                // Game Pass folder). Say so once and stop trying for the session.
                s_path = null;
                Plugin.L.LogWarning($"T7UI self-check report not written: {LogText.OneLine(ex.Message)}");
                return;
            }

            // An earlier write worked, so this is most likely a passing lock (an editor or a
            // scanner): try again after the usual gap.
            s_lastWriteMs = now;
            return;
        }

        bool first = s_writtenVersion < 0;
        s_writtenVersion = version;
        s_writtenSettings = settingsVersion;
        s_writtenForced = forced;
        s_lastWriteMs = now;
        if (first)
        {
            Plugin.L.LogInfo(SelfCheckReport.SummaryLine(summary, rows, s_fileName));
        }
    }
}
