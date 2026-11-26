// SPDX-License-Identifier: GPL-3.0-only
using HarmonyLib;

using T7UI.Dev.Proofs;
using T7UI.Features;
using T7UI.Guard;

namespace T7UI.Dev;

/// <summary>
/// Installs the M0 jadedness proof the first time its Dev switch is on, then runs its per-frame
/// tick. While the switch stays off, the proof patches no game method. The staff proofs were
/// replaced by the staff features in P3.
/// </summary>
internal static class ProofHost
{
    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action InstallTick = InstallSwitchedOn;
    private static readonly Action JadednessTick = JadednessProof.Tick;

    private static Harmony? s_harmony;
    private static bool s_jadednessTried;
    private static bool s_jadednessReady;

    /// <summary>Main thread only, every frame. Each step runs in its own tool guard.</summary>
    internal static void Tick()
    {
        _ = SafeHook.RunTool("proof-install", InstallTick);

        if (s_jadednessReady)
        {
            _ = SafeHook.RunTool("jadedness-tick", JadednessTick);
        }
    }

    // Install never throws; it logs its own ready or not-available line and is tried once. A
    // proof that cannot install shows as disabled with a reason, never as "not checked yet".
    private static void InstallSwitchedOn()
    {
        if (!s_jadednessTried && DevSettings.JadednessOn)
        {
            s_jadednessTried = true;
            s_jadednessReady = JadednessProof.Install(Harmony());
            ReportInstall(FeatureTable.ProofJadedness, s_jadednessReady);
        }
    }

    private static void ReportInstall(string id, bool ready)
    {
        if (!ready)
        {
            FeatureTable.ResolveFailed(id, "its game anchors were not found (see the not-available line above)");
        }
    }

    private static Harmony Harmony()
    {
        return s_harmony ??= new Harmony(Plugin.Guid);
    }
}
