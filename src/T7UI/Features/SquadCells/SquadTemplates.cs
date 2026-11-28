// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core;
using T7UI.Core.Squad;
using T7UI.Settings;

namespace T7UI.Features.SquadCells;

/// <summary>
/// The name of a column's cell template, the asset the table makes the column's cells from, for
/// the squad cells and the full headers alike. Three sources, in order: the loaded template the
/// column keeps, the asset its reference has already loaded, and the reference's asset GUID
/// mapped to a known template in Core. None starts a load. The interop has no getter for the
/// template, so the backing field is read (D-047). In game on 27.1.1 the first two are empty, so
/// the GUID is what names the template (P4 round 1, D-050).
/// </summary>
internal static class SquadTemplates
{
    private static bool s_fieldLogged;
    private static bool s_assetLogged;
    private static bool s_guidLogged;

    /// <summary>The template's name, or null when the column has no row data or none of the three sources names a template.</summary>
    internal static string? CellTemplateOf(StreamedTable table, string columnId)
    {
        TableTemplate.RowData? row = table.EntryForColumn(columnId);
        if (row is null)
        {
            return null;
        }

        // Unity's own null test, so a destroyed asset counts as missing.
        UnityEngine.Object? field = row._Uxml_k__BackingField;
        string? name = NameOf(field);
        if (name is not null)
        {
            LogSourceOnce(ref s_fieldLogged, "the column's loaded template");
            return name;
        }

        var reference = row.m_uxmlRef;
        if (reference is null)
        {
            return null;
        }

        name = NameOf(reference.Asset);
        if (name is not null)
        {
            LogSourceOnce(ref s_assetLogged, "the asset the column's reference has loaded");
            return name;
        }

        // A string read from the reference; no load is started.
        name = SquadColumns.TemplateOfGuid(reference.AssetGUID);
        if (name is not null)
        {
            LogSourceOnce(ref s_guidLogged, "the asset GUID of the column's reference");
        }

        return name;
    }

    private static string? NameOf(UnityEngine.Object? asset)
    {
        if (asset == null)
        {
            return null;
        }

        string? name = asset.name;
        return string.IsNullOrEmpty(name) ? null : name;
    }

    private static void LogSourceOnce(ref bool logged, string source)
    {
        // A research line, so only with General.DebugLog on; read here, so a save applies at the next read.
        if (logged || !T7UISettings.DebugLogOn)
        {
            return;
        }

        logged = true;
        Plugin.L.LogInfo(DebugLines.Fact(SquadCellEngine.DebugFeature, "cell templates are named from " + source));
    }
}
