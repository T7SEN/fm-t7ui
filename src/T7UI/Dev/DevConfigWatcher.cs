// SPDX-License-Identifier: GPL-3.0-only
using BepInEx.Configuration;

using T7UI.Core;

namespace T7UI.Dev;

/// <summary>
/// Reloads t7sen.fm27.ui.cfg after it is saved, so the Dev switches change without restarting
/// the game. The file watcher only records the time; the reload itself runs on the main thread
/// from the dev behaviour's Update. P2 replaces this with live reload for every section.
/// </summary>
internal sealed class DevConfigWatcher : IDisposable
{
    private const long QuietMs = 500;

    private readonly ConfigFile _config;
    private readonly FileSystemWatcher _watcher;
    private readonly QuietPeriod _quiet = new(QuietMs);

    internal DevConfigWatcher(ConfigFile config)
    {
        _config = config;
        string path = config.ConfigFilePath;
        _watcher = new FileSystemWatcher(Path.GetDirectoryName(path)!, Path.GetFileName(path))
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
        };
        _watcher.Changed += OnChanged;
        _watcher.Created += OnChanged;
        _watcher.Renamed += OnChanged;
        _watcher.EnableRaisingEvents = true;
    }

    /// <summary>Main thread only. Reloads once the file has been quiet for half a second.</summary>
    internal void Tick()
    {
        long now = Environment.TickCount64;
        if (!_quiet.TakeIfDue(now))
        {
            return;
        }

        try
        {
            _config.Reload();
        }
        catch (IOException)
        {
            // An editor or a scanner can still hold the file; try again after the next quiet time
            // instead of letting the fail-safe switch reloading off for the session.
            _quiet.Mark(now);
            return;
        }

        Plugin.L.LogInfo("T7UI dev settings reloaded");
    }

    public void Dispose()
    {
        _watcher.Dispose();
    }

    // Runs on a thread-pool thread: it must not touch Unity or the config here.
    private void OnChanged(object sender, FileSystemEventArgs e)
    {
        _quiet.Mark(Environment.TickCount64);
    }
}
