// SPDX-License-Identifier: GPL-3.0-only
using System.Diagnostics;

using T7UI.Core;

namespace T7UI;

/// <summary>
/// Reads the game build from files in the game folder. A value that cannot be read becomes
/// "unknown"; it is never guessed.
/// </summary>
internal static class GameBuildReader
{
    internal static BuildId Read(string gameRoot)
    {
        return BuildId.FromGameFiles(ReadProductVersion(gameRoot), ReadManifest(gameRoot));
    }

    private static string? ReadProductVersion(string gameRoot)
    {
        string path = Path.Combine(gameRoot, "fm_Data", "Plugins", "x86_64", "game_plugin.dll");
        try
        {
            return File.Exists(path) ? FileVersionInfo.GetVersionInfo(path).ProductVersion : null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// Null when there is no manifest (Steam and Epic installs have none); an empty string when
    /// the Game Pass manifest exists but cannot be read, so the store still reads Game Pass.
    /// </summary>
    private static string? ReadManifest(string gameRoot)
    {
        string path = Path.Combine(gameRoot, "appxmanifest.xml");
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return File.ReadAllText(path);
        }
        catch (IOException)
        {
            return string.Empty;
        }
        catch (UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }
}
