// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Guard;

namespace T7UI.Features.MergedTechnicals;

/// <summary>
/// The fail-safe of the merged-technicals bookkeeping tools (queue, pairs, walks, restores). A
/// tool runs in SafeHook.RunTool; when the fail-safe stops one, the feature is switched off with
/// a reason naming the tool at the next frame step, so the badge, panel and report show it and
/// the remover runs outside the game's events (REQ-CORE-04, REQ-HEALTH-05). Main thread only.
/// </summary>
internal static class MergedTools
{
    private static readonly HashSet<string> Stopped = new(StringComparer.Ordinal);
    private static readonly List<string> Pending = new();

    /// <summary>True while a stopped tool waits for the frame step.</summary>
    internal static bool HasPending => Pending.Count > 0;

    /// <summary>Runs the tool; true when it completed. A tool the fail-safe has just stopped is noted once.</summary>
    internal static bool Run(string tool, Action body)
    {
        if (SafeHook.RunTool(tool, body))
        {
            return true;
        }

        if (SafeHook.IsDisabled(tool) && Stopped.Add(tool))
        {
            Pending.Add(tool);
        }

        return false;
    }

    /// <summary>Frame step only: switches the feature off once for every tool stopped since the last call.</summary>
    internal static void ReportPending()
    {
        while (Pending.Count > 0)
        {
            int last = Pending.Count - 1;
            string tool = Pending[last];
            Pending.RemoveAt(last);
            FeatureTable.ResolveFailed(FeatureTable.MergedTechnicals, tool + " stopped after repeated errors");
        }
    }
}
