// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using UnityEngine.UIElements;

namespace T7UI.Features.MatchTiles;

/// <summary>One row an object list made ready or bound, passed to the guarded body without a closure (REQ-PERF-01).</summary>
internal readonly struct MatchTileRowCall
{
    internal MatchTileRowCall(StreamedObjectList list, VisualElement row)
    {
        List = list;
        Row = row;
    }

    internal StreamedObjectList List { get; }

    internal VisualElement Row { get; }
}
