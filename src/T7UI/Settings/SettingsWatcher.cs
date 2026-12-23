// SPDX-License-Identifier: GPL-3.0-only
using BepInEx.Configuration;

using T7UI.Core;

namespace T7UI.Settings;

/// <summary>
/// Reads t7sen.fm27.ui.cfg again after it is saved, so every section applies live (REQ-SET-02,
/// decision D-025, which replaced D-015). The file watcher only records the time on a thread-pool thread;
/// the reload itself runs on the main thread from the plugin behaviour, half a second after the
/// last write, because editors save a file in several writes.
/// </summary>
internal sealed class SettingsWatcher : IDisposable
{
    private const long QuietMs = 500;

    private readonly ConfigFile _config;
    private readonly FileSystemWatcher _watcher;
    private readonly QuietPeriod _quiet = new(QuietMs);

    internal SettingsWatcher(ConfigFile config)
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

    /// <summary>
    /// Main thread only. Returns true when the file was read again; the caller then checks the
    /// values and applies them. A value BepInEx cannot parse keeps its last value (BepInEx logs it).
    /// </summary>
    internal bool Tick()
    {
        long now = Environment.TickCount64;
        if (!_quiet.TakeIfDue(now))
        {
            return false;
        }

        try
        {
            _config.Reload();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // An editor or a scanner can still hold the file or be replacing it; try again after the next quiet time
            // instead of letting the fail-safe switch reloading off for the session.
            _quiet.Mark(now);
            return false;
        }

        return true;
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
