// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.StaffTable;

using UnityEngine.UIElements;

namespace T7UI.Features.StaffCells;

/// <summary>
/// The colour state of one staff number text. It holds the text's wrapper, which keeps the native
/// text alive, so its pointer cannot be given to another text while the link exists, and the
/// text's cached style. T7UI sets only the text colour, never a background (D-062).
/// </summary>
internal sealed class StaffColourLink
{
    /// <summary>No inline colour is set.</summary>
    internal const int NoBand = -1;

    internal StaffColourLink(SIText text, IStyle textStyle, StaffCellTag tag)
    {
        Text = text;
        TextStyle = textStyle;
        Feature = tag.Feature;
        Table = tag.Table;
    }

    internal SIText Text { get; }

    internal IStyle TextStyle { get; }

    internal StaffFeature Feature { get; }

    /// <summary>The owning table's pointer, or zero for a profile cell.</summary>
    internal IntPtr Table { get; }

    /// <summary>The band whose colour is set, or <see cref="NoBand"/>.</summary>
    internal int Band { get; set; } = NoBand;

    /// <summary>The colour generation the band colour was set with.</summary>
    internal int Generation { get; set; }

    /// <summary>The shown number the colour was set for, so a settings change can recolour it.</summary>
    internal int Value { get; set; }
}
