// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

namespace T7UI.Features.SquadHeaders;

/// <summary>The arguments of one header bind, passed to the guard without a closure.</summary>
internal readonly struct HeaderCall
{
    internal HeaderCall(StreamedTable table, StreamedTable.Header header)
    {
        Table = table;
        Header = header;
    }

    internal StreamedTable Table { get; }

    internal StreamedTable.Header Header { get; }
}
