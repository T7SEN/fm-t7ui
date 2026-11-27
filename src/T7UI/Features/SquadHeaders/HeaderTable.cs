// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.Squad;

namespace T7UI.Features.SquadHeaders;

/// <summary>
/// A live squad or tactics table and the target headers tracked in it, keyed by native pointer.
/// The table's wrapper is kept so a full book can tell a table whose screen closed without a
/// detach event; it goes with the entry.
/// </summary>
internal sealed class HeaderTable
{
    internal HeaderTable(StreamedTable table, IntPtr pointer, SquadTableKind kind)
    {
        Table = table;
        Pointer = pointer;
        Kind = kind;
    }

    internal StreamedTable Table { get; }

    internal IntPtr Pointer { get; }

    internal SquadTableKind Kind { get; }

    internal List<HeaderEntry> Headers { get; } = new();

    /// <summary>The tracked header of this column, or null.</summary>
    internal HeaderEntry? Find(string columnId)
    {
        foreach (HeaderEntry entry in Headers)
        {
            if (string.Equals(entry.ColumnId, columnId, StringComparison.Ordinal))
            {
                return entry;
            }
        }

        return null;
    }
}
