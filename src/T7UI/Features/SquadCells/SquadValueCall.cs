// SPDX-License-Identifier: GPL-3.0-only
using SI.Core;

namespace T7UI.Features.SquadCells;

/// <summary>The arguments of one value callback for a T7UI squad text, passed to the guard without a closure.</summary>
internal readonly struct SquadValueCall
{
    internal SquadValueCall(IntPtr text, TypedValue? value)
    {
        Text = text;
        Value = value;
    }

    /// <summary>The native pointer of the text the game sent the value to.</summary>
    internal IntPtr Text { get; }

    /// <summary>The value; pooled by the game, so read only inside the callback.</summary>
    internal TypedValue? Value { get; }
}
