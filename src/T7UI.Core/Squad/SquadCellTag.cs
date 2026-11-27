// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.Squad;

/// <summary>What the squad cell book knows about one text T7UI added: its kind, its feature and the table it lives in.</summary>
public readonly struct SquadCellTag
{
    public SquadCellTag(SquadCellKind kind, SquadFeature feature, IntPtr table)
    {
        Kind = kind;
        Feature = feature;
        Table = table;
    }

    /// <summary>What the text shows.</summary>
    public SquadCellKind Kind { get; }

    /// <summary>The feature that owns it.</summary>
    public SquadFeature Feature { get; }

    /// <summary>The native pointer of its table.</summary>
    public IntPtr Table { get; }
}
