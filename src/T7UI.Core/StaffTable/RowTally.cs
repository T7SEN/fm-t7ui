// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

namespace T7UI.Core.StaffTable;

/// <summary>
/// Counts the row bind, rebind and unbind calls of staff tables and the attribute cells the staff
/// table proof changed, and gives one summary line at most once per interval, only when something
/// changed (REQ-STAFF-06). Plain counters, so a row bind costs no allocation.
/// </summary>
public sealed class RowTally
{
    /// <summary>The summary interval the proof uses.</summary>
    public const long DefaultIntervalMs = 10_000;

    private readonly long _intervalMs;
    private bool _started;
    private long _nextReportAt;
    private bool _changed;
    private int _reportedWaiting;

    public RowTally(long intervalMs)
    {
        if (intervalMs <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(intervalMs), intervalMs, "The interval must be positive.");
        }

        _intervalMs = intervalMs;
    }

    public long Binds { get; private set; }

    public long Rebinds { get; private set; }

    public long Unbinds { get; private set; }

    public long CellsSet { get; private set; }

    public long CellsSkipped { get; private set; }

    public void Bind()
    {
        Binds++;
        _changed = true;
    }

    public void Rebind()
    {
        Rebinds++;
        _changed = true;
    }

    public void Unbind()
    {
        Unbinds++;
        _changed = true;
    }

    public void CellSet()
    {
        CellsSet++;
        _changed = true;
    }

    public void CellSkipped()
    {
        CellsSkipped++;
        _changed = true;
    }

    /// <summary>
    /// Returns the summary line when the interval has passed since the last one and a count or the
    /// number of waiting cells changed; null otherwise. The first call only starts the clock.
    /// </summary>
    public string? TakeReport(long nowMs, int waiting)
    {
        if (!_started)
        {
            _started = true;
            _nextReportAt = nowMs + _intervalMs;
            return null;
        }

        if (nowMs < _nextReportAt)
        {
            return null;
        }

        _nextReportAt = nowMs + _intervalMs;
        if (!_changed && waiting == _reportedWaiting)
        {
            return null;
        }

        _changed = false;
        _reportedWaiting = waiting;
        return string.Format(
            CultureInfo.InvariantCulture,
            "T7UI staff-table rows: bind {0} rebind {1} unbind {2}; cells: {3} numbers, {4} waiting, {5} skipped",
            Binds,
            Rebinds,
            Unbinds,
            CellsSet,
            waiting,
            CellsSkipped);
    }
}
