// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

using T7UI.Core;
using T7UI.Features.MatchTiles;
using T7UI.Features.MergedTechnicals;
using T7UI.Features.SquadCells;
using T7UI.Features.StaffCells;

using UnityEngine;

namespace T7UI.Dev;

/// <summary>
/// Logs the average and worst frame time every 600 frames while Dev.FrameTimer is on, for the
/// frame-time check (REQ-PERF-01), with how often the SIText value callback ran in that window,
/// which the staff and squad cell engines and the match tiles each patch for every direct-bound
/// text in the game, and how often the game gave an object list its items. Runs from the dev
/// tools' frame step on the main thread.
/// </summary>
internal static class FrameTimer
{
    private const int WindowFrames = 600;

    private static readonly FrameWindow Window = new(WindowFrames);
    private static bool s_wasOn;

    internal static void Tick()
    {
        bool on = DevSettings.FrameTimer.Value;
        if (!on)
        {
            if (s_wasOn)
            {
                Window.Reset();
                s_wasOn = false;
            }

            return;
        }

        if (!s_wasOn)
        {
            // The first frame after switching on can include the time spent while it was off.
            s_wasOn = true;
            _ = StaffCellPatches.TakeValueCalls();
            _ = SquadCellEngine.TakeValueCalls();
            _ = MatchTileEngine.TakeValueCalls();
            _ = MergedEngine.TakeListBinds();
            return;
        }

        string? line = Window.Add(Time.unscaledDeltaTime * 1000.0);
        if (line is not null)
        {
            Plugin.L.LogInfo(line + ", value callbacks " + StaffCellPatches.TakeValueCalls().ToString(CultureInfo.InvariantCulture)
                + ", squad value callbacks " + SquadCellEngine.TakeValueCalls().ToString(CultureInfo.InvariantCulture)
                + ", match tile value callbacks " + MatchTileEngine.TakeValueCalls().ToString(CultureInfo.InvariantCulture)
                + ", object list binds " + MergedEngine.TakeListBinds().ToString(CultureInfo.InvariantCulture));
        }
    }
}
