// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

namespace T7UI.Features.SquadHeaders;

/// <summary>
/// One live header of a target column: the game's own text, kept so a switch-off puts it back,
/// and the full name shown in its place.
/// </summary>
internal sealed class HeaderEntry
{
    internal HeaderEntry(StreamedTable.Header header, IntPtr pointer, HeaderTable table, string columnId, string template, int nameId, string name, long sequence)
    {
        Header = header;
        Pointer = pointer;
        Table = table;
        ColumnId = columnId;
        Template = template;
        NameId = nameId;
        Name = name;
        Sequence = sequence;
    }

    internal StreamedTable.Header Header { get; }

    internal IntPtr Pointer { get; }

    internal HeaderTable Table { get; }

    internal string ColumnId { get; }

    /// <summary>The name of the column's cell template.</summary>
    internal string Template { get; }

    /// <summary>The game's translation id of the full name.</summary>
    internal int NameId { get; }

    /// <summary>The game's translated full name.</summary>
    internal string Name { get; set; }

    /// <summary>The game's own header text, the last one the game set.</summary>
    internal string? GameText { get; set; }

    /// <summary>True while the header shows the full name.</summary>
    internal bool Shown { get; set; }

    /// <summary>When the header was last bound or found; a later header of the same column replaces an earlier one.</summary>
    internal long Sequence { get; set; }
}
