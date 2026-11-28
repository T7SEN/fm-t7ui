// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffTable;

/// <summary>
/// Every cell the engine has switched to a number, keyed by the cell's native pointer, so the
/// game's value callback can tell a T7UI cell from any other text with one lookup and no
/// allocation (REQ-PERF-01). Table cells belong to their table and go with it when the table
/// leaves the screen (REQ-STAFF-06); cells outside tables (profile and scout cells) are loose and
/// capped: past the limit they are all forgotten and come back at their next bind. Not thread
/// safe; the engine uses it on the main thread only.
/// </summary>
public sealed class StaffCellBook
{
    private readonly int _looseLimit;
    private readonly int _tableCellLimit;
    private readonly Dictionary<IntPtr, StaffCellTag> _cells = new();
    private readonly Dictionary<IntPtr, HashSet<IntPtr>> _tables = new();
    private readonly List<IntPtr> _scratch = new();

    public StaffCellBook(int looseLimit, int tableCellLimit)
    {
        if (looseLimit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(looseLimit), looseLimit, "The limit must be positive.");
        }

        if (tableCellLimit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tableCellLimit), tableCellLimit, "The limit must be positive.");
        }

        _looseLimit = looseLimit;
        _tableCellLimit = tableCellLimit;
    }

    /// <summary>All cells known, loose and in tables.</summary>
    public int Count => _cells.Count;

    /// <summary>Cells outside any table.</summary>
    public int LooseCount { get; private set; }

    /// <summary>The one lookup the value callback makes for every direct-bound text.</summary>
    public bool TryGet(IntPtr cell, out StaffCellTag tag)
    {
        return _cells.TryGetValue(cell, out tag);
    }

    /// <summary>
    /// Adds or updates a cell outside any table. At the limit, every loose cell is forgotten
    /// first and the result is true, so the caller can let go of what it keeps for loose cells
    /// (their colours): the value guard no longer sees those cells until their next bind.
    /// </summary>
    public bool AddLoose(IntPtr cell, StaffFeature feature, StaffCellShape shape)
    {
        if (_cells.TryGetValue(cell, out StaffCellTag existing))
        {
            if (existing.IsLoose)
            {
                _cells[cell] = new StaffCellTag(feature, shape, IntPtr.Zero);
                return false;
            }

            // The pointer belonged to a table cell that is gone; the address now holds another text.
            Forget(cell, existing);
        }

        bool purged = false;
        if (LooseCount >= _looseLimit)
        {
            _ = RemoveLooseWhere(static (_, _) => true, default);
            purged = true;
        }

        _cells[cell] = new StaffCellTag(feature, shape, IntPtr.Zero);
        LooseCount++;
        return purged;
    }

    /// <summary>Forgets a loose cell. True when it was known as loose.</summary>
    public bool RemoveLoose(IntPtr cell)
    {
        if (!_cells.TryGetValue(cell, out StaffCellTag existing) || !existing.IsLoose)
        {
            return false;
        }

        Forget(cell, existing);
        return true;
    }

    /// <summary>
    /// Adds or updates a cell of a table. False when the table already holds its limit of cells;
    /// the caller then leaves the cell showing the game's word.
    /// </summary>
    public bool AddTableCell(IntPtr table, IntPtr cell, StaffFeature feature, StaffCellShape shape)
    {
        bool known = _cells.TryGetValue(cell, out StaffCellTag existing);
        if (known && existing.Table == table)
        {
            _cells[cell] = new StaffCellTag(feature, shape, table);
            return true;
        }

        if (!_tables.TryGetValue(table, out HashSet<IntPtr>? cells))
        {
            cells = new HashSet<IntPtr>();
            _tables.Add(table, cells);
        }

        if (cells.Count >= _tableCellLimit)
        {
            return false;
        }

        if (known)
        {
            Forget(cell, existing);
        }

        _ = cells.Add(cell);
        _cells[cell] = new StaffCellTag(feature, shape, table);
        return true;
    }

    /// <summary>Forgets a cell wherever it belongs. True when it was known.</summary>
    public bool Remove(IntPtr cell)
    {
        if (!_cells.TryGetValue(cell, out StaffCellTag existing))
        {
            return false;
        }

        Forget(cell, existing);
        return true;
    }

    /// <summary>Forgets a table and its cells. Returns how many cells went.</summary>
    public int DropTable(IntPtr table)
    {
        if (!_tables.Remove(table, out HashSet<IntPtr>? cells))
        {
            return 0;
        }

        int removed = 0;
        foreach (IntPtr cell in cells)
        {
            if (_cells.TryGetValue(cell, out StaffCellTag tag) && tag.Table == table)
            {
                _ = _cells.Remove(cell);
                removed++;
            }
        }

        return removed;
    }

    /// <summary>True while the table is tracked.</summary>
    public bool HasTable(IntPtr table)
    {
        return _tables.ContainsKey(table);
    }

    /// <summary>How many cells the table holds.</summary>
    public int CellsOf(IntPtr table)
    {
        return _tables.TryGetValue(table, out HashSet<IntPtr>? cells) ? cells.Count : 0;
    }

    /// <summary>Forgets every loose cell of one feature. Returns how many went.</summary>
    public int RemoveLooseOf(StaffFeature feature)
    {
        return RemoveLooseWhere(static (tag, wanted) => tag.Feature == wanted, feature);
    }

    /// <summary>Forgets everything.</summary>
    public void Clear()
    {
        _cells.Clear();
        _tables.Clear();
        LooseCount = 0;
    }

    private void Forget(IntPtr cell, StaffCellTag tag)
    {
        _ = _cells.Remove(cell);
        if (tag.IsLoose)
        {
            LooseCount--;
        }
        else if (_tables.TryGetValue(tag.Table, out HashSet<IntPtr>? cells))
        {
            _ = cells.Remove(cell);
        }
    }

    private int RemoveLooseWhere(Func<StaffCellTag, StaffFeature, bool> match, StaffFeature feature)
    {
        _scratch.Clear();
        foreach (KeyValuePair<IntPtr, StaffCellTag> entry in _cells)
        {
            if (entry.Value.IsLoose && match(entry.Value, feature))
            {
                _scratch.Add(entry.Key);
            }
        }

        foreach (IntPtr cell in _scratch)
        {
            _ = _cells.Remove(cell);
        }

        LooseCount -= _scratch.Count;
        int removed = _scratch.Count;
        _scratch.Clear();
        return removed;
    }
}
