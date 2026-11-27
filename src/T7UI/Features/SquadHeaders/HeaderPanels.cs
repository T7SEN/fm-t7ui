// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Features.SquadCells;

namespace T7UI.Features.SquadHeaders;

/// <summary>
/// Shows the full names on the target headers of the squad and tactics tables on screen, found by
/// the panel walk the squad cells share (SquadPanels). It runs once after the install and once
/// per live switch-on, never per frame (REQ-SET-02, REQ-PERF-01).
/// </summary>
internal static class HeaderPanels
{
    /// <summary>Elements and tables the last walk could not check; one that fails never stops the others.</summary>
    internal static int Failed { get; private set; }

    /// <summary>Main thread. Gives the number of tables walked and of headers that show the full name.</summary>
    internal static void Walk(out int tables, out int headers)
    {
        tables = 0;
        headers = 0;
        IReadOnlyList<StreamedTable> found = SquadPanels.FindTables();
        Failed = SquadPanels.Failed;
        int count = found.Count;
        for (int i = 0; i < count; i++)
        {
            try
            {
                int shown = HeaderBook.WalkTable(found[i]);
                if (shown > 0)
                {
                    tables++;
                    headers += shown;
                }
            }
            catch (Exception)
            {
                Failed++;
            }
        }
    }
}
