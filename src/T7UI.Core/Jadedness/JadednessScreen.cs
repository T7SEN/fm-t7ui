// SPDX-License-Identifier: GPL-3.0-only
using System.Globalization;

namespace T7UI.Core.Jadedness;

/// <summary>
/// What the jadedness proof has done on one squad screen: which players it has logged, so a
/// screen open logs each player once, and the counts for the summary lines.
/// </summary>
public sealed class JadednessScreen
{
    private readonly HashSet<long> _loggedIds = new();
    private readonly HashSet<string> _loggedNames = new(StringComparer.Ordinal);
    private bool _changed;

    /// <summary>The table the screen belongs to, or 0 when no squad screen is open.</summary>
    public long TableId { get; private set; }

    public bool IsOpen => TableId != 0;

    /// <summary>True when something changed since the last summary.</summary>
    public bool HasNews => _changed;

    public int Logged { get; private set; }

    public int WithMissing { get; private set; }

    public int Cancelled { get; private set; }

    public int Busy { get; private set; }

    public int NoRowKey { get; private set; }

    public int UnbindErrors { get; private set; }

    public int ListSets { get; private set; }

    /// <summary>
    /// Starts a screen for the table. Returns false when that table's screen is already open.
    /// Another open screen is replaced; the caller closes it first to log its summary.
    /// </summary>
    public bool Open(long tableId)
    {
        if (tableId == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tableId), "A table id is never 0.");
        }

        if (tableId == TableId)
        {
            return false;
        }

        Reset();
        TableId = tableId;
        return true;
    }

    /// <summary>
    /// The table was given a new list: every player is logged again, and the counts go on.
    /// </summary>
    public void ListChanged()
    {
        _loggedIds.Clear();
        _loggedNames.Clear();
        ListSets++;
        _changed = true;
    }

    /// <summary>True when the player with this identity was already logged on this screen.</summary>
    public bool IsLogged(long identity)
    {
        return identity != 0 && _loggedIds.Contains(identity);
    }

    /// <summary>
    /// Records a finished reading. Returns false when the line would repeat a player already
    /// logged on this screen: by identity, or by name when the row gave no identity.
    /// </summary>
    public bool TryRecordLine(long identity, string? name, int missingCount)
    {
        if (identity != 0)
        {
            if (!_loggedIds.Add(identity))
            {
                return false;
            }
        }
        else if (!string.IsNullOrEmpty(name) && !_loggedNames.Add(name))
        {
            return false;
        }

        Logged++;
        if (missingCount > 0)
        {
            WithMissing++;
        }

        _changed = true;
        return true;
    }

    public void RecordCancelled()
    {
        Cancelled++;
        _changed = true;
    }

    public void RecordBusy()
    {
        Busy++;
        _changed = true;
    }

    public void RecordNoRowKey()
    {
        NoRowKey++;
        _changed = true;
    }

    public void RecordUnbindError()
    {
        UnbindErrors++;
        _changed = true;
    }

    /// <summary>
    /// The summary line once something changed and no reading is still waiting; null otherwise,
    /// so the log gets one summary per burst of rows instead of one per row.
    /// </summary>
    public string? TakeSummary(int pending)
    {
        if (!_changed || pending > 0 || !IsOpen)
        {
            return null;
        }

        _changed = false;
        return "T7UI jadedness summary: " + Counts();
    }

    /// <summary>Closes the screen and returns its closing line.</summary>
    public string Close()
    {
        string line = "T7UI jadedness squad table closed: " + Counts();
        Reset();
        return line;
    }

    private string Counts()
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            "{0} players logged, {1} with a missing value, {2} cancelled, {3} skipped busy, {4} rows without a key, {5} unbind errors, {6} list sets",
            Logged, WithMissing, Cancelled, Busy, NoRowKey, UnbindErrors, ListSets);
    }

    private void Reset()
    {
        _loggedIds.Clear();
        _loggedNames.Clear();
        _changed = false;
        TableId = 0;
        Logged = 0;
        WithMissing = 0;
        Cancelled = 0;
        Busy = 0;
        NoRowKey = 0;
        UnbindErrors = 0;
        ListSets = 0;
    }
}
