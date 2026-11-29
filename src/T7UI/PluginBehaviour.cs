// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Core.Settings;
using T7UI.Dev;
using T7UI.Features;
using T7UI.Guard;
using T7UI.Health;
using T7UI.Settings;

using UnityEngine;

namespace T7UI;

/// <summary>
/// T7UI's one frame hook, injected into the game once at start. Each frame, on the main thread
/// and each in its own fail-safe, in this order: the settings reload (REQ-SET-02), the user
/// features, the self-check report (REQ-HEALTH-01), the badge (REQ-HEALTH-02, REQ-HEALTH-03) and
/// the dev tools.
/// </summary>
internal sealed class PluginBehaviour : MonoBehaviour
{
    // Method groups make a new delegate on every use in C# 10, so the per-frame ones are made once.
    private static readonly Action ReloadTick = ReloadIfSaved;
    private static readonly Action SelfCheckTick = SelfCheckWriter.Tick;

    private static SettingsWatcher? s_watcher;
    private static Action? s_badgeTick;

    // Il2CppInterop creates the managed side of an injected component through this constructor.
    public PluginBehaviour(IntPtr ptr)
        : base(ptr)
    {
    }

    internal static void UseWatcher(SettingsWatcher watcher)
    {
        s_watcher = watcher;
    }

    /// <summary>The badge's frame step; it runs as a tool, so Dev.ThrowInHook leaves it on screen (D-017).</summary>
    internal static void UseBadge(Action tick)
    {
        s_badgeTick = tick;
    }

    // Called by Unity every frame on the main thread, so it must stay an instance method.
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Unity calls Update on the component instance.")]
    public void Update()
    {
        // First, so a switch change reaches the features in the same frame.
        _ = SafeHook.RunTool("settings-reload", ReloadTick);

        // The user features: patches on first switch-on, then their frame step (P3). Before the
        // report and the badge, so the first report and its summary line come after the first
        // install pass, a dry run and any failed resolve included.
        FeatureHost.Tick();

        _ = SafeHook.RunTool("self-check", SelfCheckTick);

        Action? badgeTick = s_badgeTick;
        if (badgeTick is not null)
        {
            _ = SafeHook.RunTool(FeatureTable.Badge, badgeTick);
        }

        DevTools.Tick();
    }

    private static void ReloadIfSaved()
    {
        if (s_watcher is null || !s_watcher.Tick())
        {
            return;
        }

        T7UISettings.Validate();
        FeatureTable.ApplySettings();
        Plugin.L.LogInfo(SettingsText.Reloaded);

        // General.DebugLog: what is in use now, once per reload.
        if (T7UISettings.DebugLogOn)
        {
            Plugin.L.LogInfo(T7UISettings.SnapshotLine());
        }
    }
}
