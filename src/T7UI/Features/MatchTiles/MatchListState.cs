// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.MatchTiles;

namespace T7UI.Features.MatchTiles;

/// <summary>
/// One squad bar list T7UI follows while it is on screen: the game's object list, its kind and
/// its list binding, read once. Let go when the list leaves the screen (REQ-CORE-08).
/// </summary>
internal sealed class MatchListState
{
    internal MatchListState(StreamedObjectList list, MatchListKind kind, string? path)
    {
        List = list;
        Pointer = list.Pointer;
        Kind = kind;
        Path = path;
    }

    internal StreamedObjectList List { get; }

    internal IntPtr Pointer { get; }

    internal MatchListKind Kind { get; }

    internal string? Path { get; }
}
