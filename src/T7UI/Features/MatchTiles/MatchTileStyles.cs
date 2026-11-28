// SPDX-License-Identifier: GPL-3.0-only
using UnityEngine.UIElements;

namespace T7UI.Features.MatchTiles;

/// <summary>
/// The inline style values the match tiles write, made once in <see cref="Prepare"/>; each setter
/// copies the value, so one instance serves every tile (REQ-PERF-01). Each value has its cleared
/// form (no inline value), which gives the element its look from the game's classes again.
/// </summary>
internal static class MatchTileStyles
{
    internal static StyleEnum<DisplayStyle> Hidden { get; private set; } = null!;

    internal static StyleEnum<DisplayStyle> ClearedDisplay { get; private set; } = null!;

    internal static StyleLength ZeroLength { get; private set; }

    internal static StyleLength ClearedLength { get; private set; }

    internal static StyleEnum<Visibility> Invisible { get; private set; } = null!;

    internal static StyleEnum<Visibility> ClearedVisibility { get; private set; } = null!;

    internal static StyleColor NoColour { get; private set; }

    /// <summary>Called by Install; a failure here fails the install with its reason, before any tile is changed.</summary>
    internal static void Prepare()
    {
        Hidden = new StyleEnum<DisplayStyle>(DisplayStyle.None);
        ClearedDisplay = new StyleEnum<DisplayStyle>(StyleKeyword.Null);
        ZeroLength = new StyleLength(0f);
        ClearedLength = new StyleLength(StyleKeyword.Null);
        Invisible = new StyleEnum<Visibility>(Visibility.Hidden);
        ClearedVisibility = new StyleEnum<Visibility>(StyleKeyword.Null);
        NoColour = new StyleColor(StyleKeyword.Null);
    }
}
