// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using Il2CppList = Il2CppSystem.Collections.IList;

namespace T7UI.Features.MergedTechnicals;

/// <summary>The arguments of one SetList call the game made, passed to the guard without a closure.</summary>
internal readonly struct ListCall
{
    internal ListCall(StreamedObjectList list, Il2CppList? items)
    {
        List = list;
        Items = items;
    }

    internal StreamedObjectList List { get; }

    internal Il2CppList? Items { get; }
}
