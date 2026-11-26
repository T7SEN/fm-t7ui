// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Guard;

using UnityEngine;
using UnityEngine.InputSystem;

namespace T7UI.Dev;

/// <summary>
/// The dev tools' frame hook: reloads the Dev switches after the cfg is saved, runs the frame
/// timer, watches the dump key and runs the M0 proofs. It does nothing visible while every Dev
/// switch is off.
/// </summary>
internal sealed class DevBehaviour : MonoBehaviour
{
    // Method groups make a new delegate on every use in C# 10, so the per-frame ones are made once.
    private static readonly Action ReloadTick = static () => s_watcher?.Tick();
    private static readonly Action FrameTimerTick = FrameTimer.Tick;
    private static readonly Action DumpKeyTick = CheckDumpKey;
    private static readonly Action DumpAll = UiTreeDumper.DumpAll;

    private static DevConfigWatcher? s_watcher;
    private static string? s_parsedKeyName;
    private static Key s_dumpKey = Key.None;

    // Il2CppInterop creates the managed side of an injected component through this constructor.
    public DevBehaviour(IntPtr ptr)
        : base(ptr)
    {
    }

    internal static void UseWatcher(DevConfigWatcher watcher)
    {
        s_watcher = watcher;
    }

    // Called by Unity every frame on the main thread, so it must stay an instance method.
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Unity calls Update on the component instance.")]
    public void Update()
    {
        _ = SafeHook.RunTool("dev-reload", ReloadTick);
        _ = SafeHook.RunTool("frame-timer", FrameTimerTick);
        _ = SafeHook.RunTool("dump-key", DumpKeyTick);
        ProofHost.Tick();
    }

    private static void CheckDumpKey()
    {
        string name = DevSettings.DumpKey.Value?.Trim() ?? string.Empty;
        if (!string.Equals(name, s_parsedKeyName, StringComparison.Ordinal))
        {
            s_parsedKeyName = name;
            s_dumpKey = ParseKey(name);
        }

        if (s_dumpKey == Key.None)
        {
            return;
        }

        Keyboard? keyboard = Keyboard.current;
        if (keyboard is not null && keyboard[s_dumpKey].wasPressedThisFrame)
        {
            _ = SafeHook.RunTool("dump", DumpAll);
        }
    }

    private static Key ParseKey(string name)
    {
        if (name.Length == 0)
        {
            return Key.None;
        }

        if (Enum.TryParse(name, ignoreCase: true, out Key key) && key != Key.None && Enum.IsDefined(key))
        {
            Plugin.L.LogInfo($"T7UI dump key set to {key}");
            return key;
        }

        Plugin.L.LogWarning($"T7UI dump key not recognised: {name}");
        return Key.None;
    }
}
