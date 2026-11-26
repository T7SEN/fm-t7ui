// SPDX-License-Identifier: GPL-3.0-only
namespace T7UI.Core.StaffTable;

/// <summary>What the engine knows about one changed cell: its feature, its shape and the table that owns it.</summary>
public readonly struct StaffCellTag
{
    public StaffCellTag(StaffFeature feature, StaffCellShape shape, IntPtr table)
    {
        Feature = feature;
        Shape = shape;
        Table = table;
    }

    public StaffFeature Feature { get; }

    public StaffCellShape Shape { get; }

    /// <summary>The owning table's pointer, or zero for a cell outside any tracked table.</summary>
    public IntPtr Table { get; }

    /// <summary>True for a cell outside any tracked table (profile and scout cells).</summary>
    public bool IsLoose => Table == IntPtr.Zero;
}
