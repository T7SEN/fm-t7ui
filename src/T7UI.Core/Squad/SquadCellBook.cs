// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Squad;

/// <summary>
/// Every text T7UI added to a squad or tactics table cell, keyed by the text's native pointer, so
/// the game's value callback finds a T7UI text with one lookup and no allocation (REQ-PERF-01).
/// Grouped by table so a detached table drops all its texts at once. Bounded: a table holds at
/// most tableCellLimit texts and the book at most tableLimit tables; at a limit the add is refused
/// (returns false) and the cell stays as the game shows it. Main thread only.
/// </summary>
public sealed class SquadCellBook
{
    private readonly int _tableLimit;
    private readonly int _tableCellLimit;
    private readonly Dictionary<IntPtr, SquadCellTag> _texts = new();

    // Only tables with at least one text are kept, so the count is TableCount.
    private readonly Dictionary<IntPtr, HashSet<IntPtr>> _tables = new();
    private readonly List<IntPtr> _scratch = new();

    /// <summary>Limits must be at least 1, else ArgumentOutOfRangeException.</summary>
    public SquadCellBook(int tableLimit, int tableCellLimit)
    {
        if (tableLimit < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(tableLimit), tableLimit, "The limit must be at least 1.");
        }

        if (tableCellLimit < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(tableCellLimit), tableCellLimit, "The limit must be at least 1.");
        }

        _tableLimit = tableLimit;
        _tableCellLimit = tableCellLimit;
    }

    /// <summary>The number of texts in the book.</summary>
    public int Count => _texts.Count;

    /// <summary>The number of tables with at least one text.</summary>
    public int TableCount => _tables.Count;

    /// <summary>The tag of a T7UI text; false for any other pointer, IntPtr.Zero included.</summary>
    public bool TryGet(IntPtr text, out SquadCellTag tag)
    {
        // IntPtr.Zero is never added, so it is never found.
        return _texts.TryGetValue(text, out tag);
    }

    /// <summary>
    /// Adds a text of a table. False when a pointer is IntPtr.Zero, kind is None, or a limit is
    /// reached. Adding a pointer already in the book replaces its tag (a reused native address)
    /// and moves it to the new table.
    /// </summary>
    public bool Add(IntPtr table, IntPtr text, SquadCellKind kind, SquadFeature feature)
    {
        if (table == IntPtr.Zero || text == IntPtr.Zero || kind is <= SquadCellKind.None or > SquadCellKind.MoraleIcon)
        {
            return false;
        }

        if (_texts.TryGetValue(text, out SquadCellTag existing))
        {
            if (existing.Table == table)
            {
                _texts[text] = new SquadCellTag(kind, feature, table);
                return true;
            }

            // The address now holds a text of another table; the old entry is stale even if the add below is refused.
            Forget(text, existing.Table);
        }

        if (!_tables.TryGetValue(table, out HashSet<IntPtr>? texts))
        {
            if (_tables.Count >= _tableLimit)
            {
                return false;
            }

            texts = new HashSet<IntPtr>();
            _tables.Add(table, texts);
        }
        else if (texts.Count >= _tableCellLimit)
        {
            return false;
        }

        _ = texts.Add(text);
        _texts[text] = new SquadCellTag(kind, feature, table);
        return true;
    }

    /// <summary>Removes one text. True when it was in the book.</summary>
    public bool Remove(IntPtr text)
    {
        if (!_texts.TryGetValue(text, out SquadCellTag existing))
        {
            return false;
        }

        Forget(text, existing.Table);
        return true;
    }

    /// <summary>Removes every text of a table; returns how many.</summary>
    public int DropTable(IntPtr table)
    {
        if (!_tables.Remove(table, out HashSet<IntPtr>? texts))
        {
            return 0;
        }

        foreach (IntPtr text in texts)
        {
            _ = _texts.Remove(text);
        }

        return texts.Count;
    }

    /// <summary>The number of texts of a table.</summary>
    public int CellsOf(IntPtr table)
    {
        return _tables.TryGetValue(table, out HashSet<IntPtr>? texts) ? texts.Count : 0;
    }

    /// <summary>Removes every text of a feature in every table; returns how many.</summary>
    public int RemoveFeature(SquadFeature feature)
    {
        _scratch.Clear();
        foreach (KeyValuePair<IntPtr, SquadCellTag> entry in _texts)
        {
            if (entry.Value.Feature == feature)
            {
                _scratch.Add(entry.Key);
            }
        }

        foreach (IntPtr text in _scratch)
        {
            Forget(text, _texts[text].Table);
        }

        int removed = _scratch.Count;
        _scratch.Clear();
        return removed;
    }

    /// <summary>Empties the book.</summary>
    public void Clear()
    {
        _texts.Clear();
        _tables.Clear();
        _scratch.Clear();
    }

    private void Forget(IntPtr text, IntPtr table)
    {
        _ = _texts.Remove(text);
        if (_tables.TryGetValue(table, out HashSet<IntPtr>? texts) && texts.Remove(text) && texts.Count == 0)
        {
            _ = _tables.Remove(table);
        }
    }
}
