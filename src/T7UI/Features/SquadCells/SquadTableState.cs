// SPDX-License-Identifier: GPL-3.0-only
using SI.Bindable;

using T7UI.Core;
using T7UI.Core.Squad;
using T7UI.Settings;

namespace T7UI.Features.SquadCells;

/// <summary>
/// One live squad or tactics table: its kind, decided once from its list binding, what T7UI adds
/// to each of its columns, decided once per column from the column id and the column's cell
/// template, and the names the log lines use. Its texts are in the engine's cell book under the
/// table's pointer and go with it when the table leaves the screen.
/// </summary>
internal sealed class SquadTableState
{
    // A table has a few dozen columns; more distinct ids than this are not remembered.
    private const int MaxColumns = 128;

    // Column classifications logged once a session, to check the template names in game.
    private const int MaxLoggedColumns = 24;

    // Column ids whose cell template could not be read, warned once each.
    private const int MaxNoTemplateLogged = 8;

    private static readonly HashSet<string> LoggedColumns = new(StringComparer.Ordinal);
    private static readonly HashSet<string> NoTemplateLogged = new(StringComparer.Ordinal);

    private readonly Dictionary<string, ColumnInfo> _columns = new(StringComparer.Ordinal);

    internal SquadTableState(StreamedTable table, SquadTableKind kind, string? name, string? listPath, string? factory)
    {
        Table = table;
        Pointer = table.Pointer;
        Kind = kind;
        Name = name;
        ListPath = listPath;
        Factory = factory;
    }

    internal StreamedTable Table { get; }

    internal IntPtr Pointer { get; }

    internal SquadTableKind Kind { get; }

    internal string? Name { get; }

    internal string? ListPath { get; }

    /// <summary>The table factory's object name, for example PlayerTableFactory; null when unreadable.</summary>
    internal string? Factory { get; }

    /// <summary>True once the "texts added" line for this table was written or is not needed.</summary>
    internal bool Logged { get; set; }

    /// <summary>
    /// True while the table's screen switch (SquadTable or TacticsTable) is on as the engine last
    /// applied it (REQ-SET-04). Set when the table is classified and again on a live screen
    /// switch, so the cell gates read one field and never the settings per cell.
    /// </summary>
    internal bool ScreenOn { get; set; }

    /// <summary>
    /// What T7UI adds to cells of the column. The cell template's name comes from the column's
    /// row data the first time; a column whose template cannot be read yet is asked again next
    /// time rather than remembered as None.
    /// </summary>
    internal SquadCellKind KindOf(string columnId)
    {
        if (_columns.TryGetValue(columnId, out ColumnInfo known))
        {
            return known.Kind;
        }

        string? template = SquadTemplates.CellTemplateOf(Table, columnId);
        if (template is null)
        {
            LogNoTemplateOnce(columnId);
            return SquadCellKind.None;
        }

        SquadCellKind kind = SquadColumns.CellKindOf(Kind, columnId, template);
        if (!SquadTexts.IsKindOn(kind))
        {
            kind = SquadCellKind.None;
        }

        if (_columns.Count < MaxColumns)
        {
            _columns[columnId] = new ColumnInfo(kind, template);
        }

        LogColumnOnce(columnId, template, kind);
        return kind;
    }

    /// <summary>The cell template name read for the column, or null when not read.</summary>
    internal string? TemplateOf(string columnId)
    {
        return _columns.TryGetValue(columnId, out ColumnInfo known) ? known.Template : null;
    }

    // A candidate column whose template cannot be read gives no numbers; said once per column id,
    // for a few ids a session, so it is never silent.
    private void LogNoTemplateOnce(string columnId)
    {
        if (NoTemplateLogged.Count >= MaxNoTemplateLogged || !NoTemplateLogged.Add(columnId))
        {
            return;
        }

        Plugin.L.LogWarning($"T7UI squad-cells column {LogText.OneLine(columnId, 60)} of a {Kind} table: its cell template could not be read, so its cells keep the game's look while it cannot be read");
    }

    // The decisive check that the column's template name is the name the Core table expects.
    private void LogColumnOnce(string columnId, string template, SquadCellKind kind)
    {
        // A research line, so only with General.DebugLog on; read here, so a save applies at the next column.
        if (!T7UISettings.DebugLogOn || LoggedColumns.Count >= MaxLoggedColumns || !LoggedColumns.Add(Kind.ToString() + "|" + columnId + "|" + template))
        {
            return;
        }

        Plugin.L.LogInfo(DebugLines.Fact(SquadCellEngine.DebugFeature, $"column {LogText.OneLine(columnId, 60)} of a {Kind} table uses cell {LogText.OneLine(template, 80)}: {kind}"));
    }

    private readonly struct ColumnInfo
    {
        internal ColumnInfo(SquadCellKind kind, string template)
        {
            Kind = kind;
            Template = template;
        }

        internal SquadCellKind Kind { get; }

        internal string Template { get; }
    }
}
