// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;
using System.Text;

using T7UI.Core;
using T7UI.Core.Health;
using T7UI.Core.Settings;
using T7UI.Features;
using T7UI.Settings;

namespace T7UI.Health;

/// <summary>
/// Writes BepInEx\T7UI\selfcheck-&lt;build&gt;.txt on the first start on a new game build and
/// keeps it current while that session runs, with one summary line in LogOutput.log
/// (REQ-HEALTH-01, decision D-022). A build that already has a report is not written again, so
/// the file shows the first session on that build. The report also lists the settings in use
/// (preset, colour overrides, screens off, debug log) and is written again after a settings
/// check as well as after a health change.
/// </summary>
internal static class SelfCheckWriter
{
    // Health can change several times in a second while a screen opens; one write covers them.
    private const long MinGapMs = 2000;

    private static string? s_path;
    private static string s_fileName = string.Empty;
    private static int s_writtenVersion = -1;
    private static int s_writtenSettings = -1;
    private static long s_lastWriteMs;

    /// <summary>Main thread, once at start: decides whether this session writes the report.</summary>
    internal static void Start(string bepInExRoot, BuildId build)
    {
        s_fileName = SelfCheckReport.FileName(build);
        string path = Path.Combine(bepInExRoot, "T7UI", s_fileName);
        s_path = File.Exists(path) ? null : path;
    }

    /// <summary>
    /// Main thread, every frame. Costs three integer comparisons while nothing changed; writes
    /// after a change, at most every two seconds.
    /// </summary>
    internal static void Tick()
    {
        string? path = s_path;
        if (path is null)
        {
            return;
        }

        int version = FeatureTable.Health.Version;
        int settings = T7UISettings.Version;
        if (version == s_writtenVersion && settings == s_writtenSettings)
        {
            return;
        }

        long now = Environment.TickCount64;
        if (s_writtenVersion >= 0 && now - s_lastWriteMs < MinGapMs)
        {
            return;
        }

        Write(path, version, settings, now);
    }

    private static void Write(string path, int version, int settingsVersion, long now)
    {
        IReadOnlyList<FeatureRow> rows = FeatureTable.Health.Rows();
        HealthSummary summary = FeatureTable.Health.Summary();
        BuildId build = Plugin.Build ?? BuildId.Create(null, null);
        string writtenAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        SettingsReport settings = new(
            T7UISettings.ActivePreset,
            T7UISettings.OverrideNames(),
            T7UISettings.Screens,
            T7UISettings.DebugLogOn);
        string text = SelfCheckReport.Text(Plugin.Version, build, Plugin.BepInExVersion, writtenAt, rows, summary, settings);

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
        s_lastWriteMs = now;
        if (first)
        {
            Plugin.L.LogInfo(SelfCheckReport.SummaryLine(summary, rows, s_fileName));
        }
    }
}
