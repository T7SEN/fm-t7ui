// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;
using SI.Core;

using T7UI.Core.StaffTable;

namespace T7UI.Features.StaffCells;

/// <summary>The arguments of one value callback for a T7UI cell, passed to the guard without a closure.</summary>
internal readonly struct ValueCall
{
    internal ValueCall(IBindableComponent target, TypedValue? value, StaffCellTag tag)
    {
        Target = target;
        Value = value;
        Tag = tag;
    }

    internal IBindableComponent Target { get; }

    internal TypedValue? Value { get; }

    internal StaffCellTag Tag { get; }
}
