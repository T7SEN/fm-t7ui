// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Guard;

namespace T7UI.Features.SquadCells;

/// <summary>
/// The fail-safe of the squad cells' bookkeeping tools (attach, detach, apply, restore, bind,
/// colours, walks), which serve both squad features. A tool runs in SafeHook.RunTool; when the
/// fail-safe stops one, both squad features are switched off with a reason naming the tool at the
/// next frame step, so the badge, panel and report show it and the removers run outside the
/// game's events (REQ-CORE-04, REQ-HEALTH-05). Main thread only.
/// </summary>
internal static class SquadTools
{
    private static readonly HashSet<string> Stopped = new(StringComparer.Ordinal);
    private static readonly List<string> Pending = new();

    /// <summary>True while a stopped tool waits for the frame step to switch the squad features off.</summary>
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

    /// <summary>
    /// Frame step only: switches both squad features off for every tool stopped since the last
    /// call, once per tool. The removers then run at once, outside any game event.
    /// </summary>
    internal static void ReportPending()
    {
        // A remover can run a tool that stops too, so the list is read from its end until empty.
        while (Pending.Count > 0)
        {
            int last = Pending.Count - 1;
            string tool = Pending[last];
            Pending.RemoveAt(last);
            string reason = tool + " stopped after repeated errors";
            FeatureTable.ResolveFailed(FeatureTable.SquadCondition, reason);
            FeatureTable.ResolveFailed(FeatureTable.Jadedness, reason);
        }
    }
}
