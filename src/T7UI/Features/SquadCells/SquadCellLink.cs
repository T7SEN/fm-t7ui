// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.Squad;

using UnityEngine.UIElements;

namespace T7UI.Features.SquadCells;

/// <summary>
/// One text T7UI added to a squad or tactics cell, with the game element it stands next to. The
/// wrappers are kept while the text is in the cell book: they hold the native objects, so the
/// book's pointer key cannot be reused by another text while the link exists, and the value
/// callback writes through them without making new wrappers (REQ-PERF-01). What the text last
/// showed is kept so a repeated value writes no style twice.
/// </summary>
internal sealed class SquadCellLink
{
    /// <summary>TextState before T7UI knows what the text shows (a text found again on a returning table).</summary>
    internal const int Unknown = -1;

    /// <summary>TextState: the text is hidden and the game's element shows.</summary>
    internal const int Hidden = 0;

    /// <summary>TextState: the text shows.</summary>
    internal const int Shown = 1;

    /// <summary>Band when no inline colour is set.</summary>
    internal const int NoBand = -1;

    internal SquadCellLink(SIText text, VisualElement icon, SIImage? iconImage, SIStyleSetter? iconSetter, SquadCellKind kind, IntPtr table, int textState)
    {
        Text = text;
        Pointer = text.Pointer;
        Icon = icon;
        IconImage = iconImage;
        IconSetter = iconSetter;
        TextStyle = text.style;
        IconStyle = icon.style;
        Kind = kind;
        Feature = SquadColumns.FeatureOf(kind);
        Table = table;
        TextState = textState;
        Band = textState == Unknown ? int.MinValue : NoBand;

        // A text found again may have shown a number, so T7UI may have hidden the icon.
        IconHidden = textState == Unknown;
    }

    internal SIText Text { get; }

    internal IntPtr Pointer { get; }

    /// <summary>The game's element the text stands next to: its icon, or for the morale word its style setter.</summary>
    internal VisualElement Icon { get; }

    internal SIImage? IconImage { get; }

    internal SIStyleSetter? IconSetter { get; }

    internal IStyle TextStyle { get; }

    internal IStyle IconStyle { get; }

    internal SquadCellKind Kind { get; }

    internal SquadFeature Feature { get; }

    internal IntPtr Table { get; }

    /// <summary>Unknown, Hidden or Shown.</summary>
    internal int TextState { get; set; }

    /// <summary>
    /// True while the icon's inline display may be T7UI's: set when a number hides the icon, so
    /// the icon's display is cleared only then and a display the game set itself stays.
    /// </summary>
    internal bool IconHidden { get; set; }

    /// <summary>The colour band last written, NoBand for none.</summary>
    internal int Band { get; set; }

    /// <summary>The colour generation the band was written in.</summary>
    internal int ColourGeneration { get; set; }

    /// <summary>The number the text shows while TextState is Shown, for a live colour change.</summary>
    internal int Value { get; set; }
}
