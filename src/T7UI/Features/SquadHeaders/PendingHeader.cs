// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

namespace T7UI.Features.SquadHeaders;

/// <summary>A bound header whose text or cell template was not there yet; tried again at the next frame steps.</summary>
internal sealed class PendingHeader
{
    internal PendingHeader(StreamedTable table, StreamedTable.Header header, IntPtr headerPointer, int tries, long sequence)
    {
        Table = table;
        Header = header;
        HeaderPointer = headerPointer;
        Tries = tries;
        Sequence = sequence;
    }

    internal StreamedTable Table { get; }

    internal StreamedTable.Header Header { get; }

    internal IntPtr HeaderPointer { get; }

    internal int Tries { get; }

    internal long Sequence { get; }
}
