// SPDX-License-Identifier: GPL-3.0-only
using SI.Core;

namespace T7UI.Features.MatchTiles;

/// <summary>One value the game hands to a T7UI match tile text, passed to the guarded body without a closure (REQ-PERF-01).</summary>
internal readonly struct MatchTileValueCall
{
    internal MatchTileValueCall(IntPtr text, TypedValue? value)
    {
        Text = text;
        Value = value;
    }

    internal IntPtr Text { get; }

    internal TypedValue? Value { get; }
}
