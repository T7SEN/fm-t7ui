// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.MatchTiles;

/// <summary>What the match tile book knows about one text T7UI added: its tile's kind and the list it lives in.</summary>
public readonly struct MatchTileTag
{
    public MatchTileTag(MatchTileKind kind, IntPtr list)
    {
        Kind = kind;
        List = list;
    }

    /// <summary>The tile's shape.</summary>
    public MatchTileKind Kind { get; }

    /// <summary>The native pointer of the tile's list.</summary>
    public IntPtr List { get; }
}
