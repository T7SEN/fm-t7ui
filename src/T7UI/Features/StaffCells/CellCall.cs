// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.StaffTable;

namespace T7UI.Features.StaffCells;

/// <summary>The arguments of one created table cell, passed to the guard without a closure.</summary>
internal readonly struct CellCall
{
    internal CellCall(StreamedTable table, string columnId, StreamedTable.Cell cell, StaffCellShape shape, StaffTableState? state)
    {
        Table = table;
        ColumnId = columnId;
        Cell = cell;
        Shape = shape;
        State = state;
    }

    internal StreamedTable Table { get; }

    internal string ColumnId { get; }

    internal StreamedTable.Cell Cell { get; }

    internal StaffCellShape Shape { get; }

    /// <summary>The table's state once classified; null before.</summary>
    internal StaffTableState? State { get; }

    internal CellCall WithState(StaffTableState state)
    {
        return new CellCall(Table, ColumnId, Cell, Shape, state);
    }
}
