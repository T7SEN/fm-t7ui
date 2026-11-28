// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core.Settings;
using T7UI.Core.StaffTable;

using Screen = T7UI.Core.Settings.Screen;

namespace T7UI.Features.StaffCells;

/// <summary>
/// One live staff table: its feature and its screen (REQ-SET-04), both decided once from its list
/// binding and factory, and the names the log lines use. Its changed cells are in the engine's cell book under the table's pointer and go
/// with it when the table leaves the screen.
/// </summary>
internal sealed class StaffTableState
{
    internal StaffTableState(StreamedTable table, StaffFeature feature, Screen screen, string? name, string? listPath, string? factory)
    {
        Screen = screen;
        ScreenKey = ScreenCatalogue.Key(screen);
        Table = table;
        Pointer = table.Pointer;
        Feature = feature;
        FeatureId = StaffFeatures.Id(feature);
        Name = name;
        ListPath = listPath;
        Factory = factory;
    }

    internal StreamedTable Table { get; }

    internal IntPtr Pointer { get; }

    internal StaffFeature Feature { get; }

    internal string FeatureId { get; }

    /// <summary>The per-screen switch that gates this table's cells, besides the feature switch.</summary>
    internal Screen Screen { get; }

    /// <summary>The screen's settings key, for the log lines.</summary>
    internal string ScreenKey { get; }

    internal string? Name { get; }

    internal string? ListPath { get; }

    /// <summary>The table factory's object name, for example NonPlayerTableFactory; null when unreadable.</summary>
    internal string? Factory { get; }

    /// <summary>True once the "applied" line for this table was written or is not needed.</summary>
    internal bool Logged { get; set; }
}
