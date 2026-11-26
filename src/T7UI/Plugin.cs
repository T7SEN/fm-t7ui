// SPDX-License-Identifier: GPL-3.0-only
using System.Runtime.CompilerServices;

using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;

using T7UI.Core;
using T7UI.Dev;

namespace T7UI;

/// <summary>The entry point BepInEx creates once when the game starts.</summary>
[BepInPlugin(Guid, Name, Version)]
public sealed class Plugin : BasePlugin
{
    internal const string Guid = "t7sen.fm27.ui";
    internal const string Name = "T7UI";

    // The build fails if this differs from Version in Directory.Build.props (T7UI.csproj).
    internal const string Version = "0.0.1";

    /// <summary>The plugin's log source; set first thing in Load.</summary>
    internal static ManualLogSource L { get; private set; } = null!;

    /// <summary>The game build, read in Load. Null until then, and after a failed start.</summary>
    internal static BuildId? Build { get; private set; }

    public override void Load()
    {
        L = Log;
        try
        {
            Start();
        }
        catch (Exception ex)
        {
            // A start failure must never reach the loader or the game.
            L.LogError($"T7UI {Version} failed to start: {ex.Message}");
        }
    }

    // Everything that uses T7UI.Core stays out of Load and out of static initialisers. If
    // T7UI.Core.dll is missing, the error then appears when this method is compiled, inside the
    // try above, instead of before Load runs. NoInlining keeps it a separate method.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private void Start()
    {
        BuildId build = GameBuildReader.Read(Paths.GameRootPath);
        Build = build;

        // Dev tools (M0): switches are all off by default; the behaviour only reacts to them.
        DevSettings.Bind(Config);
        // Reload must not write the file back, or every reload would trigger the watcher again.
        Config.SaveOnConfigSet = false;
        DevBehaviour.UseWatcher(new DevConfigWatcher(Config));
        _ = AddComponent<DevBehaviour>();

        L.LogInfo($"T7UI {Version} loaded on {build.Product} ({build.Store})");
    }
}
