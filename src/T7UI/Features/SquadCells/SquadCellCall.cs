// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.Squad;

namespace T7UI.Features.SquadCells;

/// <summary>The arguments of one created squad or tactics table cell, passed to the guard without a closure.</summary>
internal readonly struct SquadCellCall
{
    internal SquadCellCall(SquadTableState state, string columnId, StreamedTable.Cell cell, SquadCellKind kind)
    {
        State = state;
        ColumnId = columnId;
        Cell = cell;
        Kind = kind;
    }

    internal SquadTableState State { get; }

    internal string ColumnId { get; }

    internal StreamedTable.Cell Cell { get; }

    internal SquadCellKind Kind { get; }
}
