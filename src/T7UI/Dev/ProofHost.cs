// SPDX-License-Identifier: GPL-3.0-only
using HarmonyLib;

using T7UI.Dev.Proofs;
using T7UI.Features;
using T7UI.Guard;

namespace T7UI.Dev;

/// <summary>
/// Installs each M0 proof the first time its Dev switch is on, then runs its per-frame tick.
/// While every proof switch stays off, no game method is patched at all, so the game runs as
/// it does without T7UI and the frame-time baseline is honest.
/// </summary>
internal static class ProofHost
{
    // Made once: a method group makes a new delegate on every use in C# 10.
    private static readonly Action InstallTick = InstallSwitchedOn;
    private static readonly Action ProfileTick = StaffProfileProof.Tick;
    private static readonly Action TableTick = StaffTableProof.Tick;
    private static readonly Action JadednessTick = JadednessProof.Tick;

    private static Harmony? s_harmony;
    private static bool s_profileTried;
    private static bool s_profileReady;
    private static bool s_tableTried;
    private static bool s_tableReady;
    private static bool s_jadednessTried;
    private static bool s_jadednessReady;

    /// <summary>Main thread only, every frame. Each step runs in its own tool guard.</summary>
    internal static void Tick()
    {
        _ = SafeHook.RunTool("proof-install", InstallTick);

        if (s_profileReady)
        {
            _ = SafeHook.RunTool("staff-profile-tick", ProfileTick);
        }

        if (s_tableReady)
        {
            _ = SafeHook.RunTool("staff-table-tick", TableTick);
        }

        if (s_jadednessReady)
        {
            _ = SafeHook.RunTool("jadedness-tick", JadednessTick);
        }
    }

    // Install never throws; it logs its own ready or not-available line and is tried once. A
    // proof that cannot install shows as disabled with a reason, never as "not checked yet".
    private static void InstallSwitchedOn()
    {
        if (!s_profileTried && DevSettings.StaffProfileOn)
        {
            s_profileTried = true;
            s_profileReady = StaffProfileProof.Install(Harmony());
            ReportInstall(FeatureTable.ProofStaffProfile, s_profileReady);
        }

        if (!s_tableTried && DevSettings.StaffTableOn)
        {
            s_tableTried = true;
            s_tableReady = StaffTableProof.Install(Harmony());
            ReportInstall(FeatureTable.ProofStaffTable, s_tableReady);
        }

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
