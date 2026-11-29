// SPDX-License-Identifier: GPL-3.0-only
using System.Reflection;
using System.Runtime.CompilerServices;

using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;

using T7UI.Badge;
using T7UI.Core;
using T7UI.Core.Health;
using T7UI.Dev;
using T7UI.Features;
using T7UI.Features.MatchTiles;
using T7UI.Features.MergedTechnicals;
using T7UI.Features.SquadCells;
using T7UI.Features.SquadHeaders;
using T7UI.Features.StaffCells;
using T7UI.Features.StaffSearch;
using T7UI.Health;
using T7UI.Settings;

namespace T7UI;

/// <summary>The entry point BepInEx creates once when the game starts.</summary>
[BepInPlugin(Guid, Name, Version)]
public sealed class Plugin : BasePlugin
{
    internal const string Guid = "t7sen.fm27.ui";
    internal const string Name = "T7UI";

    // The build fails if this differs from Version in Directory.Build.props (T7UI.csproj).
    internal const string Version = "1.0.0-beta.1";

    /// <summary>The plugin's log source; set first thing in Load.</summary>
    internal static ManualLogSource L { get; private set; } = null!;

    /// <summary>The game build, read in Load. Null until then, and after a failed start.</summary>
    internal static BuildId? Build { get; private set; }

    /// <summary>The BepInEx build, for example "6.0.0-be.793+dbc82f0"; "unknown" until read.</summary>
    internal static string BepInExVersion { get; private set; } = "unknown";

    public override void Load()
    {
        L = Log;
        try
        {
            Start();
        }
        catch (Exception ex)
        {
            // A start failure must never reach the loader or the game. One line, built here
            // without T7UI.Core, which may be the part that is missing.
            string message = ex.Message.Replace('\r', ' ').Replace('\n', ' ');
            L.LogError($"T7UI {Version} failed to start: {message}");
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
        BepInExVersion = HealthText.ShortVersion(
            typeof(Paths).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);

        // Binding writes any missing key with its comment, so the file is complete after the
        // first start. Dev switches are all off by default.
        T7UISettings.Bind(Config);
        DevSettings.Bind(Config);

        // Reload must not write the file back, or every reload would trigger the watcher again.
        Config.SaveOnConfigSet = false;
        T7UISettings.Validate();

        FeatureTable.RegisterAll();
        SelfCheckWriter.Start(Paths.BepInExRootPath, build);
        StartWatcher();

        // The badge's frame step, and the removal the fail-safe runs when the badge or a user
        // feature fails.
        PluginBehaviour.UseBadge(BadgeHost.Tick);
        FeatureTable.SetRemover(FeatureTable.Badge, BadgeHost.RemoveAll);
        FeatureTable.SetRemover(FeatureTable.StaffNumbers, static () => StaffCellEngine.Remove(FeatureTable.StaffNumbers));
        FeatureTable.SetRemover(FeatureTable.StaffSearch, static () =>
        {
            StaffCellEngine.Remove(FeatureTable.StaffSearch);
            StaffSearchFilters.Remove();
        });
        FeatureTable.SetRemover(FeatureTable.SquadCondition, static () =>
        {
            SquadCellEngine.Remove(FeatureTable.SquadCondition);
            FullHeaders.Remove();
        });
        FeatureTable.SetRemover(FeatureTable.Jadedness, static () => SquadCellEngine.Remove(FeatureTable.Jadedness));
        FeatureTable.SetRemover(FeatureTable.MergedTechnicals, MergedEngine.Remove);
        FeatureTable.SetRemover(FeatureTable.MatchTiles, MatchTileEngine.Remove);
        _ = AddComponent<PluginBehaviour>();

        L.LogInfo($"T7UI {Version} loaded on {build.Product} ({build.Store})");
    }

    // Without a file watcher, settings apply at the next start instead of live; the badge, the
    // report and every feature still start.
    private void StartWatcher()
    {
        try
        {
            PluginBehaviour.UseWatcher(new SettingsWatcher(Config));
        }
        catch (Exception ex)
        {
            L.LogWarning($"T7UI settings will not reload live: {LogText.OneLine(ex.Message)}");
        }
    }
}
