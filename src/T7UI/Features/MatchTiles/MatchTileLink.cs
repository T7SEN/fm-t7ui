// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.MatchTiles;

using UnityEngine.UIElements;

namespace T7UI.Features.MatchTiles;

/// <summary>
/// One text T7UI added to a squad bar tile, with the game elements around it. The wrappers are
/// kept while the text is in the book: they hold the native objects, so the book's pointer key
/// cannot be reused by another text while the link exists, and the value callback and the
/// periodic check write and read through them without making new wrappers (REQ-PERF-01). The
/// links are let go when their list leaves the screen, on a switch-off and on a fail-safe stop
/// (REQ-CORE-08).
/// </summary>
internal sealed class MatchTileLink
{
    /// <summary>TextState before T7UI knows what the text shows (a text found again in a tile).</summary>
    internal const int Unknown = -1;

    /// <summary>TextState: the text is hidden and the game's icon shows.</summary>
    internal const int Hidden = 0;

    /// <summary>TextState: the text shows.</summary>
    internal const int Shown = 1;

    /// <summary>Band when no inline colour is set.</summary>
    internal const int NoBand = -1;

    // A switch holds the condition icon and the injury image (a live UI dump); a few more fit.
    private const int MaxOthers = 4;

    internal MatchTileLink(SIText text, SIImage icon, VisualElement conditionSwitch, VisualElement line, VisualElement row, MatchTileKind kind, IntPtr list, MatchListKind listKind, int textState)
    {
        Text = text;
        Pointer = text.Pointer;
        TextStyle = text.style;
        Icon = icon;
        IconStyle = icon.style;
        IconResolved = icon.resolvedStyle;
        Switch = conditionSwitch;
        SwitchPointer = conditionSwitch.Pointer;
        Line = line;
        Row = row;
        Kind = kind;
        List = list;
        ListKind = listKind;
        TextState = textState;
        Band = textState == Unknown ? int.MinValue : NoBand;

        // A text found again may have shown a number, so T7UI may have hidden the icon.
        IconHidden = textState == Unknown;
        Others = new IResolvedStyle?[MaxOthers];
        KnownChildCount = -1;
    }

    internal SIText Text { get; }

    internal IntPtr Pointer { get; }

    internal IStyle TextStyle { get; }

    /// <summary>
    /// The game's condition icon (SIImage#Conditionicon) inside the switch; T7UI never moves it.
    /// The switch may replace it after the link is made, so <see cref="UseIcon"/> follows the
    /// switch's current icon (P5 round 1, D-056).
    /// </summary>
    internal SIImage Icon { get; private set; }

    internal IStyle IconStyle { get; private set; }

    /// <summary>The icon's resolved style, read for the display the game itself gives it.</summary>
    internal IResolvedStyle IconResolved { get; private set; }

    /// <summary>The game's BindableSwitchElement#ConditioninjurySwitch; T7UI adds no child to it.</summary>
    internal VisualElement Switch { get; }

    /// <summary>The switch's native address, compared with the icon's parent.</summary>
    internal IntPtr SwitchPointer { get; }

    /// <summary>The switch's parent: the expanded tile's line, or the collapsed tile's small container.</summary>
    internal VisualElement Line { get; }

    /// <summary>The tile's row element, for the one tile size fact.</summary>
    internal VisualElement Row { get; }

    internal MatchTileKind Kind { get; }

    internal IntPtr List { get; }

    /// <summary>The kind of the tile's list, for the first-tile log line.</summary>
    internal MatchListKind ListKind { get; }

    /// <summary>Unknown, Hidden or Shown.</summary>
    internal int TextState { get; set; }

    /// <summary>True while the icon's inline size and visibility may be T7UI's.</summary>
    internal bool IconHidden { get; set; }

    /// <summary>The colour band last written, NoBand for none.</summary>
    internal int Band { get; set; }

    /// <summary>The colour generation the band was written in.</summary>
    internal int ColourGeneration { get; set; }

    /// <summary>True once the game sent a value since the text was last bound.</summary>
    internal bool HasValue { get; set; }

    /// <summary>True when the last value was a whole number.</summary>
    internal bool IsWhole { get; set; }

    /// <summary>The last whole value the game sent.</summary>
    internal long Whole { get; set; }

    /// <summary>The number the text shows while TextState is Shown, for a live colour change.</summary>
    internal int Value { get; set; }

    /// <summary>The resolved styles of the switch's other children (the injury image), refreshed when the switch's child count changes.</summary>
    internal IResolvedStyle?[] Others { get; }

    /// <summary>How many of <see cref="Others"/> are in use.</summary>
    internal int OtherCount { get; set; }

    /// <summary>The switch's child count when <see cref="Others"/> was last filled; -1 before.</summary>
    internal int KnownChildCount { get; set; }

    /// <summary>The early looks at the switch still due after a value or a bind (MatchTileRules.SoonChecks); 0 while not queued.</summary>
    internal int SoonChecks { get; set; }

    /// <summary>The switch's current icon takes the place of the one the link held; the other children are read again at the next decision.</summary>
    internal void UseIcon(SIImage icon)
    {
        Icon = icon;
        IconStyle = icon.style;
        IconResolved = icon.resolvedStyle;
        KnownChildCount = -1;
    }
}
