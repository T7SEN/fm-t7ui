// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Guard;

using UnityEngine.InputSystem;

namespace T7UI.Dev;

/// <summary>
/// The dev tools' share of each frame: the frame timer and the dump key. It does nothing visible
/// while every Dev switch is off. The settings reload moved to the plugin behaviour in P2,
/// because it now serves every section; the M0 proofs were removed in P3 and P4.
/// </summary>
internal static class DevTools
{
    // Method groups make a new delegate on every use in C# 10, so the per-frame ones are made once.
    private static readonly Action FrameTimerTick = FrameTimer.Tick;
    private static readonly Action DumpKeyTick = CheckDumpKey;
    private static readonly Action DumpAll = UiTreeDumper.DumpAll;

    private static string? s_parsedKeyName;
    private static Key s_dumpKey = Key.None;

    /// <summary>Main thread, every frame.</summary>
    internal static void Tick()
    {
        _ = SafeHook.RunTool("frame-timer", FrameTimerTick);
        _ = SafeHook.RunTool("dump-key", DumpKeyTick);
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
