// SPDX-License-Identifier: GPL-3.0-only
using T7UI.Guard;

namespace T7UI.Features.StaffCells;

/// <summary>
/// The fail-safe of the staff engine's bookkeeping tools (apply, restore, screens, pending,
/// colours, attach, detach, classify and the filter levels). A tool runs in SafeHook.RunTool;
/// when the fail-safe stops one, the staff features it serves are switched off with a reason
/// naming the tool at the next frame step, so the badge, panel and report show it and the
/// removers run outside the game's events (REQ-CORE-04, REQ-HEALTH-05). Main thread only.
/// </summary>
internal static class StaffTools
{
    private static readonly HashSet<string> Stopped = new(StringComparer.Ordinal);

    // A null feature stands for both staff features, for the tools their shared engine runs.
    private static readonly List<(string Tool, string? Feature)> Pending = new();

    /// <summary>True while a stopped tool waits for the frame step to switch its features off.</summary>
    internal static bool HasPending => Pending.Count > 0;

    /// <summary>Runs a tool that serves both staff features; true when it completed.</summary>
    internal static bool Run(string tool, Action body)
    {
        return Run(tool, body, null);
    }

    /// <summary>
    /// Runs a tool that serves one staff feature, or both when <paramref name="feature"/> is
    /// null; true when it completed. A tool the fail-safe has just stopped is noted once.
    /// </summary>
    internal static bool Run(string tool, Action body, string? feature)
    {
        if (SafeHook.RunTool(tool, body))
        {
            return true;
        }

        if (SafeHook.IsDisabled(tool) && Stopped.Add(tool))
        {
            Pending.Add((tool, feature));
        }

        return false;
    }

    /// <summary>
    /// Frame step only: switches off the features of every tool stopped since the last call,
    /// once per tool. The removers then run at once, outside any game event.
    /// </summary>
    internal static void ReportPending()
    {
        // A remover can run a tool that stops too, so the list is read from its end until empty.
        while (Pending.Count > 0)
        {
            int last = Pending.Count - 1;
            (string tool, string? feature) = Pending[last];
            Pending.RemoveAt(last);
            string reason = tool + " stopped after repeated errors";
            if (feature is null || string.Equals(feature, FeatureTable.StaffNumbers, StringComparison.Ordinal))
            {
                FeatureTable.ResolveFailed(FeatureTable.StaffNumbers, reason);
            }

            if (feature is null || string.Equals(feature, FeatureTable.StaffSearch, StringComparison.Ordinal))
            {
                FeatureTable.ResolveFailed(FeatureTable.StaffSearch, reason);
            }
        }
    }
}
